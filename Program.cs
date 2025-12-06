using EclQrCodeManagerAPI.Data;
using EclQrCodeManagerAPI.Interfaces;
using EclQrCodeManagerAPI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.OpenApi.Models;
using Microsoft.Azure.Cosmos;
using System;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Load Cosmos DB config
var cosmosSection = builder.Configuration.GetSection("CosmosDb");
string account = cosmosSection["Account"] ?? throw new InvalidOperationException("CosmosDb:Account is not configured.");
string key = cosmosSection["Key"] ?? throw new InvalidOperationException("CosmosDb:Key is not configured.");
string dbName = cosmosSection["DatabaseName"] ?? throw new InvalidOperationException("CosmosDb:DatabaseName is not configured.");
string usersContainerName = cosmosSection["UsersContainer"] ?? "Users";
string shortUrlsContainerName = cosmosSection["ShortUrlsContainer"] ?? "Short_urls";

// DbContext (EF Core Cosmos provider)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseCosmos(account, key, dbName));

// Register CosmosClient and Users Container for direct SDK usage
var cosmosClient = new CosmosClient(account, key);
builder.Services.AddSingleton<CosmosClient>(cosmosClient);
builder.Services.AddSingleton(s => cosmosClient.GetDatabase(dbName).GetContainer(usersContainerName));

// Register ShortUrls repository and short code generator for DI
//builder.Services.AddSingleton<ShortUrlRepository>(sp => new ShortUrlRepository(cosmosClient, dbName, shortUrlsContainerName));
builder.Services.AddScoped<IShortCodeGenerator, ShortCodeGenerator>();

// JWT Configuration
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtSecret = jwtSection["Secret"] ?? throw new InvalidOperationException("Jwt:Secret is not configured.");
var jwtIssuer = jwtSection["Issuer"];
var jwtAudience = jwtSection["Audience"];

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var token = context.Request.Cookies["authToken"];
            if (!string.IsNullOrEmpty(token))
            {
                context.Token = token;
            }
            return System.Threading.Tasks.Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

// Dependency Injection registrations
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IBatchService, BatchService>();

// Configure controllers and JSON serializer options to avoid reference loop issues
builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        opts.JsonSerializerOptions.PropertyNamingPolicy = null;
    });

// Register the CosmosUserRepository which takes a Container in constructor
builder.Services.AddScoped<IComosRepository, CosmosUserRepository>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "EclQrCodeManagerAPI", Version = "v1" });
    c.CustomSchemaIds(type => type.Name);

    c.AddServer(new OpenApiServer
    {
        Url = "https://localhost:7106",
        Description = "Local HTTPS server"
    });
});

// CORS policy
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

var app = builder.Build();

// Global error logging middleware to capture exceptions (including Swagger generation)
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        var logger = context.RequestServices.GetService<ILoggerFactory>()?.CreateLogger("GlobalException");
        logger?.LogError(ex, "Unhandled exception");
        throw;
    }
});

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/error");
}

// Ensure Cosmos database and containers are created to avoid NotFound errors
using (var scope = app.Services.CreateScope())
{
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetService<ILoggerFactory>()?.CreateLogger("Program");
        logger?.LogError(ex, "Error ensuring database is created");
    }
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "EclQrCodeManagerAPI v1");
    c.RoutePrefix = string.Empty;
});
app.MapControllers();

app.Run();
