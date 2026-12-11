using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace CrewPromotion.Worker.Models
{
    [Table("CrewPromotion")]
    public class CrewPromotion
    {
        public long Id { get; set; }
        public string EmployeeId { get; set; }
        public string FullName { get; set; }
        public DateTime SeniorityDate { get; set; }
        public DateTime? ExpectedPromotionDate { get; set; }
        public string CurrentPosition { get; set; }
        public string NextPromotionPosition { get; set; }
        public string? CoachingResult { get; set; }
        public string? CoachingData { get; set; }
        public string? LastTwoSemiAnnualKPIs { get; set; } = string.Empty; //= new List<string>();
        public string? KPIData { get; set; } = "[]"; //= new List<string>();
        public string? LineAssessmentResult { get; set; }
        public string? LineAssessmentData { get; set; }
        public string? Reason { get; set; }
        public string? Status { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public DateTime CreationDate { get; set; }
        public string CreatedBy { get; set; }
        public DateTime? RevisionDate { get; set; }
        public string? RevisedBy { get; set; }


    }
}
