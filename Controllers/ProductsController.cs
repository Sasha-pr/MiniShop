
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniShop.Data;
using MiniShop.Models;

namespace MiniShop.Controllers;

public class ProductsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _userManager;

    public ProductsController(
        ApplicationDbContext db,
        UserManager<IdentityUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(
        string? search,
        string? category,
        decimal? minPrice,
        decimal? maxPrice,
        string? availability,
        string? sort)
    {
        var query = _db.Products.AsQueryable();

        // Поиск по названию и описанию
        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchText = search.Trim();

            query = query.Where(p =>
                p.Name.Contains(searchText) ||
                p.Description.Contains(searchText));
        }

        // Фильтр по категории
        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(p => p.Category == category);
        }

        // Минимальная цена
        if (minPrice.HasValue)
        {
            query = query.Where(p => p.Price >= minPrice.Value);
        }

        // Максимальная цена
        if (maxPrice.HasValue)
        {
            query = query.Where(p => p.Price <= maxPrice.Value);
        }

        // Наличие товара
        if (availability == "available")
        {
            query = query.Where(p => p.StockQuantity > 0);
        }
        else if (availability == "out")
        {
            query = query.Where(p => p.StockQuantity <= 0);
        }

        // Получаем отфильтрованные товары
        var products = await query.ToListAsync();

        // Получаем категории
        var categories = await _db.Products
            .Where(p => p.Category != null && p.Category != "")
            .Select(p => p.Category)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();

        // Получаем рейтинги
        var ratings = await _db.ProductReviews
            .GroupBy(r => r.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                AverageRating = g.Average(r => (double)r.Rating),
                ReviewCount = g.Count()
            })
            .ToListAsync();

        // Получаем количество лайков
        var likes = await _db.ProductLikes
            .GroupBy(l => l.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                LikeCount = g.Count()
            })
            .ToListAsync();

        var averageRatings = ratings.ToDictionary(
            r => r.ProductId,
            r => r.AverageRating);

        var reviewCounts = ratings.ToDictionary(
            r => r.ProductId,
            r => r.ReviewCount);

        var likeCounts = likes.ToDictionary(
            l => l.ProductId,
            l => l.LikeCount);

        // Получаем историю просмотров текущего пользователя
        var viewCounts = new Dictionary<int, int>();

        if (User.Identity?.IsAuthenticated == true)
        {
            var userId = _userManager.GetUserId(User);

            if (!string.IsNullOrEmpty(userId))
            {
                viewCounts = await _db.ProductViewHistories
                    .Where(v => v.UserId == userId)
                    .ToDictionaryAsync(
                        v => v.ProductId,
                        v => v.ViewCount);
            }
        }

        // Сортировка
        products = sort switch
        {
            "priceAsc" => products
                .OrderBy(p => p.Price)
                .ToList(),

            "priceDesc" => products
                .OrderByDescending(p => p.Price)
                .ToList(),

            "nameAsc" => products
                .OrderBy(p => p.Name)
                .ToList(),

            "nameDesc" => products
                .OrderByDescending(p => p.Name)
                .ToList(),

            "rating" => products
                .OrderByDescending(p =>
                    averageRatings.ContainsKey(p.Id)
                        ? averageRatings[p.Id]
                        : 0)
                .ToList(),

            "popular" => products
                .OrderByDescending(p =>
                    likeCounts.ContainsKey(p.Id)
                        ? likeCounts[p.Id]
                        : 0)
                .ToList(),

            // Персональная сортировка
            "personal" => products
                .OrderByDescending(p =>
                    viewCounts.ContainsKey(p.Id)
                        ? viewCounts[p.Id]
                        : 0)
                .ThenBy(p => p.Id)
                .ToList(),

            // По умолчанию авторизованным пользователям
            // показываем чаще просматриваемые товары первыми
            _ => User.Identity?.IsAuthenticated == true
                ? products
                    .OrderByDescending(p =>
                        viewCounts.ContainsKey(p.Id)
                            ? viewCounts[p.Id]
                            : 0)
                    .ThenBy(p => p.Id)
                    .ToList()
                : products
                    .OrderBy(p => p.Id)
                    .ToList()
        };

        ViewBag.AverageRatings = averageRatings;
        ViewBag.ReviewCounts = reviewCounts;
        ViewBag.LikeCounts = likeCounts;
        ViewBag.ViewCounts = viewCounts;

        ViewBag.Categories = categories;

        ViewBag.Search = search;
        ViewBag.SelectedCategory = category;
        ViewBag.MinPrice = minPrice;
        ViewBag.MaxPrice = maxPrice;
        ViewBag.Availability = availability;
        ViewBag.Sort = sort;

        return View(products);
    }

    public async Task<IActionResult> Details(int id)
    {
        var product = await _db.Products
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product is null)
        {
            return NotFound();
        }

        // Записываем просмотр для авторизованного пользователя
        if (User.Identity?.IsAuthenticated == true)
        {
            var userId = _userManager.GetUserId(User);

            if (!string.IsNullOrEmpty(userId))
            {
                var history = await _db.ProductViewHistories
                    .FirstOrDefaultAsync(v =>
                        v.UserId == userId &&
                        v.ProductId == id);

                if (history == null)
                {
                    history = new ProductViewHistory
                    {
                        UserId = userId,
                        ProductId = id,
                        ViewCount = 1,
                        LastViewedAt = DateTime.UtcNow
                    };

                    _db.ProductViewHistories.Add(history);
                }
                else
                {
                    history.ViewCount++;
                    history.LastViewedAt = DateTime.UtcNow;
                }

                await _db.SaveChangesAsync();
            }
        }

        ViewBag.Reviews = await _db.ProductReviews
            .Where(r => r.ProductId == id)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        ViewBag.LikeCount = await _db.ProductLikes
            .CountAsync(x => x.ProductId == id);

        ViewBag.HasLiked = false;

        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user != null)
            {
                ViewBag.HasLiked = await _db.ProductLikes.AnyAsync(
                    x => x.ProductId == id && x.UserId == user.Id);
            }
        }

        var ratings = await _db.ProductReviews
            .Where(r => r.ProductId == id)
            .Select(r => (double)r.Rating)
            .ToListAsync();

        ViewBag.AverageRating = ratings.Count == 0
            ? 0
            : ratings.Average();

        ViewBag.ReviewCount = ratings.Count;

        return View(product);
    }
}
