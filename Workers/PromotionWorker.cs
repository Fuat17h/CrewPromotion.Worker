using CrewPromotion.Worker.Configuration;
using CrewPromotion.Worker.Services;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Text;

namespace CrewPromotion.Worker.Workers
{
    public class PromotionWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<PromotionWorker> _logger;
        private readonly PromotionOptions _options;
        private int _isRunning = 0;

        public PromotionWorker(
            IServiceScopeFactory scopeFactory,
            ILogger<PromotionWorker> logger,
            IOptions<PromotionOptions> options)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _options = options.Value;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("PromotionWorker STARTED | Mode: {WriteMode} | IntervalHours: {Hours}",
                _options.WriteMode, _options.IntervalHours);

            if (_options.RunOnStartup)
            {
                await RunOnceAsync(stoppingToken);
            }

            using var timer = new PeriodicTimer(TimeSpan.FromHours(_options.IntervalHours));
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RunOnceAsync(stoppingToken);
            }

            _logger.LogInformation("PromotionWorker STOPPED");
        }

        private async Task RunOnceAsync(CancellationToken stoppingToken)
        {
            if (Interlocked.Exchange(ref _isRunning, 1) == 1) return;

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IPromotionService>();
                await service.ProcessPromotionsAsync(_options.WriteMode, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Graceful shutdown
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PromotionWorker encountered an unhandled error");
            }
            finally
            {
                Interlocked.Exchange(ref _isRunning, 0);
            }
        }
    }
}
