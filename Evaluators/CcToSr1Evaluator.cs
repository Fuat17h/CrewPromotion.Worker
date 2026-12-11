using CrewPromotion.Worker.Evaluators.Shared;
using System;
using System.Collections.Generic;
using System.Text;

namespace CrewPromotion.Worker.Evaluators
{
    public class CcToSr1Evaluator : IPromotionRuleEvaluator
    {
        public string TargetPosition => "CC";

        public CrewPromotion.Worker.Models.CrewPromotion Evaluate(PromotionEvaluationContext context)
        {
            var promotion = new CrewPromotion.Worker.Models.CrewPromotion   
            {
                EmployeeId = context.EmployeeId,
                CurrentPosition = context.CurrentPosition,
                NextPromotionPosition = "SRI",
                ExpectedPromotionDate = context.LastPromoDate?.AddYears(2) ?? context.SeniorityDate.AddYears(2)
            };

            int failCount = 0;
            string reason = string.Empty;

            if (PromotionCriteriaHelper.IsCoached(context.Coachings, CoachingType.CcToSr1, "lvl3CforCC"))
            {
                promotion.CoachingResult = "COACHED";
            }
            else
            {
                promotion.CoachingResult = "NOT COACHED";
                reason += "Due to Coaching, ";
                failCount++;
            }
            promotion.CoachingData = PromotionCriteriaHelper.FormatCoachingData(context.Coachings);

            PromotionCriteriaHelper.EvaluateLineAssessment(promotion, context.Assessment, ref failCount, ref reason);
            PromotionCriteriaHelper.EvaluateKpi(promotion, context.KpiResponses, allowFastTrack: true, context.ServiceMonth, ref failCount, ref reason);
            PromotionCriteriaHelper.FinalizeStatus(promotion, failCount, reason);

            if (context.ServiceYear < 2 && promotion.LastTwoSemiAnnualKPIs != "PASSWITHFASTTRACK")
            {
                promotion.Status = "NOT ELIGIBLE";
                promotion.Reason = "Due To Service Year";
            }

            return promotion;
        }
    }
}
