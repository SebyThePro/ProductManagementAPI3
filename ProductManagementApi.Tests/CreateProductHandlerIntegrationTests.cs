using AutoMapper;
using AutoMapper.Internal;
using FluentAssertions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using Product_Management_API3; 
using Product_Management_API3.Common.Logging;
using Product_Management_API3.Common.Mapping;
using Product_Management_API3.Features.Products;
using Product_Management_API3.Features.Products.DTOs;
using Product_Management_API3.Validators;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Microsoft.Extensions.DependencyInjection;


namespace ProductManagementApi.Tests;

public class CreateProductHandlerIntegrationTests : IDisposable
{
    private readonly ApplicationContext _context;
    private readonly IMapper _mapper;
    private readonly IMemoryCache _cache;
    private readonly Mock<ILogger<CreateProductHandler>> _mockLogger;
    private readonly CreateProductHandler _handler;
    private readonly CreateProductProfileValidator _validator; 

    public CreateProductHandlerIntegrationTests()
    {
        var serviceProvider = new ServiceCollection()
            .AddEntityFrameworkInMemoryDatabase()
            .BuildServiceProvider();
        
        var dbOptions = new DbContextOptionsBuilder<ApplicationContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .UseInternalServiceProvider(serviceProvider) 
            .Options;

        _context = new ApplicationContext(dbOptions);
        _context.Database.EnsureCreated(); 
        var configExpression = new MapperConfigurationExpression();
        configExpression.AddProfile<AdvancedProductMappingProfile>();
        
        var mapperConfig = new MapperConfiguration(configExpression, null); 
        _mapper = mapperConfig.CreateMapper();
        
        _cache = new MemoryCache(new MemoryCacheOptions());
        _mockLogger = new Mock<ILogger<CreateProductHandler>>();
        var mockValidatorLogger = new Mock<ILogger<CreateProductProfileValidator>>();
        
        _handler = new CreateProductHandler(_context, _mapper, _cache, _mockLogger.Object);
        
        _validator = new CreateProductProfileValidator(_context, mockValidatorLogger.Object);
    }

    public void Dispose()
    {
        _context.Dispose();
        _cache.Dispose();
        GC.SuppressFinalize(this);
    }
    
    [Fact]
    public async Task Handle_ValidElectronicsProductRequest_CreatesProductWithCorrectMappings()
    {
        // Arrange
        var releaseDate = DateTime.UtcNow.AddDays(-15); // "New Release"
        var request = new CreateProductProfileRequest
        {
            Name = "Smart Laptop Pro",
            Brand = "Tech Corp", 
            SKU = "TL-SLP-001",
            Category = ProductCategory.Electronics,
            Price = 1299.99m,
            ReleaseDate = releaseDate,
            StockQuantity = 10 // "In Stock"
        };
        var command = new CreateProductCommand(request);

        // Act
        var resultDto = await _handler.Handle(command, CancellationToken.None);

        // Assert
        resultDto.Should().NotBeNull();
        resultDto.Name.Should().Be("Smart Laptop Pro");
        
        resultDto.CategoryDisplayName.Should().Be("Electronics & Technology"); 
        resultDto.BrandInitials.Should().Be("TC"); 
        resultDto.ProductAge.Should().Be("New Release"); 
        resultDto.FormattedPrice.Should().StartWith("$"); 
        resultDto.FormattedPrice.Should().EndWith(".99");
        resultDto.AvailabilityStatus.Should().Be("In Stock"); 
        
        // Assert: logging
        _mockLogger.Verify(
            log => log.Log(
                It.Is<LogLevel>(l => l == LogLevel.Information),
                It.Is<EventId>(id => id.Id == ProductLogEvents.ProductCreationStarted), 
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once); 
    }

    // --- Test 2 ---
    [Fact]
    public async Task Handle_DuplicateSKU_ThrowsValidationExceptionWithLogging()
    {
        // Arrange
        var existingSku = "DUP-SKU-123";
        var existingProduct = new Product
        {
            Id = Guid.NewGuid(),
            Name = "Existing Phone",
            Brand = "OldBrand",
            SKU = existingSku, 
            Category = ProductCategory.Electronics,
            Price = 100m,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            ReleaseDate = DateTime.UtcNow.AddDays(-10)
        };
        _context.Products.Add(existingProduct);
        await _context.SaveChangesAsync();
        
        var request = new CreateProductProfileRequest
        {
            Name = "New Phone",
            Brand = "NewBrand",
            SKU = existingSku 
        };

        // Act & Assert
        var validationResult = await _validator.ValidateAsync(request);
        
        // Assert: Verify ValidationException
        validationResult.IsValid.Should().BeFalse();
        validationResult.Errors.Should().Contain(e => 
            e.ErrorMessage.Contains("This SKU already exists") //
        );
        
        // Assert:log ProductValidationFailed
        _mockLogger.Verify(
            log => log.Log(
                It.Is<LogLevel>(l => l == LogLevel.Information),
                It.Is<EventId>(id => id.Id == ProductLogEvents.ProductCreationStarted),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Never); 
    }

    // --- Test 3 ---
    [Fact]
    public async Task Handle_HomeProductRequest_AppliesDiscountAndConditionalMapping()
    {
        // Arrange
        var request = new CreateProductProfileRequest
        {
            Name = "Comfy Sofa",
            Brand = "Furniture Co",
            SKU = "F-SOFA-01",
            Category = ProductCategory.Home, 
            Price = 500.00m, 
            ReleaseDate = DateTime.UtcNow.AddDays(-40),
            StockQuantity = 5,
            ImageUrl = "http://example.com/image.png"
        };
        var command = new CreateProductCommand(request);

        // Act
        var resultDto = await _handler.Handle(command, CancellationToken.None);

        // Assert
        resultDto.Should().NotBeNull();
        resultDto.CategoryDisplayName.Should().Be("Home & Garden"); 
        
        // Assert: conditional mapping
        resultDto.ImageUrl.Should().BeNull(); 
        resultDto.Price.Should().Be(450.00m); 
        resultDto.FormattedPrice.Should().Be(450.00m.ToString("C2"));
    }
}