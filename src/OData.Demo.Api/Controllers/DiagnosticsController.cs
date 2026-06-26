using Microsoft.AspNetCore.Mvc;
using Microsoft.OData;
using Microsoft.OData.Edm;
using Microsoft.OData.UriParser;

namespace OData.Demo.Api.Controllers;

/// <summary>
/// Endpoint REST simples (não roteado por OData) que recebe um entity set e uma query string OData,
/// faz o parsing/validação com o ODataUriParser e devolve a decomposição. Mostra ao front
/// como o servidor interpreta a URL antes de executá-la.
/// </summary>
[ApiController]
[Route("api/route-info")]
public class DiagnosticsController : ControllerBase
{
    private readonly IEdmModel _model;
    public DiagnosticsController(IEdmModel model) => _model = model;

    // GET /api/route-info?target=Products&$filter=Price gt 100&$orderby=Price desc&...
    [HttpGet]
    public IActionResult Get([FromQuery] string target)
    {
        if (string.IsNullOrWhiteSpace(target))
            return BadRequest("Informe o parâmetro 'target' (ex.: Products).");

        // Reconstrói a query string OData (ignora 'target')
        var odataParams = Request.Query
            .Where(kv => kv.Key.StartsWith('$'))
            .ToDictionary(kv => kv.Key, kv => kv.Value.ToString());

        var rawQuery = string.Join("&", odataParams.Select(kv => $"{kv.Key}={kv.Value}"));
        var relative = $"{target}?{rawQuery}";

        var result = new Dictionary<string, object?>
        {
            ["target"] = target,
            ["odataUrl"] = $"/odata/{relative}",
            ["queryOptions"] = odataParams,
            ["valid"] = true,
            ["parseError"] = null
        };

        try
        {
            var serviceRoot = new Uri($"{Request.Scheme}://{Request.Host}/odata/");
            var parser = new ODataUriParser(
                _model,
                serviceRoot,
                new Uri(serviceRoot, relative));

            parser.ParseUri(); // dispara erros de sintaxe/semântica se a query for inválida

            result["parsed"] = new
            {
                filter = odataParams.GetValueOrDefault("$filter"),
                orderby = odataParams.GetValueOrDefault("$orderby"),
                select = odataParams.GetValueOrDefault("$select"),
                expand = odataParams.GetValueOrDefault("$expand"),
                compute = odataParams.GetValueOrDefault("$compute"),
                apply = odataParams.GetValueOrDefault("$apply"),
                search = odataParams.GetValueOrDefault("$search"),
                top = odataParams.GetValueOrDefault("$top"),
                skip = odataParams.GetValueOrDefault("$skip"),
                count = odataParams.GetValueOrDefault("$count")
            };
        }
        catch (ODataException ex)
        {
            result["valid"] = false;
            result["parseError"] = ex.Message;
        }

        return Ok(result);
    }
}
