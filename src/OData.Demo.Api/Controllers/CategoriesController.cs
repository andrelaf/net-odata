using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Results;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using OData.Demo.Api.Data;
using OData.Demo.Api.Domain;

namespace OData.Demo.Api.Controllers;

public class CategoriesController : ODataController
{
    private readonly AppDbContext _db;
    public CategoriesController(AppDbContext db) => _db = db;

    [EnableQuery(PageSize = 50, MaxExpansionDepth = 3, MaxTop = 100)]
    public IQueryable<Category> Get() => _db.Categories.AsQueryable();

    [EnableQuery]
    public SingleResult<Category> Get([FromRoute] int key) =>
        SingleResult.Create(_db.Categories.Where(c => c.Id == key));
}
