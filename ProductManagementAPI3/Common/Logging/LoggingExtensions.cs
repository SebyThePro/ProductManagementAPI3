namespace Product_Management_API3.Common.Logging;

/// Provides extension methods for logging product-specific operations.
public static class LoggingExtensions
{
    /// Logs the final metrics for a product creation operation.
    public static void LogProductCreationMetrics(
        this ILogger logger,
        ProductCreationMetrics metrics)
    {
        // Define the log message template with structured, named parameters
        const string messageTemplate =
            "Product Operation Metrics: {OperationStatus}." +
            " OperationId: {OperationId}," +
            " ProductName: {ProductName}," +
            " SKU: {SKU}," +
            " Category: {Category}," +
            " ValidationDurationMs: {ValidationDurationMs}," +
            " DatabaseSaveDurationMs: {DatabaseSaveDurationMs}," +
            " TotalDurationMs: {TotalDurationMs}," +
            " ErrorReason: {ErrorReason}";
        
        
        var operationStatus = metrics.Success ? "SUCCESS" : "FAILURE";
        
        
        var validationMs = metrics.ValidationDuration.TotalMilliseconds;
        var dbMs = metrics.DatabaseSaveDuration.TotalMilliseconds;
        var totalMs = metrics.TotalDuration.TotalMilliseconds;
        
        if (metrics.Success)
        {
            logger.LogInformation(
                ProductLogEvents.ProductCreationCompleted, 
                messageTemplate,
                operationStatus,
                metrics.OperationId,
                metrics.ProductName,
                metrics.SKU,
                metrics.Category,
                validationMs,
                dbMs,
                totalMs,
                metrics.ErrorReason ?? string.Empty);
        }
        else
        {
            logger.LogError(
                ProductLogEvents.ProductValidationFailed,
                messageTemplate,
                operationStatus,
                metrics.OperationId,
                metrics.ProductName,
                metrics.SKU,
                metrics.Category,
                validationMs,
                dbMs,
                totalMs,
                metrics.ErrorReason ?? "Unknown failure");
        }
    }
}