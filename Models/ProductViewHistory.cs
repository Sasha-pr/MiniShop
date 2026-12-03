
namespace MiniShop.Models;

public class ProductViewHistory
{
    public int Id { get; set; }

    public string UserId { get; set; } = "";

    public int ProductId { get; set; }

    public int ViewCount { get; set; }

    public DateTime LastViewedAt { get; set; }
}
