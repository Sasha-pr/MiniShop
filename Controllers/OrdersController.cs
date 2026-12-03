
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniShop.Data;
using MiniShop.Models;

namespace MiniShop.Controllers;

[Authorize(Roles = "Moderator,Admin")]
public class OrdersController : Controller
{
    private readonly ApplicationDbContext _db;

    public OrdersController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var orders = await _db.Orders
            .Include(o => o.Items)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        return View(orders);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
            return NotFound();

        var history = await _db.OrderStatusHistories
            .Where(h => h.OrderId == id)
            .OrderByDescending(h => h.ChangedAt)
            .ToListAsync();

        ViewBag.StatusHistory = history;

        return View(order);
    }

    // Обрабатываем лист ожидания при поступлении товара.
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

    // Возвращаем товары на склад и обрабатываем лист ожидания.
    private async Task RestoreStock(int orderId)
    {
        var items = await _db.OrderItems
            .Where(i => i.OrderId == orderId)
            .ToListAsync();

        foreach (var item in items)
        {
            var product = await _db.Products
                .FirstOrDefaultAsync(p => p.Id == item.ProductId);

            if (product != null)
            {
                product.StockQuantity += item.Quantity;

                await ProcessWaitlist(product, item.Quantity);
            }
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, string status)
    {
        string[] allowedStatuses =
        {
            "Новый",
            "В обработке",
            "Отправлен",
            "Завершён",
            "Отменён"
        };

        if (!allowedStatuses.Contains(status))
        {
            TempData["OrderError"] =
                "Недопустимый статус заказа.";

            return RedirectToAction(nameof(Details), new { id });
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
            return NotFound();

        if (order.Status == "Отменён" && status != "Отменён")
        {
            TempData["OrderError"] =
                "Отменённый заказ нельзя возобновить.";

            return RedirectToAction(nameof(Details), new { id });
        }

        string oldStatus = order.Status;

        if (oldStatus != status)
        {
            var history = new OrderStatusHistory
            {
                OrderId = order.Id,
                OldStatus = oldStatus,
                NewStatus = status,
                ChangedAt = DateTime.UtcNow,
                ChangedByUserId =
                    User.FindFirstValue(ClaimTypes.NameIdentifier) ?? ""
            };

            _db.OrderStatusHistories.Add(history);

            if (!string.IsNullOrEmpty(order.UserId))
            {
                _db.UserNotifications.Add(new UserNotification
                {
                    UserId = order.UserId,
                    ProductId = order.Items.FirstOrDefault()?.ProductId ?? 0,
                    Message =
                        $"Статус вашего заказа №{order.Id} изменён: " +
                        $"{oldStatus} → {status}.",
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        // При отмене возвращаем товары на склад.
        if (status == "Отменён" && oldStatus != "Отменён")
        {
            await RestoreStock(id);
        }

        if (status == "Завершён" && order.CompletedAt == null)
        {
            order.CompletedAt = DateTime.UtcNow;
        }

        order.Status = status;

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["OrderSuccess"] =
            "Статус заказа обновлён.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        var order = await _db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
            return NotFound();

        if (order.Status != "Отменён")
        {
            await RestoreStock(id);
        }

        _db.OrderItems.RemoveRange(order.Items);
        _db.Orders.Remove(order);

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["OrderSuccess"] =
            $"Заказ №{id} удалён. Остатки обработаны.";

        return RedirectToAction(nameof(Index));
    }
}
