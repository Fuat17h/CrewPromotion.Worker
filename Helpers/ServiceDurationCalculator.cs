using System;
using System.Collections.Generic;
using System.Text;

namespace CrewPromotion.Worker.Helpers
{
    public static class ServiceDurationCalculator
    {
        public static (int ServiceYear, int ServiceMonth, DateTime? LastPromoDate) Calculate(string? lastPromoDateStr)
        {
            if (string.IsNullOrWhiteSpace(lastPromoDateStr) || !DateTime.TryParse(lastPromoDateStr, out DateTime lastPromo))
                return (0, 0, null);

            DateTime now = DateTime.Now;
            int serviceMonth = ((now.Year - lastPromo.Year) * 12) + now.Month - lastPromo.Month;
            if (now.Day < lastPromo.Day) serviceMonth--;
            if (serviceMonth < 0) serviceMonth = 0;

            int serviceYear = serviceMonth / 12;
            return (serviceYear, serviceMonth, lastPromo);
        }
    }
}
