using Microsoft.EntityFrameworkCore;
using Customers.Api.Models;

namespace Customers.Api.Data;

public class CustomersDbContext : DbContext
{
    public CustomersDbContext(DbContextOptions<CustomersDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
}
