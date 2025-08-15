namespace SenderOrders.Entity;

public class HttpBaseResponse
{
    public string? Command { get; set; }
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class HttpGetMenuResponse : HttpBaseResponse
{
    public MenuData? Data { get; set; }
}