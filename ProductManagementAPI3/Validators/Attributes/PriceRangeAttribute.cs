using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace Product_Management_API3.Validators.Attributes;

/// Validates that a price (decimal) falls within a specified min/max range.
public class PriceRangeAttribute : ValidationAttribute
{
    private readonly decimal _minPrice;
    private readonly decimal _maxPrice;

    public PriceRangeAttribute(double minPrice, double maxPrice)
    {
        _minPrice = (decimal)minPrice;
        _maxPrice = (decimal)maxPrice;
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not decimal price)
        {
            // This also handles null values
            return new ValidationResult("Price must be a valid decimal number.");
        }

        if (price >= _minPrice && price <= _maxPrice)
        {
            return ValidationResult.Success;
        }
        
        var minPriceStr = _minPrice.ToString("C", CultureInfo.CurrentCulture);
        var maxPriceStr = _maxPrice.ToString("C", CultureInfo.CurrentCulture);
        ErrorMessage = $"Price must be between {minPriceStr} and {maxPriceStr}.";
        
        return new ValidationResult(ErrorMessage);
    }
}