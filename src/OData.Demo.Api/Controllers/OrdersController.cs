using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Results;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using OData.Demo.Api.Data;
using OData.Demo.Api.Domain;

namespace OData.Demo.Api.Controllers;

public class OrdersController : ODataController
{
    private readonly AppDbContext _db;
    public OrdersController(AppDbContext db) => _db = db;

    // Permite $expand=Lines($expand=Product),Customer.
    // Sem PageSize: o SQLite não suporta o SQL APPLY que a paginação de coleções aninhadas exigiria.
    [EnableQuery(MaxExpansionDepth = 3, MaxTop = 100)]
    public IQueryable<Order> Get() => _db.Orders.AsQueryable();

    [EnableQuery(MaxExpansionDepth = 3)]
    public SingleResult<Order> Get([FromRoute] int key) =>
        SingleResult.Create(_db.Orders.Where(o => o.Id == key));
}
