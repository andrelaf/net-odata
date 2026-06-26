using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Formatter;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Results;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using OData.Demo.Api.Data;
using OData.Demo.Api.Domain;

namespace OData.Demo.Api.Controllers;

public class ProductsController : ODataController
{
    private readonly AppDbContext _db;
    public ProductsController(AppDbContext db) => _db = db;

    // GET /odata/Products   -> suporta $filter,$select,$expand,$orderby,$top,$skip,$count,$compute,$search,$apply
    [EnableQuery(PageSize = 50, MaxExpansionDepth = 3, MaxTop = 100)]
    public IQueryable<Product> Get() => _db.Products.AsQueryable();

    // GET /odata/Products(1)
    [EnableQuery]
    public SingleResult<Product> Get([FromRoute] int key) =>
        SingleResult.Create(_db.Products.Where(p => p.Id == key));

    // GET /odata/Products(1)/CalculateDiscount(percentage=10)  -> bound function (entidade)
    [HttpGet]
    public ActionResult<decimal> CalculateDiscount([FromRoute] int key, [FromODataUri] decimal percentage)
    {
        var product = _db.Products.FirstOrDefault(p => p.Id == key);
        if (product is null) return NotFound();
        var discounted = Math.Round(product.Price * (1 - percentage / 100m), 2);
        return Ok(discounted);
    }

    // GET /odata/Products/MostExpensive()  -> bound function (coleção)
    [HttpGet]
    [EnableQuery]
    public SingleResult<Product> MostExpensive() =>
        SingleResult.Create(_db.Products.OrderByDescending(p => p.Price).Take(1));

    // GET /odata/Products/Search(query='widget',maxResults=10)  -> bound function com parâmetro opcional
    [HttpGet]
    [EnableQuery]
    public IQueryable<Product> Search([FromODataUri] string query, [FromODataUri] int? maxResults)
    {
        var q = _db.Products.Where(p => p.Name.ToLower().Contains(query.ToLower()));
        if (maxResults is > 0) q = q.Take(maxResults.Value);
        return q;
    }
}
