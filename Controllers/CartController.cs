using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using MiniShop.Data;
using MiniShop.Models;

namespace MiniShop.Controllers;

public class CartController : Controller
{
    private const string CartKey = "MiniShopCart";

    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public CartController(
        ApplicationDbContext db,
        UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    private bool IsLoggedIn =>
        User.Identity?.IsAuthenticated == true;

    private string UserId =>
        _userManager.GetUserId(User)!;

    private List<CartItem> GetSessionCart()
    {
        var json = HttpContext.Session.GetString(CartKey);

        return string.IsNullOrEmpty(json)
            ? new List<CartItem>()
            : JsonSerializer.Deserialize<List<CartItem>>(json)
                ?? new List<CartItem>();
    }

    private void SaveSessionCart(List<CartItem> cart)
    {
        HttpContext.Session.SetString(
            CartKey,
            JsonSerializer.Serialize(cart));
    }

    // Получаем список цветов товара.
    private static List<string> GetProductColors(Product product)
    {
        if (string.IsNullOrWhiteSpace(product.Colors))
            return new List<string>();

        return product.Colors
            .Split(
                new[] { '\r', '\n', ',', ';' },
                StringSplitOptions.RemoveEmptyEntries)
            .Select(color => color.Trim())
            .Where(color => !string.IsNullOrWhiteSpace(color))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    // Получаем фотографию товара для выбранного цвета.
    // Если отдельная фотография не задана, используем основную.
    private static string GetColorImageUrl(
        Product product,
        string? color)
    {
        if (string.IsNullOrWhiteSpace(color) ||
            string.IsNullOrWhiteSpace(product.ColorImages))
        {
            return product.ImageUrl ?? "";
        }

        try
        {
            var images =
                JsonSerializer.Deserialize<Dictionary<string, string>>(
                    product.ColorImages);

            if (images != null)
            {
                var image = images.FirstOrDefault(x =>
                    string.Equals(
                        x.Key.Trim(),
                        color.Trim(),
                        StringComparison.OrdinalIgnoreCase));

                if (!string.IsNullOrWhiteSpace(image.Value))
                {
                    return image.Value.Trim();
                }
            }
        }
        catch (JsonException)
        {
            // Если JSON повреждён, используем основное изображение.
        }
        catch (ArgumentNullException)
        {
            // Если данные отсутствуют, используем основное изображение.
        }

        return product.ImageUrl ?? "";
    }

    // Проверяем выбранный цвет и возвращаем его точное название.
    private static bool TryGetProductColor(
        Product product,
        string? selectedColor,
        out string color)
    {
        color = "";

        var availableColors = GetProductColors(product);

        // Если у товара нет вариантов цвета, выбор не требуется.
        if (availableColors.Count == 0)
            return string.IsNullOrWhiteSpace(selectedColor);

        if (string.IsNullOrWhiteSpace(selectedColor))
            return false;

        var foundColor = availableColors.FirstOrDefault(
            x => string.Equals(
                x,
                selectedColor.Trim(),
                StringComparison.OrdinalIgnoreCase));

        if (foundColor == null)
            return false;

        color = foundColor;
        return true;
    }

    private async Task<List<CartItem>> GetCartAsync()
    {
        if (!IsLoggedIn)
            return GetSessionCart();

        return await _db.UserCartItems
            .Where(x => x.UserId == UserId)
            .Select(x => new CartItem
            {
                ProductId = x.ProductId,
                Name = x.Name,
                Price = x.Price,
                ImageUrl = x.ImageUrl,
                Quantity = x.Quantity,
                Color = x.Color
            })
            .ToListAsync();
    }

    // Создание уведомления для авторизованного пользователя.
    private void AddNotification(
        string userId,
        int productId,
        string message)
    {
        _db.UserNotifications.Add(new UserNotification
        {
            UserId = userId,
            ProductId = productId,
            Message = message,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cart = await GetCartAsync();

        foreach (var item in cart)
        {
            var product = await _db.Products
                .FirstOrDefaultAsync(p => p.Id == item.ProductId);

            if (product != null)
            {
                item.Name = product.Name;
                item.ImageUrl = GetColorImageUrl(product, item.Color);
                item.Price = product.DiscountedPrice;
            }
        }

        if (IsLoggedIn)
        {
            var dbItems = await _db.UserCartItems
                .Where(x => x.UserId == UserId)
                .ToListAsync();

            foreach (var dbItem in dbItems)
            {
                var product = await _db.Products
                    .FirstOrDefaultAsync(p => p.Id == dbItem.ProductId);

                if (product != null)
                {
                    dbItem.Name = product.Name;
                    dbItem.ImageUrl = GetColorImageUrl(product, dbItem.Color);
                    dbItem.Price = product.DiscountedPrice;
                }
            }

            await _db.SaveChangesAsync();
        }
        else
        {
            SaveSessionCart(cart);
        }

        var cartProductIds = cart
            .Select(x => x.ProductId)
            .Distinct()
            .ToList();

        var cartCategories = await _db.Products
            .Where(p => cartProductIds.Contains(p.Id))
            .Select(p => p.Category)
            .Distinct()
            .ToListAsync();

        var recommendations = new List<Product>();

        if (cartCategories.Count > 0)
        {
            recommendations = await _db.Products
                .Where(p =>
                    cartCategories.Contains(p.Category) &&
                    p.StockQuantity > 0)
                .OrderByDescending(p => p.StockQuantity)
                .ThenBy(p => p.Name)
                .Take(40)
                .ToListAsync();
        }

        ViewBag.Recommendations = recommendations;
        ViewBag.CartProductIds = cartProductIds;
        ViewBag.CartCount = cart.Sum(x => x.Quantity);

        return View(cart);
    }

    [HttpGet]
    public async Task<IActionResult> Count()
    {
        var cart = await GetCartAsync();

        return Json(new { count = cart.Sum(x => x.Quantity) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int id, string? color = null)
    {
        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
        {
            return NotFound(new
            {
                message = "Товар не найден."
            });
        }

        // Проверяем, что выбранный цвет действительно доступен.
        if (!TryGetProductColor(product, color, out var selectedColor))
        {
            return BadRequest(new
            {
                message = GetProductColors(product).Count > 0
                    ? "Выберите один из доступных цветов товара."
                    : "Для этого товара выбор цвета не предусмотрен."
            });
        }

        if (product.StockQuantity <= 0)
        {
            return BadRequest(new
            {
                message = "Товар закончился."
            });
        }

        var cart = await GetCartAsync();

        // Остаток общий для всех цветов одного товара.
        int totalQuantityInCart = cart
            .Where(x => x.ProductId == id)
            .Sum(x => x.Quantity);

        if (totalQuantityInCart >= product.StockQuantity)
        {
            return BadRequest(new
            {
                message = $"Доступно только {product.StockQuantity} шт."
            });
        }

        var price = product.DiscountedPrice;
        var selectedImageUrl = GetColorImageUrl(product, selectedColor);

        if (IsLoggedIn)
        {
            var item = await _db.UserCartItems.FirstOrDefaultAsync(
                x => x.UserId == UserId &&
                     x.ProductId == id &&
                     x.Color == selectedColor);

            if (item == null)
            {
                _db.UserCartItems.Add(new UserCartItem
                {
                    UserId = UserId,
                    ProductId = product.Id,
                    Name = product.Name,
                    Price = price,
                    ImageUrl = selectedImageUrl,
                    Quantity = 1,
                    Color = selectedColor
                });
            }
            else
            {
                item.Quantity++;
                item.Price = price;
                item.Name = product.Name;
                item.ImageUrl = selectedImageUrl;
            }

            string colorText = string.IsNullOrWhiteSpace(selectedColor)
                ? ""
                : $" Цвет: {selectedColor}.";

            AddNotification(
                UserId,
                product.Id,
                $"Товар «{product.Name}» добавлен в корзину.{colorText}");

            await _db.SaveChangesAsync();

            var count = await _db.UserCartItems
                .Where(x => x.UserId == UserId)
                .SumAsync(x => (int?)x.Quantity) ?? 0;

            return Json(new
            {
                success = true,
                count,
                message = "Товар добавлен в корзину."
            });
        }

        var sessionCart = GetSessionCart();

        var sessionItem = sessionCart.FirstOrDefault(
            x => x.ProductId == id &&
                 string.Equals(
                     x.Color ?? "",
                     selectedColor,
                     StringComparison.OrdinalIgnoreCase));

        if (sessionItem == null)
        {
            sessionCart.Add(new CartItem
            {
                ProductId = product.Id,
                Name = product.Name,
                Price = price,
                ImageUrl = selectedImageUrl,
                Quantity = 1,
                Color = selectedColor
            });
        }
        else
        {
            sessionItem.Quantity++;
            sessionItem.Price = price;
            sessionItem.Name = product.Name;
            sessionItem.ImageUrl = selectedImageUrl;
        }

        SaveSessionCart(sessionCart);

        return Json(new
        {
            success = true,
            count = sessionCart.Sum(x => x.Quantity),
            message = "Товар добавлен в корзину."
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddRecommendation(int id)
    {
        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
        {
            TempData["CheckoutError"] = "Товар не найден.";
            return RedirectToAction(nameof(Index));
        }

        if (product.StockQuantity <= 0)
        {
            TempData["CheckoutError"] =
                "К сожалению, товар закончился.";

            return RedirectToAction(nameof(Index));
        }

        // Если у рекомендованного товара есть цвета,
        // сначала отправляем покупателя на страницу выбора цвета.
        if (GetProductColors(product).Count > 0)
        {
            return RedirectToAction(
                "Details",
                "Products",
                new { id = product.Id });
        }

        if (IsLoggedIn)
        {
            var cart = await GetCartAsync();

            int quantityInCart = cart
                .Where(x => x.ProductId == id)
                .Sum(x => x.Quantity);

            if (quantityInCart >= product.StockQuantity)
            {
                TempData["CheckoutError"] =
                    $"Доступно только {product.StockQuantity} шт.";

                return RedirectToAction(nameof(Index));
            }

            var item = await _db.UserCartItems
                .FirstOrDefaultAsync(x =>
                    x.UserId == UserId &&
                    x.ProductId == id &&
                    x.Color == "");

            if (item == null)
            {
                _db.UserCartItems.Add(new UserCartItem
                {
                    UserId = UserId,
                    ProductId = product.Id,
                    Name = product.Name,
                    Price = product.DiscountedPrice,
                    ImageUrl = product.ImageUrl,
                    Quantity = 1,
                    Color = ""
                });
            }
            else
            {
                item.Quantity++;
                item.Name = product.Name;
                item.Price = product.DiscountedPrice;
                item.ImageUrl = product.ImageUrl;
            }

            AddNotification(
                UserId,
                product.Id,
                $"Рекомендованный товар «{product.Name}» добавлен в корзину.");

            await _db.SaveChangesAsync();
        }
        else
        {
            var cart = GetSessionCart();

            int quantityInCart = cart
                .Where(x => x.ProductId == id)
                .Sum(x => x.Quantity);

            if (quantityInCart >= product.StockQuantity)
            {
                TempData["CheckoutError"] =
                    $"Доступно только {product.StockQuantity} шт.";

                return RedirectToAction(nameof(Index));
            }

            var item = cart.FirstOrDefault(
                x => x.ProductId == id &&
                     string.IsNullOrWhiteSpace(x.Color));

            if (item == null)
            {
                cart.Add(new CartItem
                {
                    ProductId = product.Id,
                    Name = product.Name,
                    Price = product.DiscountedPrice,
                    ImageUrl = product.ImageUrl,
                    Quantity = 1,
                    Color = ""
                });
            }
            else
            {
                item.Quantity++;
                item.Price = product.DiscountedPrice;
                item.Name = product.Name;
                item.ImageUrl = product.ImageUrl;
            }

            SaveSessionCart(cart);
        }

        TempData["CheckoutSuccess"] =
            $"Товар «{product.Name}» добавлен в корзину.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(
        [Bind("CustomerName,Phone,Address,PaymentMethod,Comment")]
        Order order)
    {
        if (!IsLoggedIn)
        {
            return RedirectToAction(
                "Login", "Account", new { returnUrl = "/Cart" });
        }

        var user = await _userManager.GetUserAsync(User);

        if (user == null)
        {
            return RedirectToAction(
                "Login", "Account", new { returnUrl = "/Cart" });
        }

        var cart = await GetCartAsync();

        if (cart.Count == 0)
        {
            TempData["CheckoutError"] = "Корзина пуста.";
            return RedirectToAction(nameof(Index));
        }

        order.Address = order.Address?.Trim() ?? "";

        if (!ModelState.IsValid)
        {
            TempData["CheckoutError"] =
                "Проверьте заполнение данных заказа. Укажите полный адрес: город, улицу и номер дома.";

            return RedirectToAction(nameof(Index));
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        int unavailableProductId = 0;
        string unavailableProductName = "";

        foreach (var item in cart)
        {
            var product = await _db.Products
                .FirstOrDefaultAsync(p => p.Id == item.ProductId);

            if (product == null)
            {
                unavailableProductId = item.ProductId;
                unavailableProductName = item.Name;
                break;
            }

            // Проверка и списание выполняются для каждой позиции.
            // Поэтому суммарное количество всех цветов не превысит остаток.
            int updatedRows = await _db.Products
                .Where(p =>
                    p.Id == item.ProductId &&
                    p.StockQuantity >= item.Quantity)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        p => p.StockQuantity,
                        p => p.StockQuantity - item.Quantity));

            if (updatedRows == 0)
            {
                unavailableProductId = product.Id;
                unavailableProductName = product.Name;
                break;
            }

            item.Name = product.Name;
            item.ImageUrl = GetColorImageUrl(product, item.Color);
            item.Price = product.DiscountedPrice;
        }

        if (unavailableProductId > 0)
        {
            await transaction.RollbackAsync();

            if (IsLoggedIn)
            {
                // Удаляем все цветовые варианты недоступного товара.
                var unavailableItems = await _db.UserCartItems
                    .Where(x =>
                        x.UserId == user.Id &&
                        x.ProductId == unavailableProductId)
                    .ToListAsync();

                if (unavailableItems.Count > 0)
                {
                    _db.UserCartItems.RemoveRange(unavailableItems);
                }
            }
            else
            {
                var sessionCart = GetSessionCart();

                sessionCart.RemoveAll(
                    x => x.ProductId == unavailableProductId);

                SaveSessionCart(sessionCart);
            }

            var productStillExists = await _db.Products
                .AnyAsync(p => p.Id == unavailableProductId);

            if (productStillExists)
            {
                bool alreadyWaiting = await _db.ProductWaitlists
                    .AnyAsync(w =>
                        w.UserId == user.Id &&
                        w.ProductId == unavailableProductId);

                if (!alreadyWaiting)
                {
                    _db.ProductWaitlists.Add(new ProductWaitlist
                    {
                        UserId = user.Id,
                        ProductId = unavailableProductId,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                AddNotification(
                    user.Id,
                    unavailableProductId,
                    $"Товар «{unavailableProductName}» закончился. " +
                    "Он удалён из вашей корзины, а вы возвращены в лист ожидания.");
            }
            else
            {
                AddNotification(
                    user.Id,
                    0,
                    $"Товар «{unavailableProductName}» больше недоступен. " +
                    "Он удалён из вашей корзины.");
            }

            await _db.SaveChangesAsync();

            TempData["CheckoutError"] =
                $"Товар «{unavailableProductName}» уже закончился. " +
                "Он удалён из корзины, а вы возвращены в лист ожидания. " +
                "Остальные товары остались в корзине.";

            return RedirectToAction(nameof(Index));
        }

        order.Id = 0;
        order.UserId = user.Id;
        order.CustomerEmail = user.Email ?? user.UserName ?? "Не указан";
        order.CreatedAt = DateTime.UtcNow;
        order.Status = "Новый";
        order.Total = cart.Sum(x => x.Price * x.Quantity);

        order.Items = cart.Select(x => new OrderItem
        {
            ProductId = x.ProductId,
            ProductName = x.Name,
            Price = x.Price,
            Quantity = x.Quantity,
            Color = x.Color
        }).ToList();

        _db.Orders.Add(order);

        if (IsLoggedIn)
        {
            var cartItems = await _db.UserCartItems
                .Where(x => x.UserId == user.Id)
                .ToListAsync();

            _db.UserCartItems.RemoveRange(cartItems);
        }

        SaveSessionCart(new List<CartItem>());

        await _db.SaveChangesAsync();

        // Уведомление об успешном оформлении заказа.
        AddNotification(
            user.Id,
            order.Items.FirstOrDefault()?.ProductId ?? 0,
            $"Ваш заказ №{order.Id} успешно оформлен. " +
            $"Сумма заказа: {order.Total:N2} ₽. " +
            "Текущий статус: Новый.");

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["CheckoutSuccess"] =
            $"Заказ №{order.Id} успешно оформлен!";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(
        int id,
        string? color = null)
    {
        string productName = "Товар";

        color = color?.Trim() ?? "";

        if (IsLoggedIn)
        {
            var item = await _db.UserCartItems
                .FirstOrDefaultAsync(x =>
                    x.UserId == UserId &&
                    x.ProductId == id &&
                    x.Color == color);

            if (item != null)
            {
                productName = item.Name;

                _db.UserCartItems.Remove(item);

                string colorText = string.IsNullOrWhiteSpace(item.Color)
                    ? ""
                    : $" (цвет: {item.Color})";

                AddNotification(
                    UserId,
                    id,
                    $"Товар «{productName}»{colorText} удалён из корзины.");

                await _db.SaveChangesAsync();
            }
        }
        else
        {
            var cart = GetSessionCart();

            var item = cart.FirstOrDefault(
                x => x.ProductId == id &&
                     string.Equals(
                         x.Color ?? "",
                         color,
                         StringComparison.OrdinalIgnoreCase));

            if (item != null)
            {
                productName = item.Name;
                cart.Remove(item);
            }

            SaveSessionCart(cart);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear()
    {
        if (IsLoggedIn)
        {
            var items = await _db.UserCartItems
                .Where(x => x.UserId == UserId)
                .ToListAsync();

            if (items.Count > 0)
            {
                _db.UserCartItems.RemoveRange(items);

                AddNotification(
                    UserId,
                    0,
                    "Ваша корзина полностью очищена.");

                await _db.SaveChangesAsync();
            }
        }

        SaveSessionCart(new List<CartItem>());

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin,Moderator")]
    [HttpGet]
    public async Task<IActionResult> PendingCount()
    {
        var lastRequestMessages = await _db.ChatMessages
            .Where(m => m.SupportRequestId != null)
            .GroupBy(m => m.SupportRequestId)
            .Select(g => g.OrderByDescending(m => m.Id)
                .Select(m => new { m.IsStaff })
                .First())
            .ToListAsync();

        var count = lastRequestMessages.Count(m => !m.IsStaff);

        return Json(new { count });
    }
}
