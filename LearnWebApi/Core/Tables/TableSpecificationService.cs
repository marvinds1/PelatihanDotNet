using Core.Caching;
using Persistence.Models;
using Persistence.Repositories;

namespace Core.Tables;

public record TableSpecificationResponse(Guid TableId, int TableNumber, int ChairNumber, string TablePic, string? TableType)
{
    public static TableSpecificationResponse From(TableSpecification t) =>
        new(t.TableId, t.TableNumber, t.ChairNumber, t.TablePic, t.TableType);
}

public record NewTableSpecification(int TableNumber, int ChairNumber, string TablePic, string? Type);

public record TableSpecificationPage(IReadOnlyList<TableSpecificationResponse> Items, int TotalItems);

public sealed class TableSpecificationService
{
    private readonly ITableSpecificationRepository _repository;
    private readonly VersionedCache _cache;

    public TableSpecificationService(ITableSpecificationRepository repository, VersionedCache cache)
    {
        _repository = repository;
        _cache = cache;
    }

    public async Task<IReadOnlyList<TableSpecificationResponse>> Create(IEnumerable<NewTableSpecification> items, CancellationToken ct)
    {
        var entities = items.Select(i => new TableSpecification
        {
            TableId = Guid.NewGuid(),
            TableNumber = i.TableNumber,
            ChairNumber = i.ChairNumber,
            TablePic = i.TablePic,
            TableType = i.Type
        }).ToList();

        await _repository.AddBatch(entities, ct);
        await _cache.Invalidate(ct);

        return entities.Select(TableSpecificationResponse.From).ToList();
    }

    public async Task<TableSpecificationPage> GetPage(int? page, int? pageSize, bool useCache, CancellationToken ct)
    {
        async Task<TableSpecificationPage?> Load()
        {
            if (page is null && pageSize is null)
            {
                var all = await _repository.GetAll(ct);
                return new TableSpecificationPage(all.Select(TableSpecificationResponse.From).ToList(), all.Count);
            }

            var (items, total) = await _repository.GetPage(page ?? 1, pageSize ?? 20, ct);
            return new TableSpecificationPage(items.Select(TableSpecificationResponse.From).ToList(), total);
        }

        var result = useCache
            ? await _cache.GetOrCreate($"list:{page}:{pageSize}", Load, ct)
            : await Load();
        return result!;
    }

    public async Task<TableSpecificationResponse?> GetById(Guid id, bool useCache, CancellationToken ct)
    {
        async Task<TableSpecificationResponse?> Load()
        {
            var entity = await _repository.GetById(id, ct);
            return entity is null ? null : TableSpecificationResponse.From(entity);
        }

        return useCache ? await _cache.GetOrCreate($"id:{id}", Load, ct) : await Load();
    }
}
