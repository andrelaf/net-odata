using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Formatter;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Results;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using OData.Demo.Api.Data;
using OData.Demo.Api.Domain;

namespace OData.Demo.Api.Controllers;

public class CustomersController : ODataController
{
    private readonly AppDbContext _db;
    public CustomersController(AppDbContext db) => _db = db;

    // Sem PageSize: evita o SQL APPLY (não suportado no SQLite) ao expandir a coleção Orders.
    [EnableQuery(MaxExpansionDepth = 3, MaxTop = 100)]
    public IQueryable<Customer> Get() => _db.Customers.AsQueryable();

    [EnableQuery]
    public SingleResult<Customer> Get([FromRoute] int key) =>
        SingleResult.Create(_db.Customers.Where(c => c.Id == key));

    // POST /odata/Customers(1)/UpgradeTier   body: { "newTier": "Gold" }  -> bound action
    [HttpPost]
    public ActionResult<string> UpgradeTier([FromRoute] int key, [FromBody] ODataActionParameters parameters)
    {
        var customer = _db.Customers.FirstOrDefault(c => c.Id == key);
        if (customer is null) return NotFound();

        if (parameters is null || !parameters.TryGetValue("newTier", out var raw) ||
            !Enum.TryParse<CustomerTier>(raw?.ToString(), ignoreCase: true, out var tier))
            return BadRequest("Parâmetro 'newTier' inválido. Use Bronze, Silver, Gold ou Platinum.");

        var old = customer.Tier;
        customer.Tier = tier;
        _db.SaveChanges();
        return Ok($"Customer {customer.Id} atualizado de {old} para {tier}.");
    }
}
