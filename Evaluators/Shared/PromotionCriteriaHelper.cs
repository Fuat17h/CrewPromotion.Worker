using CrewPromotion.Worker.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;

namespace CrewPromotion.Worker.Evaluators.Shared
{
    public enum CoachingType
    {
        JrToCc = 1,
        CcToSr1 = 2,
        Sr1ToSr2 = 3
    }

    public static class PromotionCriteriaHelper
    {
        public static bool IsCoached(
            List<CoachingForPromotion> coachings,
            CoachingType coachingType,
            string positionOne,
            string? positionTwo = null)
        {
            if (coachings.Count == 0) return false;

            if (coachingType == CoachingType.JrToCc)
            {
                bool posOne = coachings.Any(c =>
                    c.LevelOrPosition == positionOne &&
                    string.Equals(c.CoachingStatus?.Trim(), "COACHED", StringComparison.OrdinalIgnoreCase));

                bool posTwo = coachings.Any(c =>
                    c.LevelOrPosition == positionTwo &&
                    string.Equals(c.CoachingStatus?.Trim(), "COACHED", StringComparison.OrdinalIgnoreCase));

                return posOne && posTwo;
            }

            return coachings.Any(c =>
                c.LevelOrPosition == positionOne &&
                string.Equals(c.CoachingStatus?.Trim(), "COACHED", StringComparison.OrdinalIgnoreCase));
        }

        public static string FormatCoachingData(List<CoachingForPromotion> coachings)
        {
            if (coachings.Count == 0) return "NOT COACHED";

            var formatted = coachings.Select(c => c.IsOld == true
                ? $"{c.CoachingStatus},{c.LevelOrPosition},{c.Date:yyyy-MM-dd}"
                : $"{c.Result},,{c.LevelOrPosition},{c.RegistrationDate:yyyy-MM-dd}");

            return string.Join(Environment.NewLine, formatted);
        }

        public static void EvaluateLineAssessment(
            CrewPromotion.Worker.Models.CrewPromotion promotion,
            LineAssessmentForPromotion? assessment,
            ref int failCount,
            ref string reason)
        {
            if (assessment == null)
            {
                promotion.LineAssessmentResult = "NO ASSESSMENT DATA";
                reason += "Due to Assessment, ";
                failCount++;
                return;
            }

            string cleanPassmark = assessment.PassMark?.Replace("%", "").Trim() ?? "0";
            string cleanTotal = assessment.Total?.Trim() ?? "0";

            if (double.TryParse(cleanPassmark, out double passmarkDouble) &&
                double.TryParse(cleanTotal, out double totalDouble))
            {
                if ((long)Math.Round(totalDouble) >= (long)Math.Round(passmarkDouble))
                {
                    promotion.LineAssessmentResult = "PASS";
                    promotion.LineAssessmentData = $"PASS,{assessment.Date:yyyy-MM-dd}";
                }
                else
                {
                    promotion.LineAssessmentResult = "FAIL";
                    reason += "Due to Assessment, ";
                    failCount++;
                }
            }
            else
            {
                promotion.LineAssessmentResult = "INVALID ASSESSMENT DATA";
                reason += "Due to Malformed Assessment Data, ";
                failCount++;
            }
        }

        public static void EvaluateKpi(
            CrewPromotion.Worker.Models.CrewPromotion promotion,
            List<EmployeeResponse> kpiData,
            bool allowFastTrack,
            int serviceMonth,
            ref int failCount,
            ref string reason)
        {
            promotion.KPIData = "[]";
            if (kpiData.Count == 0)
            {
                promotion.LastTwoSemiAnnualKPIs = "No evaluations.";
                failCount++;
                reason += "DUE TO KPI, ";
                return;
            }

            int currentYear = DateTime.Now.Year;
            var yearStrings = new[] { (currentYear - 1).ToString(), currentYear.ToString() };

            foreach (var item in kpiData)
            {
                var validEvaluations = item.Evaluation?
                    .Where(e => !string.IsNullOrEmpty(e.FiscalYear) &&
                                yearStrings.Any(y => e.FiscalYear.Contains(y)))
                    .ToList() ?? [];

                int requiredCount = !allowFastTrack && serviceMonth <= 18 ? 1 : 2;

                if (validEvaluations.Count == requiredCount)
                {
                    float avgKpi;
                    if (requiredCount == 1)
                    {
                        if (!float.TryParse(validEvaluations[0].Kpi, out avgKpi))
                        {
                            promotion.LastTwoSemiAnnualKPIs = "FAIL";
                            failCount++;
                            reason += "DUE TO INVALID KPI VALUE, ";
                            continue;
                        }
                    }
                    else
                    {
                        if (!float.TryParse(validEvaluations[0].Kpi, out float k1) ||
                            !float.TryParse(validEvaluations[1].Kpi, out float k2))
                        {
                            promotion.LastTwoSemiAnnualKPIs = "FAIL";
                            failCount++;
                            reason += "DUE TO INVALID KPI VALUE, ";
                            continue;
                        }
                        avgKpi = (k1 + k2) / 2f;
                    }

                    promotion.KPIData = JsonConvert.SerializeObject(kpiData);

                    if (allowFastTrack && avgKpi >= 4.00f)
                    {
                        promotion.LastTwoSemiAnnualKPIs = "PASSWITHFASTTRACK";
                    }
                    else if (avgKpi >= 3.00f)
                    {
                        promotion.LastTwoSemiAnnualKPIs = "PASS";
                    }
                    else
                    {
                        promotion.LastTwoSemiAnnualKPIs = "FAIL";
                        failCount++;
                        reason += "DUE TO KPI, ";
                    }
                }
                else if (allowFastTrack && validEvaluations.Count == 1)
                {
                    promotion.LastTwoSemiAnnualKPIs = "FAIL";
                    promotion.KPIData = JsonConvert.SerializeObject(kpiData);
                    failCount++;
                    reason += "DUE TO KPI, ";
                }
                else
                {
                    promotion.LastTwoSemiAnnualKPIs = "No evaluations.";
                    failCount++;
                    reason += "DUE TO KPI, ";
                }
            }
        }

        public static void FinalizeStatus(CrewPromotion.Worker.Models.CrewPromotion promotion, int failCount, string reason)
        {
            if (failCount == 0)
            {
                bool expired = promotion.ExpectedPromotionDate <= DateTime.Now;
                promotion.Status = expired ? "NOT PROMOTED" : "WAITING FOR PROMOTION";
                promotion.Reason = expired ? "expired promotion date" : string.Empty;
            }
            else
            {
                promotion.Status = "NOT ELIGIBLE";
                promotion.Reason = reason.TrimEnd(' ', ',');
            }
        }
    }
}
