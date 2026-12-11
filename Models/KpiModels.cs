using System;
using System.Collections.Generic;
using System.Text;

namespace CrewPromotion.Worker.Models
{
    public class EmployeeRequest
    {
        public List<string> EmployeeIds { get; set; } = [];
    }

    public class Evaluation
    {
        public string FiscalYear { get; set; } = string.Empty;
        public int SemiAnnual { get; set; }
        public string Kpi { get; set; } = string.Empty;
    }

    public class EmployeeResponse
    {
        public string EmployeeId { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string MiddleName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string FirstSuperVisorId { get; set; } = string.Empty;
        public List<Evaluation> Evaluation { get; set; } = [];
    }
}
