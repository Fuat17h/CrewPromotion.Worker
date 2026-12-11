using CrewPromotion.Worker.Clients;
using CrewPromotion.Worker.Configuration;
using CrewPromotion.Worker.Data;
using CrewPromotion.Worker.Evaluators;
using CrewPromotion.Worker.Helpers;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

using Microsoft.EntityFrameworkCore;

namespace CrewPromotion.Worker.Services
{
    public class PromotionService : IPromotionService
    {
        private readonly AppDbContext _appDb;
        // Inject additional DbContexts here if needed (e.g., private readonly WifiDbContext _wifiDb;)
        private readonly IKpiApiClient _kpiClient;
        private readonly Dictionary<string, IPromotionRuleEvaluator> _evaluators;
        private readonly ILogger<PromotionService> _logger;

        public PromotionService(
            AppDbContext appDb,
            IKpiApiClient kpiClient,
            IEnumerable<IPromotionRuleEvaluator> evaluators,
            ILogger<PromotionService> logger)
        {
            _appDb = appDb;
            _kpiClient = kpiClient;
            _evaluators = evaluators.ToDictionary(e => e.TargetPosition, StringComparer.OrdinalIgnoreCase);
            _logger = logger;
        }

        public async Task ProcessPromotionsAsync(
            PromotionWriteMode writeMode,
            CancellationToken cancellationToken = default)
        {
            var sw = Stopwatch.StartNew();
            var jobId = Guid.NewGuid().ToString("N")[..12];

            _logger.LogInformation(
                "Promotion Job STARTED | JobId: {JobId} | Mode: {WriteMode}",
                jobId, writeMode);

            try
            {
                // 1. Read all SAP data (AsNoTracking for speed)
                var rawSap = await _appDb.CrewSAPdata
                    .AsNoTracking()
                    .Where(x => x.STEXT != null && x.PERNR != null &&
                        (x.STEXT.StartsWith("CABIN CREW") ||
                         x.STEXT.StartsWith("SR. CABIN CREW I") ||
                         x.STEXT.StartsWith("SR. CABIN CREW-I") ||
                         x.STEXT.StartsWith("SR. CABIN CREW II") ||
                         x.STEXT.StartsWith("SR. CABIN CREW-II") ||
                         x.STEXT.Replace(".", "").Replace(" ", "").StartsWith("JRCABINCREW")))
                    .Select(x => new { x.PERNR, x.STEXT, x.DAT02, x.PRON_STAR })
                    .ToListAsync(cancellationToken);

                var latestSap = rawSap
                    .GroupBy(x => x.PERNR!.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.OrderByDescending(x => x.PRON_STAR).First())
                    .ToList();

                // Load existing promotions safely (handles duplicate EmployeeId rows if any exist)
                var existingPromotions = await _appDb.CrewPromotions.ToListAsync(cancellationToken);
                var existingLookup = existingPromotions
                    .Where(x => !string.IsNullOrWhiteSpace(x.EmployeeId))
                    .ToLookup(x => x.EmployeeId!.Trim(), StringComparer.OrdinalIgnoreCase);

                // 2. Separate SRII removals from JR/CC/SRI candidates
                var toRemove = new List<CrewPromotion.Worker.Models.CrewPromotion>();
                var candidates = new List<(string EmpId, string Position, string? Dat02, string? PronStar)>();

                foreach (var sap in latestSap)
                {
                    var empId = sap.PERNR!.Trim();
                    var position = CrewPositionMapper.Map(sap.STEXT!.Trim());

                    if (position == "SRII")
                    {
                        toRemove.AddRange(existingLookup[empId]);
                        continue;
                    }

                    if (_evaluators.ContainsKey(position))
                        candidates.Add((empId, position, sap.DAT02, sap.PRON_STAR));
                }

                var candidateIds = candidates.Select(c => c.EmpId).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

                // Load CrewMembers safely (handles duplicate EmployeeId rows)
                var crewMemberRows = await _appDb.CrewMembers
                    .AsNoTracking()
                    .Where(x => candidateIds.Contains(x.EmployeeId))
                    .Select(x => new { x.EmployeeId, x.Name })
                    .ToListAsync(cancellationToken);

                var crewMembers = crewMemberRows
                    .Where(x => !string.IsNullOrWhiteSpace(x.EmployeeId))
                    .GroupBy(x => x.EmployeeId.Trim(), StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.First().Name, StringComparer.OrdinalIgnoreCase);

                var validIds = candidateIds.Where(id => crewMembers.ContainsKey(id)).ToList();

                if (validIds.Count == 0)
                {
                    if (toRemove.Count > 0)
                    {
                        _appDb.CrewPromotions.RemoveRange(toRemove);
                        await _appDb.SaveChangesAsync(cancellationToken);
                    }

                    _logger.LogInformation(
                        "Promotion Job ENDED (No eligible crew) | JobId: {JobId} | Removed: {Removed} | ElapsedMs: {ElapsedMs}",
                        jobId, toRemove.Count, sw.ElapsedMilliseconds);
                    return;
                }

                // 3. Load & pre-index Coaching, LineAssessment, and KPI data in O(1) lookups
                var allCoaching = await _appDb.CoachingForPromotions
                    .AsNoTracking()
                    .Where(x => validIds.Contains(x.CrewID))
                    .ToListAsync(cancellationToken);

                var allAssessments = await _appDb.LineAssessmentForPromotions
                    .AsNoTracking()
                    .Where(x => validIds.Contains(x.CrewID))
                    .ToListAsync(cancellationToken);

                var coachingLookup = BuildRankLookup(allCoaching, x => x.LevelOrPosition, x => x.CrewID);
                var assessmentLookup = BuildRankLookup(allAssessments, x => x.LevelOrPosition, x => x.CrewID);

                var kpiResponses = await _kpiClient.GetEmployeeDataAsync(validIds, cancellationToken);
                var kpiLookup = kpiResponses
                    .Where(x => !string.IsNullOrWhiteSpace(x.EmployeeId))
                    .GroupBy(x => x.EmployeeId.Trim(), StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

                // 4. Evaluate each crew member (zero logging inside loop)
                var toInsert = new List<CrewPromotion.Worker.Models.CrewPromotion>();
                int updatedCount = 0;

                foreach (var (empId, position, dat02, pronStar) in candidates)
                {
                    if (!crewMembers.TryGetValue(empId, out var fullName)) continue;
                    if (!DateTime.TryParse(dat02, out DateTime seniorityDate)) continue;
                    if (seniorityDate < new DateTime(1753, 1, 1)) seniorityDate = new DateTime(1753, 1, 1);

                    var existingPromotion = existingLookup[empId]
                        .OrderByDescending(p => p.CreationDate)
                        .FirstOrDefault();

                    bool exists = existingPromotion != null;
                    if (exists && writeMode == PromotionWriteMode.CreateOnly) continue;
                    if (!exists && writeMode == PromotionWriteMode.UpdateOnly) continue;

                    var (serviceYear, serviceMonth, lastPromoDate) = ServiceDurationCalculator.Calculate(pronStar);

                    var coachings = coachingLookup[position].TryGetValue(empId, out var cList) ? cList : [];
                    var assessment = assessmentLookup[position].TryGetValue(empId, out var aList) ? aList.FirstOrDefault() : null;
                    var empKpis = kpiLookup.TryGetValue(empId, out var kList) ? kList : [];

                    var context = new PromotionEvaluationContext(
                        EmployeeId: empId,
                        CurrentPosition: position,
                        SeniorityDate: seniorityDate,
                        LastPromoDate: lastPromoDate,
                        ServiceYear: serviceYear,
                        ServiceMonth: serviceMonth,
                        Coachings: coachings,
                        Assessment: assessment,
                        KpiResponses: empKpis);

                    var evaluated = _evaluators[position].Evaluate(context);
                    evaluated.FullName = fullName ?? string.Empty;
                    evaluated.SeniorityDate = seniorityDate;
                    evaluated.LineAssessmentData ??= string.Empty;

                    if (exists && existingPromotion != null)
                    {
                        ApplyUpdate(existingPromotion, evaluated);
                        updatedCount++;
                    }
                    else
                    {
                        evaluated.EmployeeId = empId;
                        evaluated.CreatedBy = "worker_Created";
                        evaluated.RevisedBy = "worker_Created";
                        evaluated.CreationDate = DateTime.Now;
                        toInsert.Add(evaluated);
                    }
                }

                // 5. Persist changes
                if (toInsert.Count > 0)
                    await _appDb.CrewPromotions.AddRangeAsync(toInsert, cancellationToken);

                if (toRemove.Count > 0)
                    _appDb.CrewPromotions.RemoveRange(toRemove);

                await _appDb.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Promotion Job COMPLETED | JobId: {JobId} | Inserted: {Inserted} | Updated: {Updated} | Removed(SRII): {Removed} | ElapsedMs: {ElapsedMs}",
                    jobId, toInsert.Count, updatedCount, toRemove.Count, sw.ElapsedMilliseconds);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Promotion Job FAILED | JobId: {JobId} | ElapsedMs: {ElapsedMs}",
                    jobId, sw.ElapsedMilliseconds);
                throw;
            }
        }

