using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Product_Management_API3.Features.Products;
using Product_Management_API3.Features.Products.DTOs;
using System.Text.RegularExpressions;

namespace Product_Management_API3.Validators;

public class CreateProductProfileValidator : AbstractValidator<CreateProductProfileRequest>
{
    private readonly ApplicationContext _context;
    private readonly ILogger<CreateProductProfileValidator> _logger;

    // A simple hardcoded list for inappropriate content check
    private static readonly List<string> InappropriateWords = new() { "badword1", "spam", "prohibited" };
    
    // --- ADD THIS FOR TASK 3.3 ---
    private static readonly List<string> TechnologyKeywords = new() { "computer", "laptop", "phone", "smart", "tech", "audio", "video" };
    // ----------------------------
    
    // Regex for valid brand name characters
    private static readonly Regex BrandRegex = new(@"^[a-zA-Z0-9\s\-\.\']+$", RegexOptions.Compiled);
    
    // Regex for valid SKU format
    private static readonly Regex SkuRegex = new(@"^[a-zA-Z0-9\-]{5,20}$", RegexOptions.Compiled);

    public CreateProductProfileValidator(ApplicationContext context, ILogger<CreateProductProfileValidator> logger)
    {
        _context = context;
        _logger = logger;
        
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Product name cannot be empty.")
            .Length(1, 200).WithMessage("Product name must be between 1 and 200 characters.")
            .Must(BeValidName).WithMessage("Product name contains inappropriate content.")
            .MustAsync(BeUniqueName).WithMessage("This product name already exists for the specified brand."); 
        
        RuleFor(x => x.Brand)
            .NotEmpty().WithMessage("Brand name cannot be empty.")
            .Length(2, 100).WithMessage("Brand name must be between 2 and 100 characters.")
            .Must(BeValidBrandName).WithMessage("Brand name contains invalid characters."); 
        
        RuleFor(x => x.SKU)
            .NotEmpty().WithMessage("SKU cannot be empty.")
            .Must(BeValidSKU).WithMessage("SKU format is invalid. Must be 5-20 alphanumeric characters and hyphens.") 
            .MustAsync(BeUniqueSKU).WithMessage("This SKU already exists in the system."); 
        
        RuleFor(x => x.Category)
            .IsInEnum().WithMessage("A valid product category must be specified.");
        
        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Price must be greater than $0.")
            .LessThan(10000).WithMessage("Price must be less than $10,000.");
        
        RuleFor(x => x.ReleaseDate)
            .LessThanOrEqualTo(DateTime.UtcNow).WithMessage("Release date cannot be in the future.")
            .GreaterThan(new DateTime(1900, 1, 1)).WithMessage("Release date cannot be before the year 1900.");
        
        RuleFor(x => x.StockQuantity)
            .GreaterThanOrEqualTo(0).WithMessage("Stock quantity cannot be negative.")
            .LessThanOrEqualTo(100000).WithMessage("Stock quantity cannot exceed 100,000.");
        
        RuleFor(x => x.ImageUrl)
            .Must(BeValidImageUrl).When(x => !string.IsNullOrEmpty(x.ImageUrl)) 
            .WithMessage("The provided URL is not a valid image URL (must be http/https and end with .jpg, .png, .gif, .webp).");
        
        RuleFor(x => x)
            .MustAsync(PassBusinessRules).WithMessage("Product failed complex business rule validation."); 
        
        When(x => x.Category == ProductCategory.Electronics, () =>
        {
            RuleFor(x => x.Name)
                .Must(ContainTechnologyKeywords)
                .WithMessage("Electronics product name must contain a relevant technology keyword.");
            
            RuleFor(x => x.ReleaseDate)
                .Must(BeReleasedWithinLast5Years)
                .WithMessage("Electronics must be released within the last 5 years.");
        });
        
        When(x => x.Category == ProductCategory.Home, () =>
        {
            RuleFor(x => x.Price)
                .LessThanOrEqualTo(200)
                .WithMessage("Home products cannot exceed a price of $200.00.");
        });
        
        When(x => x.Category == ProductCategory.Clothing, () =>
        {
            RuleFor(x => x.Brand)
                .MinimumLength(3)
                .WithMessage("Clothing brand names must be at least 3 characters long.");
        });
        
        RuleFor(x => x.StockQuantity)
            .LessThanOrEqualTo(20)
            .When(x => x.Price > 100) //
            .WithMessage("Expensive products (>$100) must have limited stock (≤20 units).");
            
        // --- END: ADDED FOR TASK 3.3 ---
    }

    // --- Validation Methods (Existing) ---

    private bool BeValidName(string name)
    {
        return !InappropriateWords.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    private async Task<bool> BeUniqueName(CreateProductProfileRequest request, string name, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Validating unique name/brand for: {Name} / {Brand}", name, request.Brand);
        return !await _context.Products.AnyAsync(p => p.Name == name && p.Brand == request.Brand, cancellationToken);
    }

    private bool BeValidBrandName(string brand)
    {
        return BrandRegex.IsMatch(brand);
    }
    
    private bool BeValidSKU(string sku)
    {
        return SkuRegex.IsMatch(sku);
    }

    private async Task<bool> BeUniqueSKU(string sku, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Validating unique SKU: {SKU}", sku);
        return !await _context.Products.AnyAsync(p => p.SKU == sku, cancellationToken);
    }

    private bool BeValidImageUrl(string? imageUrl)
    {
        if (string.IsNullOrEmpty(imageUrl)) return true;

        if (!Uri.TryCreate(imageUrl, UriKind.Absolute, out var uri)) return false;

        var scheme = uri.Scheme.Equals("http", StringComparison.OrdinalIgnoreCase) ||
                       uri.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase); 

        var ext = Path.GetExtension(uri.AbsolutePath).ToLowerInvariant();
        var validExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" }; 
        
        return scheme && validExtensions.Contains(ext);
    }
    
    // --- Business Rules Methods (Existing) ---

    private async Task<bool> PassBusinessRules(CreateProductProfileRequest request, CancellationToken cancellationToken)
    {
        var today = DateTime.UtcNow.Date;
        var dailyCount = await _context.Products.CountAsync(p => p.CreatedAt >= today, cancellationToken);
        if (dailyCount >= 500)
        {
            _logger.LogWarning("Business Rule Failed: Daily product limit (500) reached.");
            return false;
        }
        
        if (request.Category == ProductCategory.Electronics && request.Price < 50.00m)
        {
            _logger.LogWarning("Business Rule Failed: Electronics price ({Price}) is below $50.", request.Price);
            return false;
        }
        
        if (request.Category == ProductCategory.Home && BeValidName(request.Name) == false)
        {
            _logger.LogWarning("Business Rule Failed: Home product name contains restricted words.");
            return false;
        }
        
        if (request.Price > 500 && request.StockQuantity > 10)
        {
            _logger.LogWarning("Business Rule Failed: High-value (>{Price}) product stock ({Stock}) exceeds limit (10).", request.Price, request.StockQuantity);
            return false;
        }

        return true;
    }
    
    private bool ContainTechnologyKeywords(string name)
    {
        return TechnologyKeywords.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    private bool BeReleasedWithinLast5Years(DateTime releaseDate)
    {
        return releaseDate > DateTime.UtcNow.AddYears(-5);
    }
    
}