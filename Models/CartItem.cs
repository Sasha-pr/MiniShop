namespace MiniShop.Models;

public class CartItem
{
    public int ProductId { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public string ImageUrl { get; set; } = "";

    // Выбранный цвет товара
    public string Color { get; set; } = "";

    public int Quantity { get; set; }
    public decimal Total => Price * Quantity;
}

