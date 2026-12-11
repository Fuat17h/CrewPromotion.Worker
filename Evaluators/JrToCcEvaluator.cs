using CrewPromotion.Worker.Evaluators.Shared;
using System;
using System.Collections.Generic;
using System.Text;

namespace CrewPromotion.Worker.Evaluators
{
    public class JrToCcEvaluator : IPromotionRuleEvaluator
    {
        public string TargetPosition => "JR";

        public CrewPromotion.Worker.Models.CrewPromotion Evaluate(PromotionEvaluationContext context)
        {
            var promotion = new CrewPromotion.Worker.Models.CrewPromotion
            {
                EmployeeId = context.EmployeeId,
                CurrentPosition = context.CurrentPosition,
                NextPromotionPosition = "CC",
                ExpectedPromotionDate = context.LastPromoDate?.AddYears(1)
            };

            int failCount = 0;
            string reason = string.Empty;

            if (PromotionCriteriaHelper.IsCoached(context.Coachings, CoachingType.JrToCc, "lvl2EforJR", "lvl2BforJR"))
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
            PromotionCriteriaHelper.EvaluateKpi(promotion, context.KpiResponses, allowFastTrack: false, context.ServiceMonth, ref failCount, ref reason);
            PromotionCriteriaHelper.FinalizeStatus(promotion, failCount, reason);

            if (context.ServiceYear < 1)
            {
                promotion.Status = "NOT ELIGIBLE";
                promotion.Reason = "Due To Service Year";
            }

            return promotion;
        }
    }
}
