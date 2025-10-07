using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using System.Text;

using Orders.Api.Data;
using Orders.Api.Models;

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

builder.Services.AddDbContext<OrdersDbContext>(o => o.UseSqlServer(connectionString));

// builder.Services.AddHttpClient("products", c =>
// {
//     c.BaseAddress = new Uri("http://products.api:8080/");
// }).AddHttpMessageHandler(() => new InternalTokenHandler("products"));


WebApplication app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

using (IServiceScope scope = app.Services.CreateScope())
{
    OrdersDbContext db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
    db.Database.EnsureCreated();
}

var apis = app.MapGroup("/");
apis.RequireAuthorization("internal");

apis.MapGet("/orders", async (OrdersDbContext db) =>
{
    List<Order> list = await db.Orders.AsNoTracking().ToListAsync();
    return Results.Ok(list);
});

apis.MapGet("/orders/{id:int}", async (int id, OrdersDbContext db) =>
{
    Order? entity = await db.Orders.FindAsync(id);
    return entity is null ? Results.NotFound() : Results.Ok(entity);
});

apis.MapPost("/orders", async (Order input, OrdersDbContext db) =>
{
    db.Orders.Add(input);
    await db.SaveChangesAsync();
    return Results.Created($"/orders/{input.Id}", input);
});

apis.MapPut("/orders/{id:int}", async (int id, Order input, OrdersDbContext db) =>
{
    Order? entity = await db.Orders.FindAsync(id);
    if (entity is null) return Results.NotFound();
    entity.CustomerId = input.CustomerId;
    entity.ProductId = input.ProductId;
    entity.Quantity = input.Quantity;
    await db.SaveChangesAsync();
    return Results.Ok(entity);
});

apis.MapDelete("/orders/{id:int}", async (int id, OrdersDbContext db) =>
{
    Order? entity = await db.Orders.FindAsync(id);
    if (entity is null) return Results.NotFound();
    db.Remove(entity);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();
