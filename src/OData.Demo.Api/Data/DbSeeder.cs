using Microsoft.EntityFrameworkCore;
using OData.Demo.Api.Domain;

namespace OData.Demo.Api.Data;

/// <summary>
/// Popula o banco SQLite com dados determinísticos (Random com seed fixo) para que a demo
/// seja reproduzível e tenha volume suficiente para paginação e agregação.
/// </summary>
public static class DbSeeder
{
    public static void Seed(AppDbContext db, bool force = false)
    {
        if (force)
        {
            db.OrderLines.RemoveRange(db.OrderLines);
            db.Orders.RemoveRange(db.Orders);
            db.Products.RemoveRange(db.Products);
            db.Customers.RemoveRange(db.Customers);
            db.Categories.RemoveRange(db.Categories);
            db.SaveChanges();
        }

        if (db.Categories.Any()) return;

        var rnd = new Random(42);

        var categoryNames = new[]
        {
            "Books", "Electronics", "Home & Kitchen", "Toys",
            "Sports", "Beauty", "Garden", "Office"
        };
        var categories = categoryNames
            .Select((n, i) => new Category { Name = n, Slug = n.ToLower().Replace(" & ", "-").Replace(" ", "-") })
            .ToList();
        db.Categories.AddRange(categories);
        db.SaveChanges();

        var adjectives = new[] { "Pro", "Max", "Lite", "Ultra", "Eco", "Prime", "Smart", "Classic", "Plus", "Mini" };
        var nouns = new[] { "Widget", "Gadget", "Gizmo", "Device", "Tool", "Kit", "Set", "Pack", "Unit", "Box" };

        var products = new List<Product>();
        for (int i = 0; i < 200; i++)
        {
            var cat = categories[rnd.Next(categories.Count)];
            var name = $"{adjectives[rnd.Next(adjectives.Length)]} {nouns[rnd.Next(nouns.Length)]} {i + 1}";
            products.Add(new Product
            {
                Name = name,
                Sku = $"SKU-{i + 1:D5}",
                Price = Math.Round((decimal)(rnd.NextDouble() * 490 + 10), 2),
                Stock = rnd.Next(0, 500),
                Rating = Math.Round(rnd.NextDouble() * 4 + 1, 1),
                IsDiscontinued = rnd.NextDouble() < 0.1,
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-rnd.Next(0, 900)),
                CategoryId = cat.Id
            });
        }
        db.Products.AddRange(products);
        db.SaveChanges();

        var firstNames = new[] { "Ana", "Bruno", "Carla", "Diego", "Elena", "Felipe", "Gabriela", "Hugo", "Iris", "João" };
        var lastNames = new[] { "Silva", "Souza", "Costa", "Pereira", "Almeida", "Lima", "Gomes", "Ribeiro", "Martins", "Rocha" };
        var countries = new[] { "BR", "US", "PT", "ES", "DE", "FR", "GB", "IT" };

        var customers = new List<Customer>();
        for (int i = 0; i < 100; i++)
        {
            var fn = firstNames[rnd.Next(firstNames.Length)];
            var ln = lastNames[rnd.Next(lastNames.Length)];
            customers.Add(new Customer
            {
                Name = $"{fn} {ln}",
                Email = $"{fn.ToLower()}.{ln.ToLower()}{i + 1}@example.com",
                Tier = (CustomerTier)rnd.Next(0, 4),
                Country = countries[rnd.Next(countries.Length)],
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-rnd.Next(0, 1200))
            });
        }
        db.Customers.AddRange(customers);
        db.SaveChanges();

        var statuses = Enum.GetValues<OrderStatus>();
        var orders = new List<Order>();
        for (int i = 0; i < 400; i++)
        {
            var customer = customers[rnd.Next(customers.Count)];
            var status = statuses[rnd.Next(statuses.Length)];
            var createdAt = DateTimeOffset.UtcNow.AddDays(-rnd.Next(0, 700));
            orders.Add(new Order
            {
                CustomerId = customer.Id,
                Status = status,
                CreatedAt = createdAt,
                ShippedAt = status is OrderStatus.Shipped or OrderStatus.Delivered
                    ? createdAt.AddDays(rnd.Next(1, 10))
                    : null
            });
        }
        db.Orders.AddRange(orders);
        db.SaveChanges();

        var lines = new List<OrderLine>();
        foreach (var order in orders)
        {
            var lineCount = rnd.Next(1, 6);
            var usedProducts = new HashSet<int>();
            for (int j = 0; j < lineCount; j++)
            {
                var product = products[rnd.Next(products.Count)];
                if (!usedProducts.Add(product.Id)) continue; // evita duplicar PK composta
                lines.Add(new OrderLine
                {
                    OrderId = order.Id,
                    ProductId = product.Id,
                    Quantity = rnd.Next(1, 8),
                    UnitPrice = product.Price
                });
            }
        }
        db.OrderLines.AddRange(lines);
        db.SaveChanges();
    }
}
