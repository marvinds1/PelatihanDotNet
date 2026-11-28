using System.ComponentModel.DataAnnotations;
using Core.Tables;
using MediatR;

namespace Core.Features.Tables;

public class DetailTable
{
    [Range(0, int.MaxValue)]
    public int TableNumber { get; set; }

    [Range(0, int.MaxValue)]
    public int ChairNumber { get; set; }

    [Required, StringLength(75)]
    public string TablePic { get; set; } = string.Empty;

    [StringLength(50)]
    public string? Type { get; set; }
}

public class CreateTableSpecificationQuery : IRequest<IReadOnlyList<TableSpecificationResponse>>
{
    [Required, MinLength(1), MaxLength(500)]
    public List<DetailTable> ListTable { get; set; } = new();
}

public class CreateTableSpecificationRedisQuery : CreateTableSpecificationQuery
{
}

public record GetAllTableSpecificationsQuery(int? Page, int? PageSize, bool UseCache) : IRequest<TableSpecificationPage>;

public record GetTableSpecificationQuery(Guid Id, bool UseCache) : IRequest<TableSpecificationResponse?>;

public class TableHandlers :
    IRequestHandler<CreateTableSpecificationQuery, IReadOnlyList<TableSpecificationResponse>>,
    IRequestHandler<CreateTableSpecificationRedisQuery, IReadOnlyList<TableSpecificationResponse>>,
    IRequestHandler<GetAllTableSpecificationsQuery, TableSpecificationPage>,
    IRequestHandler<GetTableSpecificationQuery, TableSpecificationResponse?>
{
    private readonly TableSpecificationService _service;

    public TableHandlers(TableSpecificationService service)
    {
        _service = service;
    }

    private Task<IReadOnlyList<TableSpecificationResponse>> Create(CreateTableSpecificationQuery request, CancellationToken ct) =>
        _service.Create(request.ListTable.Select(t => new NewTableSpecification(t.TableNumber, t.ChairNumber, t.TablePic, t.Type)), ct);

    public Task<IReadOnlyList<TableSpecificationResponse>> Handle(CreateTableSpecificationQuery request, CancellationToken ct) =>
        Create(request, ct);

    public Task<IReadOnlyList<TableSpecificationResponse>> Handle(CreateTableSpecificationRedisQuery request, CancellationToken ct) =>
        Create(request, ct);

    public Task<TableSpecificationPage> Handle(GetAllTableSpecificationsQuery request, CancellationToken ct) =>
        _service.GetPage(request.Page, request.PageSize, request.UseCache, ct);

    public Task<TableSpecificationResponse?> Handle(GetTableSpecificationQuery request, CancellationToken ct) =>
        _service.GetById(request.Id, request.UseCache, ct);
}
