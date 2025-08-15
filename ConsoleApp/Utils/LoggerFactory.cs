using Microsoft.Extensions.Configuration;
using Serilog;

namespace ConsoleApp.Utils;

public static class LoggerFactory
{
    public static ILogger CreateLogger(IConfiguration config)
    {
        var path = config["Logging:FilePath"]?.Replace("${Date}", DateTime.Now.ToString("yyyyMMdd"))
                   ?? $"test-sms-console-app-{DateTime.Now:yyyyMMdd}.log";

        return new LoggerConfiguration()
            .WriteTo.File(path, rollingInterval: RollingInterval.Day)
            .CreateLogger();
    }
}