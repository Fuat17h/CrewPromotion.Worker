using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace CrewPromotion.Worker.Models
{
    [Table("CrewPromoLadderFromSAP")]
    public class CrewSAPdata
    {
        [Key]
        public int Id { get; set; }
        public string PERNR { get; set; }
        public string STEXT { get; set; }
        public string DAT02 { get; set; }
        public string PRON_STAR { get; set; }
        public string PROM_END { get; set; }
        public string GBDAT { get; set; }
    }
}
