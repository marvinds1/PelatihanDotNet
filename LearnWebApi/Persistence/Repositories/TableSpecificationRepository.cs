using Microsoft.EntityFrameworkCore;
using Persistence.DatabaseContext;
using Persistence.Models;

namespace Persistence.Repositories;

public class TableSpecificationRepository : ITableSpecificationRepository
{
    private readonly TableContext _context;

    public TableSpecificationRepository(TableContext context)
    {
        _context = context;
    }

    private IQueryable<TableSpecification> Ordered() =>
        _context.TableSpecifications.AsNoTracking().OrderBy(t => t.TableNumber).ThenBy(t => t.TableId);

    public Task<List<TableSpecification>> GetAll(CancellationToken ct = default) =>
        Ordered().ToListAsync(ct);

    public async Task<(List<TableSpecification> Items, int Total)> GetPage(int page, int pageSize, CancellationToken ct = default)
    {
        var total = await _context.TableSpecifications.CountAsync(ct);
        var items = await Ordered().Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public Task<TableSpecification?> GetById(Guid id, CancellationToken ct = default) =>
        _context.TableSpecifications.AsNoTracking().FirstOrDefaultAsync(t => t.TableId == id, ct);

    public async Task AddBatch(IReadOnlyCollection<TableSpecification> entities, CancellationToken ct = default)
    {
        _context.TableSpecifications.AddRange(entities);
        await _context.SaveChangesAsync(ct);
    }
}
