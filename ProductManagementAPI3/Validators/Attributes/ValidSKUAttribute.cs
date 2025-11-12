using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace Product_Management_API3.Validators.Attributes;

/// Custom validation attribute to check for a valid SKU format.
public class ValidSKUAttribute : ValidationAttribute
{
    // 5-20 characters, alphanumeric and hyphens
    private static readonly Regex SkuRegex = new(@"^[a-zA-Z0-9\-]{5,20}$", RegexOptions.Compiled);

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value == null || string.IsNullOrEmpty(value.ToString()))
        {
            // We allow empty if it's not a [Required] field.
            // FluentValidation handles the "NotEmpty" rule.
            return ValidationResult.Success;
        }

        string sku = value.ToString() ?? string.Empty;
        
        sku = sku.Replace(" ", ""); 

        if (SkuRegex.IsMatch(sku))
        {
            return ValidationResult.Success;
        }

        return new ValidationResult("SKU format is invalid. Must be 5-20 alphanumeric characters or hyphens.");
    }
}