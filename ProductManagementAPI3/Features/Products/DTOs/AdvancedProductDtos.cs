
namespace Product_Management_API3.Features.Products.DTOs;

// This DTO will be returned to the client (e.g., on GET or as CREATE response)
public class ProductProfileDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;

    // --- Mapped/Calculated Fields ---
    public string CategoryDisplayName { get; set; } = string.Empty; // e.g., "Electronics & Technology"
    public decimal Price { get; set; }
    public string FormattedPrice { get; set; } = string.Empty; // e.g., "$1,299.99"

    public DateTime ReleaseDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? ImageUrl { get; set; } // Will be null for Home category

    public bool IsAvailable { get; set; }
    public int StockQuantity { get; set; }

    // --- More Calculated Fields ---
    public string ProductAge { get; set; } = string.Empty; // e.g., "New Release"
    public string BrandInitials { get; set; } = string.Empty; // e.g., "NB"
    public string AvailabilityStatus { get; set; } = string.Empty; // e.g., "Limited Stock"
}

// This DTO will be used as the input payload for creating a new product
public class CreateProductProfileRequest
{
    public string Name { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public ProductCategory Category { get; set; }
    public decimal Price { get; set; }
    public DateTime ReleaseDate { get; set; }
    public string? ImageUrl { get; set; } 
    public int StockQuantity { get; set; } = 1; 
}