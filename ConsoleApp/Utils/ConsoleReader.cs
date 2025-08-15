using ConsoleApp.Dtos;
using ConsoleApp.Models;

namespace ConsoleApp.Utils;

public static class ConsoleReader
{
    public static OrderDto ReadOrderFromConsole(IReadOnlyList<Dish> menu)
    {
        while (true)
        {
            Console.WriteLine("Введите заказ: Код1:Кол-во1;Код2:Кол-во2;...");
            var line = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(line)) continue;

            try
            {
                var order = new OrderDto();
                var parts = line.Split(';', StringSplitOptions.RemoveEmptyEntries);
                foreach (var part in parts)
                {
                    var kv = part.Split(':', 2);
                    var dish = menu.FirstOrDefault(d => d.Article == kv[0]);
                    if (dish == null) throw new Exception($"Код {kv[0]} не найден");
                    var quantity = decimal.Parse(kv[1]);
                    if (quantity <= 0) throw new Exception($"Количество должно быть > 0");
                    order.Items.Add(new OrderItemDto { Id = dish.Id, Quantity = quantity });
                }
                return order;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка ввода: {ex.Message}. Попробуйте снова.");
            }
        }
    }
}
