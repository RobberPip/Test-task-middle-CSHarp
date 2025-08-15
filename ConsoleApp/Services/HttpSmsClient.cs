using System.Net.Http;
using System.Text.Json;
using ConsoleApp.Dtos;
using ConsoleApp.Models;
using SenderOrders; 

namespace ConsoleApp.Services;

public class HttpSmsClient : ISmsClient
{
    private readonly SenderOrders.SmsHttpClient _client;

    public HttpSmsClient(string url, string user = "", string password = "")
    {
        _client = new SenderOrders.SmsHttpClient(url, user, password);
    }

    public async Task<IReadOnlyList<Dish>> GetMenuAsync(bool withPrice = true, CancellationToken ct = default)
    {
        var response = await _client.GetMenuAsync(withPrice, ct).ConfigureAwait(false);
        var dishes = response.Select(d => new Dish
        {
            Id = d.Id ?? "",
            Article = d.Article ?? "",
            Name = d.Name ?? "",
            Price = Convert.ToDecimal(d.Price),
            IsWeighted = d.IsWeighted,
            FullPath = d.FullPath ?? "",
            Barcodes = d.Barcodes ?? new()
        }).ToArray();


        return dishes;
    }

    public async Task SendOrderAsync(OrderDto order, CancellationToken ct = default)
    {
        if (order == null) throw new ArgumentNullException(nameof(order));
        
        var httpOrder = new SenderOrders.Entity.OrderDto(
            order.Id,
            order.Items.Select(i => new SenderOrders.Entity.OrderItemDto(i.Id, i.Quantity)).ToList()
        );
        await _client.SendOrderAsync(httpOrder, ct).ConfigureAwait(false);
    }
}