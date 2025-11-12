using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Product_Management_API3;
using Product_Management_API3.Common.Mapping;
using Product_Management_API3.Common.Middleware;
using Product_Management_API3.Features.Products;
using Product_Management_API3.Features.Products.DTOs;
using Product_Management_API3.Validators;
using AutoMapper; 

var builder = WebApplication.CreateBuilder(args);

// --- 1. Register Services ---

// Add standard API services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

//
builder.Services.AddMemoryCache();

//
builder.Services.AddDbContext<ApplicationContext>(opt =>
    opt.UseInMemoryDatabase("ProductDb")); //

// --- ACEASTA ESTE LINIA MODIFICATĂ ---
// Sintaxa corectă pentru AutoMapper v15:
// Trecem o acțiune de configurare goală și assembly-ul de scanat.
builder.Services.AddAutoMapper(cfg => {}, typeof(AdvancedProductMappingProfile).Assembly);
// ------------------------------------

//
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(CreateProductHandler).Assembly));

//
builder.Services.AddValidatorsFromAssembly(typeof(CreateProductProfileValidator).Assembly); //

var app = builder.Build();

// --- 2. Configure HTTP Pipeline (Middleware) ---

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

//
app.UseCorrelationMiddleware(); //

app.UseAuthorization();

//
app.MapControllers();

// --- 3. Map Product Endpoint ---
app.MapPost("/products", async (
        CreateProductProfileRequest request,
        IMediator mediator,
        IValidator<CreateProductProfileRequest> validator) => //
    {
        // Manually trigger FluentValidation
        var validationResult = await validator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            // If validation fails, return a 400 Bad Request with the errors
            return Results.ValidationProblem(validationResult.ToDictionary());
        }

        // If validation succeeds, send the command to the CreateProductHandler
        var command = new CreateProductCommand(request);
        var productDto = await mediator.Send(command);

        // Return a 201 Created response
        return Results.Created($"/products/{productDto.Id}", productDto);
    })
    .WithName("CreateProduct")
    .WithTags("Products") //
    .WithSummary("Create a new product")
    .WithDescription("Creates a new product with advanced validation and mapping.")
    .Produces<ProductProfileDto>(StatusCodes.Status201Created)
    .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest);


// --- 4. Run the Application ---
app.Run();