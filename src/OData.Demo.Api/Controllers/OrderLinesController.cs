using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Results;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using OData.Demo.Api.Data;
using OData.Demo.Api.Domain;

namespace OData.Demo.Api.Controllers;

public class OrderLinesController : ODataController
{
    private readonly AppDbContext _db;
    public OrderLinesController(AppDbContext db) => _db = db;

    [EnableQuery(PageSize = 100, MaxExpansionDepth = 3, MaxTop = 200)]
    public IQueryable<OrderLine> Get() => _db.OrderLines.AsQueryable();

    // Chave composta: GET /odata/OrderLines(OrderId=1,ProductId=2)
    [EnableQuery]
    public IActionResult Get([FromRoute] int keyOrderId, [FromRoute] int keyProductId)
    {
        var line = _db.OrderLines
            .Where(ol => ol.OrderId == keyOrderId && ol.ProductId == keyProductId);
        return Ok(SingleResult.Create(line));
    }
}
