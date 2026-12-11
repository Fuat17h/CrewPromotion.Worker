using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace CrewPromotion.Worker.Models
{
    [Table("CoachingForPromotion")]
    public class CoachingForPromotion
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int CoachingForPromotionID { get; set; }

        // Old coaching columns (IsOld = true)
        public string? CrewID { get; set; }
        public string? CrewName { get; set; }
        public string? CoachingStatus { get; set; }
        public string? AuditTraceID { get; set; }
        public string? LevelOrPosition { get; set; }
        public bool? IsOld { get; set; }
        public DateTime? Date { get; set; }

        // New coaching columns (IsOld = false)
        public string? Result { get; set; }
        public string? ServiceCodeNumber { get; set; }
        public DateTime? RegistrationDate { get; set; }
        public string? RegisteredBy { get; set; }
        public long? ApplicantId { get; set; }
        public string? ApprovalStatus { get; set; }
        public DateTime? ActionTakenDate { get; set; }

        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
