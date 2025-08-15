namespace SenderOrders.Entity;

public sealed record OrderItemDto(string Id, decimal Quantity);

public sealed record OrderDto(string Id, IReadOnlyList<OrderItemDto> Items);