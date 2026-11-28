using Microsoft.EntityFrameworkCore;
using Persistence.Models;

namespace Persistence.DatabaseContext;

public class TableContext : DbContext
{
    public DbSet<TableSpecification> TableSpecifications => Set<TableSpecification>();

    public TableContext(DbContextOptions<TableContext> options) : base(options)
    {
    }
}
