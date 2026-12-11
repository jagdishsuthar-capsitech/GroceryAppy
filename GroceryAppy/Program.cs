
using System.Security.Claims;
using System.Text;
using GroceryAppy.Data;
using GroceryAppy.Models;
using GroceryAppy.Services;
using GroceryAppy.Services.Interfaces;
using GroceryAppy.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

// Register API controllers.
builder.Services.AddControllers();

// Read MongoDB configuration.
var mongoSettings = builder.Configuration
    .GetSection("MongoDB")
    .Get<MongoDbSettings>();

// Validate MongoDB configuration.
if (mongoSettings == null ||
    string.IsNullOrWhiteSpace(mongoSettings.ConnectionString) ||
    string.IsNullOrWhiteSpace(mongoSettings.DatabaseName))
{
    throw new InvalidOperationException(
        "MongoDB configuration is missing or invalid.");
}

builder.Services.Configure<MongoDbSettings>(
    builder.Configuration.GetSection("MongoDB"));

// Register MongoDB client.
builder.Services.AddSingleton<IMongoClient>(_ =>
    new MongoClient(mongoSettings.ConnectionString));

// Register MongoDB database.
builder.Services.AddSingleton<IMongoDatabase>(serviceProvider =>
{
    var client = serviceProvider.GetRequiredService<IMongoClient>();

    return client.GetDatabase(mongoSettings.DatabaseName);
});

// Register the four MongoDB collections.
builder.Services.AddSingleton(serviceProvider =>
    serviceProvider.GetRequiredService<IMongoDatabase>()
        .GetCollection<User>("Users"));

builder.Services.AddSingleton(serviceProvider =>
    serviceProvider.GetRequiredService<IMongoDatabase>()
        .GetCollection<Product>("Products"));

builder.Services.AddSingleton(serviceProvider =>
    serviceProvider.GetRequiredService<IMongoDatabase>()
        .GetCollection<Store>("Stores"));

builder.Services.AddSingleton(serviceProvider =>
    serviceProvider.GetRequiredService<IMongoDatabase>()
        .GetCollection<Inventory>("Inventory"));

// Read JWT configuration.
var jwtSettings = builder.Configuration
    .GetSection("JwtSettings")
    .Get<JwtSettings>();

// Validate JWT settings.
if (jwtSettings == null ||
    string.IsNullOrWhiteSpace(jwtSettings.SecretKey) ||
    Encoding.UTF8.GetByteCount(jwtSettings.SecretKey) < 32 ||
    string.IsNullOrWhiteSpace(jwtSettings.Issuer) ||
    string.IsNullOrWhiteSpace(jwtSettings.Audience) ||
    jwtSettings.ExpirationInMinutes <= 0)
{
    throw new InvalidOperationException(
        "JWT configuration is missing or invalid. " +
        "SecretKey must contain at least 32 UTF-8 bytes.");
}

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("JwtSettings"));

// Create JWT signing key.
var signingKey = new SymmetricSecurityKey(
    Encoding.UTF8.GetBytes(jwtSettings.SecretKey));

// Configure JWT authentication.
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,

                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,

                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = signingKey,

                ClockSkew = TimeSpan.FromMinutes(1),

                // Read the user's display name from the Name claim.
                NameClaimType = ClaimTypes.Name,

                // Read the user's role from the Role claim.
                RoleClaimType = ClaimTypes.Role
            };
    });

// Enable role-based authorization.
builder.Services.AddAuthorization();

// Register application services using interfaces.
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IStoreService, StoreService>();

// Configure React frontend CORS.
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Configure Swagger.
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "GroceryAppy API",
        Version = "v1",
        Description = "Grocery Management System API"
    });

    // Configure JWT Bearer authentication in Swagger.
    options.AddSecurityDefinition("Bearer",
        new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Enter your JWT token."
        });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] =
                new List<string>()
        });
});

// Build the application.
var app = builder.Build();

// Create MongoDB indexes and seed the first Admin.
using (var scope = app.Services.CreateScope())
{
    var database = scope.ServiceProvider
        .GetRequiredService<IMongoDatabase>();

    // Create indexes before inserting the initial Admin.
    await MongoDbIndexes.CreateIndexesAsync(database);

    // Get the existing Users collection.
    var users = scope.ServiceProvider
        .GetRequiredService<IMongoCollection<User>>();

    // Create a logger for the Admin seeder.
    var loggerFactory = scope.ServiceProvider
        .GetRequiredService<ILoggerFactory>();

    var logger = loggerFactory.CreateLogger(
        "GroceryAppy.AdminSeeder");

    // Create the first Admin if one does not already exist.
    await AdminSeeder.SeedAsync(
        users,
        app.Configuration,
        logger);
}

// Enable Swagger only in development.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Configure application middleware.
app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

// Map controller endpoints.
app.MapControllers();

// API health message.
app.MapGet("/", () => Results.Ok(new
{
    status = true,
    message = "GroceryAppy API Server is Running!"
}));

app.Run();