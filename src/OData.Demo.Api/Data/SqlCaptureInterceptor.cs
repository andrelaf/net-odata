using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace OData.Demo.Api.Data;

/// <summary>
/// Captura o último comando SQL executado na requisição atual (via IHttpContextAccessor)
/// para que a API possa devolvê-lo num header e o front mostrar o ciclo OData -> SQL.
/// </summary>
public class SqlCaptureInterceptor : DbCommandInterceptor
{
    public const string ItemsKey = "__CapturedSql";
    private readonly IHttpContextAccessor _accessor;

    public SqlCaptureInterceptor(IHttpContextAccessor accessor) => _accessor = accessor;

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Capture(command);
        return base.ReaderExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Capture(command);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    private void Capture(DbCommand command)
    {
        var ctx = _accessor.HttpContext;
        if (ctx is null) return;

        var list = ctx.Items[ItemsKey] as List<string>;
        if (list is null)
        {
            list = new List<string>();
            ctx.Items[ItemsKey] = list;
        }
        list.Add(command.CommandText);
    }
}
