using SenderOrders.Entity;

namespace SenderOrders;

public interface ISmsClient
{
    /// <summary>
    /// Получить меню (с ценами)
    /// </summary>
    Task<IReadOnlyList<Dish>> GetMenuAsync(bool withPrice = true, CancellationToken ct = default);

    /// <summary>
    /// Отправить заказ
    /// </summary>
    Task SendOrderAsync(OrderDto order, CancellationToken ct = default);
}