using ConsoleApp.Dtos;
using ConsoleApp.Models;

namespace ConsoleApp.Services;

public interface ISmsClient
{
    Task<IReadOnlyList<Dish>> GetMenuAsync(bool withPrice = true, CancellationToken ct = default);
    Task SendOrderAsync(OrderDto order, CancellationToken ct = default);
}
