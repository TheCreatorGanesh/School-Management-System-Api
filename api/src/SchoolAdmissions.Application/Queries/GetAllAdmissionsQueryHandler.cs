using EventFlow.PostgreSql.Connections;
using EventFlow.Queries;
using SchoolAdmissions.Application.ReadModels;

namespace SchoolAdmissions.Application.Queries;

public sealed class GetAllAdmissionsQueryHandler
    : IQueryHandler<GetAllAdmissionsQuery, PagedAdmissionsResult>
{
    private readonly IPostgreSqlConnection _connection;

    public GetAllAdmissionsQueryHandler(IPostgreSqlConnection connection) =>
        _connection = connection;

    public async Task<PagedAdmissionsResult> ExecuteQueryAsync(
        GetAllAdmissionsQuery query,
        CancellationToken cancellationToken)
    {
        var countRows = await _connection.QueryAsync<int>(
            default,
            cancellationToken,
            "SELECT COUNT(*)::int FROM admission",
            null);

        var totalRecords = countRows.FirstOrDefault();

        var offset = (query.PageNumber - 1) * query.PageCount;
        var parameters = new { Limit = query.PageCount, Offset = offset };

        var rows = await _connection.QueryAsync<AdmissionReadModel>(
            default,
            cancellationToken,
            """
            SELECT * FROM admission
            ORDER BY startedat DESC
            LIMIT @Limit OFFSET @Offset
            """,
            parameters);

        return new PagedAdmissionsResult(
            rows.ToList(),
            totalRecords,
            query.PageNumber,
            query.PageCount);
    }
}
