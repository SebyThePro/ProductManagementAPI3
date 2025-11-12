using AutoMapper;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Product_Management_API3.Features.Products.DTOs;
using System.Diagnostics; // Required for Stopwatch
using Product_Management_API3.Common.Logging; // Required for Logging extensions

// Use your project's namespace
namespace Product_Management_API3.Features.Products;

// 1. Define the "Command" (no change)
public record CreateProductCommand(CreateProductProfileRequest Request) : IRequest<ProductProfileDto>;

// 2. Define the "Handler" (updated)
public class CreateProductHandler : IRequestHandler<CreateProductCommand, ProductProfileDto>
{
    private readonly ApplicationContext _context;
    private readonly IMapper _mapper;
    private readonly IMemoryCache _cache;
    private readonly ILogger<CreateProductHandler> _logger;
    private const string CacheKey = "all_products"; //

    public CreateProductHandler(
        ApplicationContext context,
        IMapper mapper,
        IMemoryCache cache,
        ILogger<CreateProductHandler> logger)
    {
        _context = context;
        _mapper = mapper;
        _cache = cache;
        _logger = logger;
    }

    public async Task<ProductProfileDto> Handle(CreateProductCommand command, CancellationToken cancellationToken)
    {
        // --- Task 2.2: Performance Tracking & Logging ---
        var operationId = Guid.NewGuid().ToString("N")[..8]; // [cite: 147]
        var request = command.Request;
        var operationStopwatch = Stopwatch.StartNew();
        var validationStopwatch = new Stopwatch();
        var dbStopwatch = new Stopwatch();

        // Use logging scope for the entire operation
        using var scope = _logger.BeginScope("OperationId: {OperationId}", operationId);

        try
        {
            // Log operation start with details
            _logger.LogInformation(
                ProductLogEvents.ProductCreationStarted,
                "Product creation started. Name: {Name}, Brand: {Brand}, SKU: {SKU}, Category: {Category}",
                request.Name, request.Brand, request.SKU, request.Category);

            // --- Validation Phase (Simulated for now) ---
            // In Module 3, this logic will be in a separate Validator class.
            validationStopwatch.Start();
            
            _logger.LogInformation(ProductLogEvents.SKUValidationPerformed, "SKU validation performed."); // [cite: 150]
            _logger.LogInformation(ProductLogEvents.StockValidationPerformed, "Stock validation performed."); // [cite: 151]
            
            // Simulating a small delay for validation
            await Task.Delay(10, cancellationToken); // Placeholder
            validationStopwatch.Stop();
            // --- End Validation Phase ---


            // Use advanced mapping for Product creation
            var product = _mapper.Map<Product>(request);

            // --- Database Operation ---
            _logger.LogInformation(ProductLogEvents.DatabaseOperationStarted, "Database operation started.");
            dbStopwatch.Start();
            
            _context.Products.Add(product);
            await _context.SaveChangesAsync(cancellationToken);
            
            dbStopwatch.Stop();
            _logger.LogInformation(ProductLogEvents.DatabaseOperationCompleted, "Database operation completed. ProductId: {ProductId}", product.Id);
            // --- End Database Operation ---

            // --- Cache Operation ---
            _cache.Remove(CacheKey);
            _logger.LogInformation(ProductLogEvents.CacheOperationPerformed, "Cache invalidated for key: {CacheKey}", CacheKey); // [cite: 156]
            
            operationStopwatch.Stop();
            
            // Log comprehensive metrics for success
            _logger.LogProductCreationMetrics(new ProductCreationMetrics
            {
                OperationId = operationId,
                ProductName = request.Name,
                SKU = request.SKU,
                Category = request.Category.ToString(),
                ValidationDuration = validationStopwatch.Elapsed,
                DatabaseSaveDuration = dbStopwatch.Elapsed,
                TotalDuration = operationStopwatch.Elapsed,
                Success = true
            });

            // Return ProductProfileDto
            var productDto = _mapper.Map<ProductProfileDto>(product);
            return productDto;
        }
        catch (Exception ex)
        {
            operationStopwatch.Stop();
            
            // Log error metrics in catch block
            _logger.LogProductCreationMetrics(new ProductCreationMetrics
            {
                OperationId = operationId,
                ProductName = request.Name,
                SKU = request.SKU,
                Category = request.Category.ToString(),
                ValidationDuration = validationStopwatch.Elapsed,
                DatabaseSaveDuration = dbStopwatch.Elapsed,
                TotalDuration = operationStopwatch.Elapsed,
                Success = false,
                ErrorReason = ex.Message
            });
            
            _logger.LogError(ex, "An unhandled exception occurred during product creation.");
            throw; // Re-throw exceptions for global handler
        }
    }
}