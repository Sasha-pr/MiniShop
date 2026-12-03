
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniShop.Data;
using MiniShop.Models;

namespace MiniShop.Controllers;

[Authorize(Roles = "Admin,Moderator")]
public class StockController : Controller
{
    private readonly ApplicationDbContext _db;

    public StockController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var products = await _db.Products
            .OrderBy(p => p.Name)
            .ToListAsync();

        return View(products);
    }

    // Добавляет поступившие товары в корзины ожидающих пользователей.
    // Один пользователь получает одну единицу товара.
    private async Task<int> ProcessWaitlist(
        Product product,
        int availableQuantity)
    {
        if (availableQuantity <= 0)
            return 0;

        var subscribers = await _db.ProductWaitlists
            .Where(w => w.ProductId == product.Id)
            .OrderBy(w => w.CreatedAt)
            .ThenBy(w => w.Id)
            .Take(availableQuantity)
            .ToListAsync();

        foreach (var subscriber in subscribers)
        {
            var cartItem = await _db.UserCartItems
                .FirstOrDefaultAsync(x =>
                    x.UserId == subscriber.UserId &&
                    x.ProductId == product.Id);

            if (cartItem == null)
            {
                _db.UserCartItems.Add(new UserCartItem
                {
                    UserId = subscriber.UserId,
                    ProductId = product.Id,
                    Name = product.Name,
                    Price = product.DiscountedPrice,
                    ImageUrl = product.ImageUrl,
                    Quantity = 1
                });
            }
            else
            {
                cartItem.Quantity++;
                cartItem.Name = product.Name;
                cartItem.Price = product.DiscountedPrice;
                cartItem.ImageUrl = product.ImageUrl;
            }

            _db.UserNotifications.Add(new UserNotification
            {
                UserId = subscriber.UserId,
                ProductId = product.Id,
                Message =
                    $"Товар «{product.Name}» снова появился в наличии " +
                    "и автоматически добавлен в вашу корзину. " +
                    "Вы можете перейти в корзину и оформить заказ.",
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            });

            _db.ProductWaitlists.Remove(subscriber);
        }

        return subscribers.Count;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int productId, int quantity)
    {
        if (quantity < 0 || quantity > 100000)
        {
            TempData["StockError"] =
                "Количество должно быть от 0 до 100000.";

            return RedirectToAction(nameof(Index));
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product == null)
            return NotFound();

        int oldQuantity = product.StockQuantity;

        // Считаем только новое поступление.
        int addedQuantity = Math.Max(0, quantity - oldQuantity);

        product.StockQuantity = quantity;

        int notifiedCount = 0;

        if (addedQuantity > 0)
        {
            notifiedCount = await ProcessWaitlist(
                product,
                addedQuantity);
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        if (notifiedCount > 0)
        {
            TempData["StockSuccess"] =
                $"Количество товара «{product.Name}» обновлено. " +
                $"Товар автоматически добавлен в корзины пользователей: " +
                $"{notifiedCount}. Уведомления отправлены.";
        }
        else
        {
            TempData["StockSuccess"] =
                $"Товар успешно изменён. Количество на складе: {quantity}.";
        }

        return RedirectToAction(nameof(Index));
    }
}
