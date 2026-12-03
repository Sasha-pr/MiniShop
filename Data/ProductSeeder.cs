using Microsoft.EntityFrameworkCore;
using MiniShop.Models;

namespace MiniShop.Data;

public static class ProductSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db)
    {
        var products = new List<Product>
        {
            // ЭЛЕКТРОНИКА
            new()
            {
                Name = "Беспроводная мышь",
                Description = "Удобная беспроводная мышь для работы и учёбы.",
                Price = 1490m,
                ImageUrl = "https://images.unsplash.com/photo-1527814050087-3793815479db?w=600",
                Category = "Электроника",
                StockQuantity = 12
            },
            new()
            {
                Name = "Клавиатура",
                Description = "Компактная клавиатура для компьютера.",
                Price = 2290m,
                ImageUrl = "https://images.unsplash.com/photo-1587829741301-dc798b83add3?w=600",
                Category = "Электроника",
                StockQuantity = 8
            },
            new()
            {
                Name = "Портативная колонка",
                Description = "Небольшая колонка для прослушивания музыки.",
                Price = 2790m,
                ImageUrl = "https://images.unsplash.com/photo-1608043152269-423dbba4e7e1?w=600",
                Category = "Электроника",
                StockQuantity = 6
            },
            new()
            {
                Name = "Наушники беспроводные",
                Description = "Беспроводные наушники для музыки и звонков.",
                Price = 3990m,
                ImageUrl = "https://images.unsplash.com/photo-1505740420928-5e560c06d30e?w=600",
                Category = "Электроника",
                StockQuantity = 15
            },
            new()
            {
                Name = "Компьютерная мышь игровая",
                Description = "Игровая мышь с удобной формой и точным сенсором.",
                Price = 2490m,
                ImageUrl = "https://images.unsplash.com/photo-1615663245857-ac93bb7c39e7?w=600",
                Category = "Электроника",
                StockQuantity = 5
            },
            new()
            {
                Name = "Подставка для ноутбука",
                Description = "Подставка для удобного размещения ноутбука на столе.",
                Price = 1890m,
                ImageUrl = "https://images.unsplash.com/photo-1527864550417-7fd91fc51a46?w=600",
                Category = "Электроника",
                StockQuantity = 0
            },

            // АКСЕССУАРЫ
            new()
            {
                Name = "Солнцезащитные очки",
                Description = "Стильные очки для повседневного использования.",
                Price = 1790m,
                ImageUrl = "https://images.unsplash.com/photo-1511499767150-a48a237f0083?w=600",
                Category = "Аксессуары",
                StockQuantity = 9
            },
            new()
            {
                Name = "Наручные часы Sport",
                Description = "Практичные часы для повседневной жизни.",
                Price = 3590m,
                ImageUrl = "https://images.unsplash.com/photo-1523275335684-37898b6baf30?w=600",
                Category = "Аксессуары",
                StockQuantity = 4
            },
            new()
            {
                Name = "Кожаный кошелёк",
                Description = "Компактный кошелёк для карт и наличных.",
                Price = 2190m,
                ImageUrl = "https://images.unsplash.com/photo-1627123424574-724758594e93?w=600",
                Category = "Аксессуары",
                StockQuantity = 7
            },
            new()
            {
                Name = "Рюкзак городской",
                Description = "Вместительный рюкзак для учёбы, работы и прогулок.",
                Price = 4290m,
                ImageUrl = "https://images.unsplash.com/photo-1553062407-98eeb64c6a62?w=600",
                Category = "Аксессуары",
                StockQuantity = 3
            },
            new()
            {
                Name = "Ремень классический",
                Description = "Универсальный ремень для повседневного образа.",
                Price = 1290m,
                ImageUrl = "https://images.unsplash.com/photo-1624222247344-550fb8b2f6d2?w=600",
                Category = "Аксессуары",
                StockQuantity = 11
            },

            // ДОМ
            new()
            {
                Name = "Настольная лампа",
                Description = "Лампа для комфортной работы и чтения.",
                Price = 1990m,
                ImageUrl = "https://images.unsplash.com/photo-1507473885765-e6ed057f782c?w=600",
                Category = "Дом",
                StockQuantity = 7
            },
            new()
            {
                Name = "Керамическая ваза",
                Description = "Декоративная ваза для интерьера.",
                Price = 1490m,
                ImageUrl = "https://images.unsplash.com/photo-1578500494198-246f612d3b3d?w=600",
                Category = "Дом",
                StockQuantity = 5
            },
            new()
            {
                Name = "Декоративная подушка",
                Description = "Мягкая подушка для дивана или кресла.",
                Price = 990m,
                ImageUrl = "https://images.unsplash.com/photo-1584100936595-c0654b55a2e2?w=600",
                Category = "Дом",
                StockQuantity = 14
            },
            new()
            {
                Name = "Плед мягкий",
                Description = "Уютный плед для отдыха дома.",
                Price = 1790m,
                ImageUrl = "https://images.unsplash.com/photo-1600369671236-e74521d4b6ad?w=600",
                Category = "Дом",
                StockQuantity = 8
            },
            new()
            {
                Name = "Кружка керамическая",
                Description = "Керамическая кружка для чая и кофе.",
                Price = 590m,
                ImageUrl = "https://images.unsplash.com/photo-1514228742587-6b1558fcca3d?w=600",
                Category = "Дом",
                StockQuantity = 20
            },

            // КАНЦЕЛЯРИЯ
            new()
            {
                Name = "Блокнот",
                Description = "Блокнот для записей, планов и заметок.",
                Price = 390m,
                ImageUrl = "https://images.unsplash.com/photo-1531346878377-a5be20888e57?w=600",
                Category = "Канцелярия",
                StockQuantity = 20
            },
            new()
            {
                Name = "Настольный органайзер",
                Description = "Органайзер для хранения канцелярских принадлежностей.",
                Price = 890m,
                ImageUrl = "https://images.unsplash.com/photo-1494438639946-1ebd1d20bf85?w=600",
                Category = "Канцелярия",
                StockQuantity = 10
            },
            new()
            {
                Name = "Набор цветных ручек",
                Description = "Набор ярких ручек для заметок и учёбы.",
                Price = 490m,
                ImageUrl = "https://images.unsplash.com/photo-1583485088034-697b5bc54ccd?w=600",
                Category = "Канцелярия",
                StockQuantity = 18
            },
            new()
            {
                Name = "Папка для документов",
                Description = "Папка для хранения важных бумаг и документов.",
                Price = 350m,
                ImageUrl = "https://images.unsplash.com/photo-1455390582262-044cdead277a?w=600",
                Category = "Канцелярия",
                StockQuantity = 0
            },
            new()
            {
                Name = "Планер на неделю",
                Description = "Планер для записи задач и планирования недели.",
                Price = 650m,
                ImageUrl = "https://images.unsplash.com/photo-1506784983877-45594efa4cbe?w=600",
                Category = "Канцелярия",
                StockQuantity = 13
            },

            // СПОРТ
            new()
            {
                Name = "Бутылка для воды",
                Description = "Удобная бутылка для воды на каждый день.",
                Price = 790m,
                ImageUrl = "https://images.unsplash.com/photo-1602143407151-7111542de6e8?w=600",
                Category = "Спорт",
                StockQuantity = 16
            },
            new()
            {
                Name = "Коврик для фитнеса",
                Description = "Коврик для домашних тренировок и растяжки.",
                Price = 1590m,
                ImageUrl = "https://images.unsplash.com/photo-1592432678016-e910b452f9a2?w=600",
                Category = "Спорт",
                StockQuantity = 6
            },
            new()
            {
                Name = "Спортивная сумка",
                Description = "Сумка для тренировок и поездок.",
                Price = 2490m,
                ImageUrl = "https://images.unsplash.com/photo-1553062407-98eeb64c6a62?w=600",
                Category = "Спорт",
                StockQuantity = 4
            }
        };

        foreach (var product in products)
        {
            var existingProduct = await db.Products
                .FirstOrDefaultAsync(p => p.Name == product.Name);

            if (existingProduct == null)
            {
                db.Products.Add(product);
            }
            else
            {
                // Обновляем только фотографию существующего товара.
                existingProduct.ImageUrl = product.ImageUrl;
            }
        }

        await db.SaveChangesAsync();

    } 
}