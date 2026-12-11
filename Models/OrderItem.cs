namespace MiniShop.Models;

public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public int ProductId { get; set; }

    public string ProductName { get; set; } = "";

    // Цвет товара в заказе
    public string Color { get; set; } = "";

    public decimal Price { get; set; }

    public int Quantity { get; set; }

    public Order? Order { get; set; }
}
