using System;
using System.Collections.Generic;
using System.Text;

namespace CrewPromotion.Worker.Configuration
{
    public enum PromotionWriteMode
    {
        Upsert,
        CreateOnly,
        UpdateOnly
    }

    public class PromotionOptions
    {
        public const string SectionName = "PromotionWorker";

        public PromotionWriteMode WriteMode { get; set; } = PromotionWriteMode.Upsert;
        public int IntervalHours { get; set; } = 24;
        public bool RunOnStartup { get; set; } = true;
    }
}
