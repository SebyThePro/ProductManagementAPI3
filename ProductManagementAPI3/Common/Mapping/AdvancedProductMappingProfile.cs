using AutoMapper;
using Product_Management_API3.Features.Products;
using Product_Management_API3.Features.Products.DTOs;
using System.Text.RegularExpressions;

namespace Product_Management_API3.Common.Mapping;

/// Configures advanced AutoMapper mappings for Product entities.
public class AdvancedProductMappingProfile : Profile
{
    public AdvancedProductMappingProfile()
    {
        // --- Task 1.1: Map Create Request to Product Entity ---
        CreateMap<CreateProductProfileRequest, Product>()
            .ForMember(dest => dest.Id, opt => opt.MapFrom(src => Guid.NewGuid()))
            .ForMember(dest => dest.CreatedAt, opt => opt.MapFrom(src => DateTime.UtcNow))
            .ForMember(dest => dest.IsAvailable, opt => opt.MapFrom(src => src.StockQuantity > 0))
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore()); // Ensure UpdatedAt is not set on create

        // --- Task 1.1 & 1.2: Map Product Entity to Product DTO ---
        CreateMap<Product, ProductProfileDto>()
            .ForMember(dest => dest.FormattedPrice, opt => opt.MapFrom<PriceFormatterResolver>())
            .ForMember(dest => dest.CategoryDisplayName, opt => opt.MapFrom<CategoryDisplayResolver>())
            .ForMember(dest => dest.ProductAge, opt => opt.MapFrom<ProductAgeResolver>())
            .ForMember(dest => dest.BrandInitials, opt => opt.MapFrom<BrandInitialsResolver>())
            .ForMember(dest => dest.AvailabilityStatus, opt => opt.MapFrom<AvailabilityStatusResolver>())

            // --- Task 1.2: Conditional Mappings ---
            
            .ForMember(dest => dest.ImageUrl, opt => opt.MapFrom(
                (src, dest) => (src.Category == ProductCategory.Home) ? null : src.ImageUrl
            ))
            
            .ForMember(dest => dest.Price, opt => opt.MapFrom(
                (src, dest) => (src.Category == ProductCategory.Home) ? src.Price * 0.9m : src.Price
            ));
    }
}

// --- Custom Value Resolvers ---
// We define them in the same file for simplicity.

public class CategoryDisplayResolver : IValueResolver<Product, ProductProfileDto, string>
{
    public string Resolve(Product source, ProductProfileDto destination, string destMember, ResolutionContext context)
    {
        return source.Category switch
        {
            ProductCategory.Electronics => "Electronics & Technology",
            ProductCategory.Clothing => "Clothing & Fashion",
            ProductCategory.Books => "Books & Media",
            ProductCategory.Home => "Home & Garden",
            _ => "Uncategorized"
        };
    }
}

public class PriceFormatterResolver : IValueResolver<Product, ProductProfileDto, string>
{
    public string Resolve(Product source, ProductProfileDto destination, string destMember, ResolutionContext context)
    {
        // "C2" formats as currency (e.g., $, £, € based on culture) with 2 decimal places.
        // We use the destination Price, which may have the 10% discount applied.
        var priceToFormat = (source.Category == ProductCategory.Home) ? source.Price * 0.9m : source.Price;
        return priceToFormat.ToString("C2");
    }
}
public class ProductAgeResolver : IValueResolver<Product, ProductProfileDto, string>
{
    public string Resolve(Product source, ProductProfileDto destination, string destMember, ResolutionContext context)
    {
        var age = DateTime.UtcNow - source.ReleaseDate;

        if (age.TotalDays < 30) return "New Release";

        if (age.TotalDays < 365)
        {
            int months = (int)(age.TotalDays / 30);
            return $"{months} {(months == 1 ? "month" : "months")} old";
        }

        if (age.TotalDays < 1825) // 5 years
        {
            int years = (int)(age.TotalDays / 365);
            return $"{years} {(years == 1 ? "year" : "years")} old";
        }
        
        return "Classic";
    }
}

public class BrandInitialsResolver : IValueResolver<Product, ProductProfileDto, string>
{
    public string Resolve(Product source, ProductProfileDto destination, string destMember, ResolutionContext context)
    {
        if (string.IsNullOrWhiteSpace(source.Brand)) return "?";

        // Remove extra spaces and split
        var words = source.Brand.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        if (words.Length > 1)
        {
            return $"{words[0][0]}{words[^1][0]}".ToUpper();
        }
        
        return $"{words[0][0]}".ToUpper();
    }
}

public class AvailabilityStatusResolver : IValueResolver<Product, ProductProfileDto, string>
{
    public string Resolve(Product source, ProductProfileDto destination, string destMember, ResolutionContext context)
    {
        if (!source.IsAvailable) return "Out of Stock"; 
        if (source.StockQuantity == 0) return "Unavailable"; 
        if (source.StockQuantity == 1) return "Last Item"; 
        if (source.StockQuantity <= 5) return "Limited Stock"; 
        
        return "In Stock";
    }
}