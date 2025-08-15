namespace ServerTest.Dtos;

public class OrderDto
{
    public string? Id { get; set; }
    public List<OrderItemDto>? Items { get; set; }
}