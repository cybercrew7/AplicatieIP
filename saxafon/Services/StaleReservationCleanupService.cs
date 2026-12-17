namespace saxafon.Services
{
    /// <summary>
    /// Periodically cancels pending reservations whose requested week has elapsed without approval.
    /// </summary>
    public sealed class StaleReservationCleanupService : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

        private readonly IServiceScopeFactory scopeFactory;
        private readonly ILogger<StaleReservationCleanupService> logger;

        public StaleReservationCleanupService(
            IServiceScopeFactory _scopeFactory,
            ILogger<StaleReservationCleanupService> _logger)
        {
            scopeFactory = _scopeFactory;
            logger = _logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var reservationService = scope.ServiceProvider.GetRequiredService<IReservationService>();
                    var canceled = await reservationService.AutoCancelExpiredPendingReservationsAsync();
                    if (canceled > 0)
                    {
                        logger.LogInformation("Auto-canceled {Count} expired pending reservation(s).", canceled);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "Failed to run stale pending reservation cleanup.");
                }

                try
                {
                    await Task.Delay(Interval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
