namespace ConsoleApp.Dtos;

public class OrderDto
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public List<OrderItemDto> Items { get; set; } = new();
}
