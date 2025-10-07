using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using System.Text;

using Customers.Api.Data;
using Customers.Api.Models;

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

builder.Services.AddDbContext<CustomersDbContext>(o => o.UseSqlServer(connectionString));

WebApplication app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

using (IServiceScope scope = app.Services.CreateScope())
{
    CustomersDbContext db = scope.ServiceProvider.GetRequiredService<CustomersDbContext>();
    db.Database.EnsureCreated();
}

var apis = app.MapGroup("/");
apis.RequireAuthorization("internal");

apis.MapGet("/customers", async (CustomersDbContext db) =>
{
    List<Customer> list = await db.Customers.AsNoTracking().ToListAsync();
    return Results.Ok(list);
});

apis.MapGet("/customers/{id:int}", async (int id, CustomersDbContext db) =>
{
    Customer? entity = await db.Customers.FindAsync(id);
    return entity is null ? Results.NotFound() : Results.Ok(entity);
});

apis.MapPost("/customers", async (Customer input, CustomersDbContext db) =>
{
    db.Customers.Add(input);
    await db.SaveChangesAsync();
    return Results.Created($"/customers/{input.Id}", input);
});

apis.MapPut("/customers/{id:int}", async (int id, Customer input, CustomersDbContext db) =>
{
    Customer? entity = await db.Customers.FindAsync(id);
    if (entity is null) return Results.NotFound();
    entity.Email = input.Email;
    entity.Name = input.Name;
    await db.SaveChangesAsync();
    return Results.Ok(entity);
});

apis.MapDelete("/customers/{id:int}", async (int id, CustomersDbContext db) =>
{
    Customer? entity = await db.Customers.FindAsync(id);
    if (entity is null) return Results.NotFound();
    db.Remove(entity);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.Run();
