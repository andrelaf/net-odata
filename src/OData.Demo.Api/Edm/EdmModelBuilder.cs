using Microsoft.OData.Edm;
using Microsoft.OData.ModelBuilder;
using OData.Demo.Api.Domain;

namespace OData.Demo.Api.Edm;

public static class EdmModelBuilder
{
    public static IEdmModel Build()
    {
        var builder = new ODataConventionModelBuilder();

        builder.EntitySet<Category>("Categories");
        builder.EntitySet<Product>("Products");
        builder.EntitySet<Customer>("Customers");
        builder.EntitySet<Order>("Orders");

        var orderLines = builder.EntitySet<OrderLine>("OrderLines");
        orderLines.EntityType.HasKey(ol => new { ol.OrderId, ol.ProductId });

        // ---- Bound function (entidade): GET /odata/Products(1)/CalculateDiscount(percentage=10)
        var calcDiscount = builder.EntityType<Product>().Function("CalculateDiscount").Returns<decimal>();
        calcDiscount.Parameter<decimal>("percentage");

        // ---- Bound function (coleção): GET /odata/Products/MostExpensive()
        builder.EntityType<Product>().Collection
            .Function("MostExpensive")
            .ReturnsFromEntitySet<Product>("Products");

        // ---- Bound function com parâmetro opcional: GET /odata/Products/Search(query='abc',maxResults=10)
        var search = builder.EntityType<Product>().Collection
            .Function("Search")
            .ReturnsCollectionFromEntitySet<Product>("Products");
        search.Parameter<string>("query");
        search.Parameter<int>("maxResults").Optional();

        // ---- Unbound function (import): GET /odata/GetTotalRevenue(year=2024)
        var revenue = builder.Function("GetTotalRevenue").Returns<decimal>();
        revenue.Parameter<int>("year");

        // ---- Bound action: POST /odata/Customers(1)/UpgradeTier  body { "newTier": "Gold" }
        var upgrade = builder.EntityType<Customer>().Action("UpgradeTier").Returns<string>();
        upgrade.Parameter<string>("newTier");

        // ---- Unbound action: POST /odata/ReseedDatabase
        builder.Action("ReseedDatabase").Returns<string>();

        return builder.GetEdmModel();
    }
}
