
namespace Product_Management_API3.Common.Logging;

/// Defines structured logging EventIds for product-related operations.
public static class ProductLogEvents
{
    public const int ProductCreationStarted = 2001;
    public const int ProductValidationFailed = 2002;
    public const int ProductCreationCompleted = 2003;
    public const int DatabaseOperationStarted = 2004;
    public const int DatabaseOperationCompleted = 2005;
    public const int CacheOperationPerformed = 2006;
    public const int SKUValidationPerformed = 2007;
    public const int StockValidationPerformed = 2008; 
}

/// Captures performance metrics for the product creation operation.
public record ProductCreationMetrics
{
    public string OperationId { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public string SKU { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public TimeSpan ValidationDuration { get; init; }
    public TimeSpan DatabaseSaveDuration { get; init; }
    public TimeSpan TotalDuration { get; init; }
    public bool Success { get; init; }
    public string? ErrorReason { get; init; }
}