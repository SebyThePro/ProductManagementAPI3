using Product_Management_API3.Features.Products;
using System.ComponentModel.DataAnnotations;

namespace Product_Management_API3.Validators.Attributes;

/// Validates that a product category is within an allowed set.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
public class ProductCategoryAttribute : ValidationAttribute
{
    private readonly ProductCategory[] _allowedCategories;

    public ProductCategoryAttribute(params ProductCategory[] allowedCategories)
    {
        _allowedCategories = allowedCategories;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not ProductCategory category)
        {
            return new ValidationResult("Invalid product category value.");
        }

        if (_allowedCategories.Contains(category))
        {
            return ValidationResult.Success;
        }

        var allowedNames = string.Join(", ", _allowedCategories.Select(c => c.ToString()));
        ErrorMessage = $"The category '{category}' is not allowed. Allowed categories are: {allowedNames}.";
        
        return new ValidationResult(ErrorMessage);
    }
}