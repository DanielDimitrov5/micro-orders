using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.OutputCaching;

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

builder.Services.AddOutputCache(o =>
{
    o.AddPolicy("products-list", b => b
        .Expire(TimeSpan.FromSeconds(60))
        .Tag("products")
        .SetVaryByHeader("Authorization")
        .SetVaryByQuery("*"));

    o.AddPolicy("product-by-id", b => b
        .Expire(TimeSpan.FromSeconds(120))
        .Tag("products")
        .Tag("product")
        .SetVaryByHeader("Authorization"));
});

WebApplication app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.UseOutputCache();

using (IServiceScope scope = app.Services.CreateScope())
{
    ProductsDbContext db = scope.ServiceProvider.GetRequiredService<ProductsDbContext>();
    db.Database.EnsureCreated();
}

RouteGroupBuilder apis = app.MapGroup("/");
apis.RequireAuthorization("internal");

apis.MapGet("/products", async (ProductsDbContext db, HttpContext ctx) =>
{
    List<Product> list = await db.Products.AsNoTracking().ToListAsync();
    ctx.Response.Headers["Cache-Control"] = "public, max-age=60, stale-while-revalidate=30";
    ctx.Response.Headers["Vary"] = "Authorization, Accept-Encoding";
    ctx.Response.Headers["X-Gen"] = DateTime.UtcNow.ToString("O");
    return Results.Ok(list);
}).CacheOutput("products-list");

apis.MapGet("/products/{id:int}", async (int id, ProductsDbContext db, HttpContext ctx) =>
{
    Product? entity = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
    if (entity is null) return Results.NotFound();
    ctx.Response.Headers["Cache-Control"] = "public, max-age=120, stale-while-revalidate=30";
    ctx.Response.Headers["Vary"] = "Authorization, Accept-Encoding";
    ctx.Response.Headers["X-Gen"] = DateTime.UtcNow.ToString("O");
    return Results.Ok(entity);
}).CacheOutput("product-by-id");

apis.MapPost("/products", async (Product input, ProductsDbContext db, IOutputCacheStore cache, CancellationToken ct) =>
{
    db.Products.Add(input);
    await db.SaveChangesAsync(ct);
    await cache.EvictByTagAsync("products", ct);
    await cache.EvictByTagAsync("product", ct);
    return Results.Created($"/products/{input.Id}", input);
});

apis.MapPut("/products/{id:int}", async (int id, Product input, ProductsDbContext db, IOutputCacheStore cache, CancellationToken ct) =>
{
    Product? entity = await db.Products.FindAsync(new object[] { id }, ct);
    if (entity is null) return Results.NotFound();
    entity.Sku = input.Sku;
    entity.Name = input.Name;
    entity.Price = input.Price;
    await db.SaveChangesAsync(ct);
    await cache.EvictByTagAsync("products", ct);
    await cache.EvictByTagAsync("product", ct);
    return Results.Ok(entity);
});

apis.MapDelete("/products/{id:int}", async (int id, ProductsDbContext db, IOutputCacheStore cache, CancellationToken ct) =>
{
    Product? entity = await db.Products.FindAsync(new object[] { id }, ct);
    if (entity is null) return Results.NotFound();
    db.Remove(entity);
    await db.SaveChangesAsync(ct);
    await cache.EvictByTagAsync("products", ct);
    await cache.EvictByTagAsync("product", ct);
    return Results.NoContent();
});

app.Run();
