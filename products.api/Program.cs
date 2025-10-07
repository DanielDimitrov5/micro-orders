using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.EntityFrameworkCore;


using Products.Api.Data;
using Products.Api.Models;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string issuer = "micro.auth";
string audience = "micro.services";
string key = "ThisIsA_DEV_Only_Key_ChangeMe_Soon_1234567890";

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(10)
        };
        o.RequireHttpsMetadata = false;
    });

builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("internal", p => p.RequireClaim("svc"));
});


string connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? throw new InvalidOperationException("Missing connection string.");

builder.Services.AddDbContext<ProductsDbContext>(o => o.UseSqlServer(connectionString));

WebApplication app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

using (IServiceScope scope = app.Services.CreateScope())
{
    ProductsDbContext db = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
    db.Database.EnsureCreated();
}

var apis = app.MapGroup("/");
apis.RequireAuthorization("internal");

apis.MapGet("/products", async (ProductsDbContext db) =>
{
    List<Product> list = await db.Products.AsNoTracking().ToListAsync();
    return Results.Ok(list);
});

apis.MapGet("/products/{id:int}", async (int id, ProductsDbContext db) =>
{
    Product? entity = await db.Products.FindAsync(id);
    return entity is null ? Results.NotFound() : Results.Ok(entity);
});

apis.MapPost("/products", async (Product input, ProductsDbContext db) =>
{
    db.Products.Add(input);
    await db.SaveChangesAsync();
    return Results.Created($"/products/{input.Id}", input);
});

apis.MapPut("/products/{id:int}", async (int id, Product input, ProductsDbContext db) =>
{
    Product? entity = await db.Products.FindAsync(id);
    if (entity is null) return Results.NotFound();
    entity.Sku = input.Sku;
    entity.Name = input.Name;
    entity.Price = input.Price;
    await db.SaveChangesAsync();
    return Results.Ok(entity);
});

apis.MapDelete("/products/{id:int}", async (int id, ProductsDbContext db) =>
{
    Product? entity = await db.Products.FindAsync(id);
    if (entity is null) return Results.NotFound();
    db.Remove(entity);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();
