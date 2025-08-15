using ConsoleApp.Db;
using ConsoleApp.Dtos;
using ConsoleApp.Models;
using ConsoleApp.Services;
using ConsoleApp.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

var logger = LoggerFactory.CreateLogger(config);
Log.Logger = logger;

var services = new ServiceCollection();

services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(config.GetConnectionString("Default")));

services.AddHttpClient();

var transport = config["SmsClient:Transport"]?.ToLower();
if (transport == "grpc")
{
    services.AddSingleton<ISmsClient>(sp =>
        new GrpcSmsClient(config["SmsClient:GrpcAddress"] ?? ""));
}
else
{
    var httpUrl = config["SmsClient:HttpUrl"];
    if (string.IsNullOrWhiteSpace(httpUrl))
        throw new InvalidOperationException("SmsClient:HttpUrl не задан в конфигурации");

    var httpUser = config["SmsClient:HttpUser"] ?? "";
    var httpPassword = config["SmsClient:HttpPassword"] ?? "";

    services.AddSingleton<ISmsClient>(sp =>
        new HttpSmsClient(httpUrl, httpUser, httpPassword));
}

var serviceProvider = services.BuildServiceProvider();

try
{
    using (var scope = serviceProvider.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.Migrate();
    }

    var client = serviceProvider.GetRequiredService<ISmsClient>();
    var menu = await client.GetMenuAsync();
    if (menu == null || !menu.Any())
    {
        Console.WriteLine("Ошибка при получении меню");
        return;
    }
    using (var scope = serviceProvider.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var existingIds = db.Dishes.Select(d => d.Id).ToHashSet();
        foreach (var dish in menu)
        {
            if (!existingIds.Contains(dish.Id))
            {
                db.Dishes.Add(new Dish
                {
                    Id = dish.Id,
                    Name = dish.Name,
                    Article = dish.Article,
                    Price = dish.Price,
                    IsWeighted = dish.IsWeighted,
                    FullPath = dish.FullPath,
                    Barcodes = dish.Barcodes
                });
            }
        }
        db.SaveChanges();
    }
    Console.WriteLine("\nМеню:");
    foreach (var dish in menu)
    {
        Console.WriteLine($"{dish.Name} – {dish.Article} – {dish.Price}");
        Log.Information("{Name} – {Article} – {Price}", dish.Name, dish.Article, dish.Price);
    }
    OrderDto order = new();
    while (true)
    {
        Console.WriteLine("\nВведите позиции заказа (Код:Количество;... или 'exit' для выхода):");
        var input = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(input)) continue;
        if (input!.ToLower() == "exit") break;

        try
        {
            var items = input.Split(';', StringSplitOptions.RemoveEmptyEntries)
                             .Select(x => x.Split(':'))
                             .Select(parts => new OrderItemDto
                             {
                                 Id = parts[0],
                                 Quantity = decimal.Parse(parts[1])
                             })
                             .ToList();
            var invalid = items.Where(i => i.Quantity <= 0 || !menu.Any(d => d.Article == i.Id)).ToList();
            if (invalid.Any())
            {
                Console.WriteLine("Обнаружены некорректные позиции или количество <= 0. Попробуйте снова.");
                continue;
            }

            order.Items = items;

            try
            {
                await client.SendOrderAsync(order);
                Console.WriteLine("УСПЕХ");
                Log.Information("Заказ {OrderId} отправлен", order.Id);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
                Log.Error(ex, "Ошибка при отправке заказа {OrderId}", order.Id);
            }

            break;
        }
        catch
        {
            Console.WriteLine("Некорректный ввод. Попробуйте снова.");
        }
    }
}
catch (Exception ex)
{
    Log.Fatal(ex, "Ошибка при запуске приложения");
    Console.WriteLine(ex.Message);
}
finally
{
    Log.CloseAndFlush();
}
