using Persistence.Models;

namespace Persistence.Repositories;

public interface ITableSpecificationRepository
{
    Task<List<TableSpecification>> GetAll(CancellationToken ct = default);
    Task<(List<TableSpecification> Items, int Total)> GetPage(int page, int pageSize, CancellationToken ct = default);
    Task<TableSpecification?> GetById(Guid id, CancellationToken ct = default);
    Task AddBatch(IReadOnlyCollection<TableSpecification> entities, CancellationToken ct = default);
}
