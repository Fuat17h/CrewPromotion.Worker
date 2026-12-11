using System;
using System.Collections.Generic;
using System.Text;

namespace CrewPromotion.Worker.Helpers
{
    public static class CrewPositionMapper
    {
        public static string Map(string crewPosition) => crewPosition switch
        {
            string s when s.StartsWith("SR. CABIN CREW II", StringComparison.OrdinalIgnoreCase) ||
                          s.StartsWith("SR. CABIN CREW-II", StringComparison.OrdinalIgnoreCase) => "SRII",

            string s when s.StartsWith("SR. CABIN CREW I", StringComparison.OrdinalIgnoreCase) ||
                          s.StartsWith("SR. CABIN CREW-I", StringComparison.OrdinalIgnoreCase) => "SRI",

            string s when s.StartsWith("CABIN CREW", StringComparison.OrdinalIgnoreCase) => "CC",

            string s when s.StartsWith("JR .CABIN CREW", StringComparison.OrdinalIgnoreCase) ||
                          s.StartsWith("JR CABIN CREW", StringComparison.OrdinalIgnoreCase) ||
                          s.StartsWith("JR. CABIN CREW", StringComparison.OrdinalIgnoreCase) => "JR",

            _ => crewPosition
        };
    }
}
