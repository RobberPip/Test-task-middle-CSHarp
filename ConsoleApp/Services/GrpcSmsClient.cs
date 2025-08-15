using ConsoleApp.Dtos;
using ConsoleApp.Models;
using SenderOrders;

namespace ConsoleApp.Services;

public class GrpcSmsClient : ISmsClient
{
    private readonly SmsGrpcClient _client;
    public GrpcSmsClient(string grpcAddress)
    {
        _client = new SmsGrpcClient(grpcAddress);
    }

    public async Task<IReadOnlyList<Dish>> GetMenuAsync(bool withPrice = true, CancellationToken ct = default)
    {
        var serverDishes = await _client.GetMenuAsync(withPrice, ct);

        return serverDishes.Select(d => new Dish
        {
            Id = d.Id,
            Article = d.Article,
            Name = d.Name,
            Price = d.Price,
            IsWeighted = d.IsWeighted,
            FullPath = d.FullPath,
            Barcodes = d.Barcodes?.ToList() ?? new List<string>()
        }).ToList();
    }
    
    public Task SendOrderAsync(OrderDto order, CancellationToken ct = default)
    {
        var grpcOrder = new SenderOrders.Entity.OrderDto(
            order.Id,
            order.Items.Select(i => new SenderOrders.Entity.OrderItemDto(i.Id, i.Quantity)).ToList()
        );

        return _client.SendOrderAsync(grpcOrder, ct);
    }
}
