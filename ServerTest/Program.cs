
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Newtonsoft.Json;
using System.Text;
using ServerTest;

// Тестовый сервер который не нужно было создовать по ТЗ
// Был создан в рамках тестирования запросов
var builder = WebApplication.CreateBuilder(args);

// CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddGrpc();

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5001, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http1AndHttp2;
        listenOptions.UseHttps();
    });
    
    options.ListenAnyIP(5000, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http1;
    });
});

var app = builder.Build();


app.MapGrpcService<SmsTestGrpcService>();


app.UseCors();


app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/http"))
    {
        string authHeader = context.Request.Headers["Authorization"];

        if (!string.IsNullOrWhiteSpace(authHeader) && authHeader.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
        {
            var encoded = authHeader["Basic ".Length..].Trim();
            var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
            var parts = decoded.Split(':');

            if (parts.Length == 2 && parts[0] == "user" && parts[1] == "pass")
            {
                await next();
                return;
            }
        }

        context.Response.StatusCode = 401;
        context.Response.Headers["WWW-Authenticate"] = "Basic realm=\"TestServer\"";
    }
    else
    {
        await next();
    }
});


app.MapPost("/http", async (HttpContext context) =>
{
    var body = await new StreamReader(context.Request.Body).ReadToEndAsync();
    dynamic? request = null;
    try { request = JsonConvert.DeserializeObject<dynamic>(body); } catch { }

    object response;

    if (request != null && request.command == "GetMenu")
    {
        bool withPrice = request.commandParameters.withPrice != null && request.commandParameters.withPrice == true;

        response = new
        {
            Command = "GetMenu",
            Success = true,
            ErrorMessage = "",
            Data = new
            {
                MenuItems = new[]
                {
                    new 
                    { 
                        Id = "1", 
                        Name = "Пельмени", 
                        Article = "A1", 
                        Price = withPrice ? 250.0 : (double?)null, 
                        IsWeighted = false, 
                        FullPath = "Горячее", 
                        Barcodes = new string[0] 
                    },
                    new 
                    { 
                        Id = "2", 
                        Name = "Борщ", 
                        Article = "A2", 
                        Price = withPrice ? 150.0 : (double?)null, 
                        IsWeighted = false, 
                        FullPath = "Супы", 
                        Barcodes = new string[0] 
                    }
                }
            }
        };
    }
    else if (request != null && request.command == "SendOrder" && request.commandParameters != null)
    {
        response = new { Command = "SendOrder", Success = true, ErrorMessage = "" };
    }
    else
    {
        response = new { Success = false, ErrorMessage = "Некорректный запрос" };
    }

    context.Response.ContentType = "application/json";
    await context.Response.WriteAsync(JsonConvert.SerializeObject(response));
});

app.Run();