        private static Dictionary<string, Dictionary<string, List<T>>> BuildRankLookup<T>(
            List<T> source,
            Func<T, string?> levelSelector,
            Func<T, string?> crewIdSelector)
        {
            var result = new Dictionary<string, Dictionary<string, List<T>>>(StringComparer.OrdinalIgnoreCase)
            {
                ["JR"] = new(StringComparer.OrdinalIgnoreCase),
                ["CC"] = new(StringComparer.OrdinalIgnoreCase),
                ["SRI"] = new(StringComparer.OrdinalIgnoreCase)
            };

            foreach (var item in source)
            {
                var level = levelSelector(item);
                var crewId = crewIdSelector(item)?.Trim();
                if (string.IsNullOrEmpty(level) || string.IsNullOrEmpty(crewId)) continue;

                foreach (var rank in result.Keys)
                {
                    if (level.Contains(rank, StringComparison.OrdinalIgnoreCase))
                    {
                        if (!result[rank].TryGetValue(crewId, out var list))
                        {
                            list = [];
                            result[rank][crewId] = list;
                        }
                        list.Add(item);
                    }
                }
            }

            return result;
        }

        private static void ApplyUpdate(CrewPromotion.Worker.Models.CrewPromotion target, CrewPromotion.Worker.Models.CrewPromotion source)
        {
            target.FullName = source.FullName;
            target.CurrentPosition = source.CurrentPosition;
            target.NextPromotionPosition = source.NextPromotionPosition;
            target.SeniorityDate = source.SeniorityDate;
            target.ExpectedPromotionDate = source.ExpectedPromotionDate;
            target.CoachingResult = source.CoachingResult;
            target.CoachingData = source.CoachingData;
            target.LastTwoSemiAnnualKPIs = source.LastTwoSemiAnnualKPIs;
            target.KPIData = source.KPIData;
            target.LineAssessmentResult = source.LineAssessmentResult;
            target.LineAssessmentData = source.LineAssessmentData;
            target.Status = source.Status;
            target.Reason = source.Reason;
            target.CreatedBy = "worker_Updated";
            target.RevisedBy = "worker_Updated";
            target.CreationDate = DateTime.Now;
        }
    }
}
