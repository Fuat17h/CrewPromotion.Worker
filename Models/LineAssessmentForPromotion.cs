using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace CrewPromotion.Worker.Models
{
    [Table("LineAssessmentForPromotion")]
    public class LineAssessmentForPromotion
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int LineAssessmentForPromotionID { get; set; }

        public string? Name { get; set; }
        public string? CrewID { get; set; }
        public string? PassMark { get; set; }
        public string? Total { get; set; }
        public string? OverallEvaluation { get; set; }
        public string? LevelOrPosition { get; set; }
        public bool? IsOld { get; set; }
        public DateTime? Date { get; set; }

        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
