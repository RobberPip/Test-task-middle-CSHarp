using Microsoft.Extensions.Configuration;
using Serilog;

namespace AppEnvironment.Services
{
    public class LoggingService
    {
        private readonly ILogger _logger;

        public LoggingService(IConfiguration config)
        {
            var path = config["Logging:FilePath"]?.Replace("${Date}", DateTime.Now.ToString("yyyyMMdd"))
                       ?? $"test-sms-wpf-app-{DateTime.Now:yyyyMMdd}.log";

            _logger = new LoggerConfiguration()
                .WriteTo.File(path, rollingInterval: RollingInterval.Day)
                .CreateLogger();
        }

        public void LogChange(string message)
        {
            _logger.Information(message);
        }
    }
}
