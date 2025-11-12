using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace Product_Management_API3.Features.Products; 

/// Represents a product entity in the system.
public class Product
{
    [Key]
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Brand { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)] 
    public string SKU { get; set; } = string.Empty; // Keep this as SKU

    public ProductCategory Category { get; set; } // This error should now disappear

    [Column(TypeName = "decimal(18,2)")] 
    public decimal Price { get; set; }

    public DateTime ReleaseDate { get; set; }

    [MaxLength(1024)] 
    public string? ImageUrl { get; set; }

    public bool IsAvailable { get; set; }

    public int StockQuantity { get; set; } = 0;
}