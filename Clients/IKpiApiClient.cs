using CrewPromotion.Worker.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace CrewPromotion.Worker.Clients
{
    public interface IKpiApiClient
    {
        Task<List<EmployeeResponse>> GetEmployeeDataAsync(List<string> employeeIds, CancellationToken cancellationToken = default);
    }
}
