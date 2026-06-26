using System.ComponentModel.DataAnnotations;

namespace OData.Demo.Api.Domain;

public enum CustomerTier
{
    Bronze = 0,
    Silver = 1,
    Gold = 2,
    Platinum = 3
}

public enum OrderStatus
{
    Pending = 0,
    Paid = 1,
    Shipped = 2,
    Delivered = 3,
    Cancelled = 4
}

public class Category
{
    public int Id { get; set; }
    [MaxLength(100)] public string Name { get; set; } = string.Empty;
    [MaxLength(120)] public string Slug { get; set; } = string.Empty;

    public List<Product> Products { get; set; } = new();
}

public class Product
{
    public int Id { get; set; }
    [MaxLength(150)] public string Name { get; set; } = string.Empty;
    [MaxLength(40)] public string Sku { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public double Rating { get; set; }
    public bool IsDiscontinued { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public List<OrderLine> OrderLines { get; set; } = new();
}

public class Customer
{
    public int Id { get; set; }
    [MaxLength(120)] public string Name { get; set; } = string.Empty;
    [MaxLength(160)] public string Email { get; set; } = string.Empty;
    public CustomerTier Tier { get; set; }
    [MaxLength(2)] public string Country { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }

    public List<Order> Orders { get; set; } = new();
}

public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public OrderStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ShippedAt { get; set; }

    public List<OrderLine> Lines { get; set; } = new();
}

// Chave composta (OrderId, ProductId) -> demonstra HasKey composto no EDM e N-N efetivo Order<->Product
public class OrderLine
{
    public int OrderId { get; set; }
    public Order? Order { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
