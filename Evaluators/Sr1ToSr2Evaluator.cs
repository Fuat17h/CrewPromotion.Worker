using CrewPromotion.Worker.Evaluators.Shared;
using System;
using System.Collections.Generic;
using System.Text;

namespace CrewPromotion.Worker.Evaluators
{
    public class Sr1ToSr2Evaluator : IPromotionRuleEvaluator
    {
        public string TargetPosition => "SRI";

        public CrewPromotion.Worker.Models.CrewPromotion Evaluate(PromotionEvaluationContext context)
        {
            var promotion = new CrewPromotion.Worker.Models.CrewPromotion
            {
                EmployeeId = context.EmployeeId,
                CurrentPosition = context.CurrentPosition,
                NextPromotionPosition = "SRII",
                ExpectedPromotionDate = context.LastPromoDate?.AddYears(2)
            };

            int failCount = 0;
            string reason = string.Empty;

            if (PromotionCriteriaHelper.IsCoached(context.Coachings, CoachingType.Sr1ToSr2, "lvl4CforSRI"))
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
