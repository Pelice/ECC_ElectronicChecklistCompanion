using ECC.Core;

namespace ECC.Web.Services
{
    public sealed class SimConnectConnectionMonitor : BackgroundService
    {
        private readonly ISimConnectReader _reader;
        private readonly SimConnectConnectionStatus _status;
        private readonly ILogger<SimConnectConnectionMonitor> _logger;
        private readonly TimeSpan _pollingInterval;

        public SimConnectConnectionMonitor(
            ISimConnectReader reader,
            SimConnectConnectionStatus status,
            IConfiguration configuration,
            ILogger<SimConnectConnectionMonitor> logger)
        {
            _reader = reader;
            _status = status;
            _logger = logger;
            _pollingInterval = TimeSpan.FromSeconds(
                int.TryParse(configuration["SimConnect:PollingIntervalSeconds"], out var seconds) && seconds > 0
                    ? seconds
                    : 5);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        var connected = await _reader.CheckConnectionAsync(stoppingToken);
                        _status.SetConnected(connected);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug(ex, "SimConnect connection check failed");
                        _status.SetConnected(false);
                    }

                    try
                    {
                        await Task.Delay(_pollingInterval, stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                }
            }
            finally
            {
                _status.SetConnected(false);
            }
        }
    }
}
