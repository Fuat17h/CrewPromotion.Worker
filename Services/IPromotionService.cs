using CrewPromotion.Worker.Configuration;
using System;
using System.Collections.Generic;
using System.Text;

namespace CrewPromotion.Worker.Services
{
    public interface IPromotionService
    {
        Task ProcessPromotionsAsync(
            PromotionWriteMode writeMode,
            //string? debugEmployeeId = null,
            CancellationToken cancellationToken = default);
    }
}
