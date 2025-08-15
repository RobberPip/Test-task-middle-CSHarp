namespace SenderOrders.Entity; 

public sealed record Dish(
    string Id,
    string Article,
    string Name,
    decimal Price,
    bool IsWeighted,
    string? FullPath,
    List<string> Barcodes
);