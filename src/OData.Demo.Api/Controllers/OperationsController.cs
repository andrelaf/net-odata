using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Formatter;
using Microsoft.AspNetCore.OData.Routing.Attributes;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using Microsoft.OData.Edm;
using OData.Demo.Api.Data;
using OData.Demo.Api.Domain;

namespace OData.Demo.Api.Controllers;

// Operações não vinculadas (unbound). O atributo [ODataRouteComponent] usa o prefixo padrão "odata".
public class OperationsController : ODataController
{
    private readonly AppDbContext _db;
    public OperationsController(AppDbContext db) => _db = db;

    // GET /odata/GetTotalRevenue(year=2024)  -> unbound function
    [HttpGet("odata/GetTotalRevenue(year={year})")]
    public ActionResult<decimal> GetTotalRevenue([FromODataUri] int year)
    {
        // SQLite não traduz comparações de DateTimeOffset; projetamos no SQL e filtramos o ano em memória.
        var rows = _db.OrderLines
            .Select(ol => new { ol.Quantity, ol.UnitPrice, ol.Order!.CreatedAt })
            .AsEnumerable();
        var total = rows.Where(r => r.CreatedAt.Year == year)
                        .Sum(r => r.Quantity * r.UnitPrice);
        return Ok(Math.Round(total, 2));
    }

    // POST /odata/ReseedDatabase  -> unbound action (recarrega os dados de demonstração)
    [HttpPost("odata/ReseedDatabase")]
    public ActionResult<string> ReseedDatabase()
    {
        DbSeeder.Seed(_db, force: true);
        var count = _db.Products.Count();
        return Ok($"Banco recarregado. {count} produtos disponíveis.");
    }
}
