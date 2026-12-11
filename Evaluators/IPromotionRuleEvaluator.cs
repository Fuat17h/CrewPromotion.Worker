using CrewPromotion.Worker.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace CrewPromotion.Worker.Evaluators
{
    public sealed record PromotionEvaluationContext(
        string EmployeeId,
        string CurrentPosition,
        DateTime SeniorityDate,
        DateTime? LastPromoDate,
        int ServiceYear,
        int ServiceMonth,
        List<CoachingForPromotion> Coachings,
        LineAssessmentForPromotion? Assessment,
        List<EmployeeResponse> KpiResponses);

    public interface IPromotionRuleEvaluator
    {
        string TargetPosition { get; }
        CrewPromotion.Worker.Models.CrewPromotion Evaluate(PromotionEvaluationContext context);
    }
}
