namespace Marketplace.Shared.Dtos;

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }

    public override string ToString() => Name;
}

public class CategorySaveRequest
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
}

public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public string? ImagePath { get; set; }
    public int StockQuantity { get; set; }
    public int? PackQuantity { get; set; }
    public bool IsAvailable { get; set; }
    public double AverageRating { get; set; }
    public int ReviewsCount { get; set; }

    /// <summary>Купить можно, только если товар доступен и есть на складе.</summary>
    public bool CanBuy => IsAvailable && StockQuantity > 0;

    public string AvailabilityText =>
        !IsAvailable ? "Недоступен для покупки" :
        StockQuantity <= 0 ? "Нет в наличии" :
        $"В наличии: {StockQuantity} шт.";

    public string? PackText => PackQuantity is > 0 ? $"В упаковке: {PackQuantity} шт." : null;
}

public class ProductSaveRequest
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int CategoryId { get; set; }
    public string? ImagePath { get; set; }
    public int StockQuantity { get; set; }
    public int? PackQuantity { get; set; }
    public bool IsAvailable { get; set; } = true;
}

public class StockUpdateRequest
{
    public int StockQuantity { get; set; }
}

public class AvailabilityUpdateRequest
{
    public bool IsAvailable { get; set; }
}

public class ReviewDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int UserId { get; set; }
    public string UserLogin { get; set; } = "";
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }

    public string Stars => new string('★', Rating) + new string('☆', 5 - Rating);
}

public class ReviewCreateRequest
{
    public int Rating { get; set; }
    public string? Comment { get; set; }
}

public class PickupPointDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string? WorkingHours { get; set; }
    public bool IsActive { get; set; }

    public string DisplayName => $"{Name} — {Address}";
}

public class PickupPointSaveRequest
{
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string? WorkingHours { get; set; }
    public bool IsActive { get; set; } = true;
}
