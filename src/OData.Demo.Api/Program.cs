using Microsoft.AspNetCore.OData;
using Microsoft.AspNetCore.OData.Batch;
using Microsoft.AspNetCore.OData.Query.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.OData.Edm;
using OData.Demo.Api.Data;
using OData.Demo.Api.Edm;
using OData.Demo.Api.OData;

var builder = WebApplication.CreateBuilder(args);

const string CorsPolicy = "spa";
builder.Services.AddCors(o => o.AddPolicy(CorsPolicy, p => p
    .AllowAnyOrigin()
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders("X-OData-SQL")));

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<SqlCaptureInterceptor>();

builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")
                      ?? "Data Source=ecommerce.db");
    options.AddInterceptors(sp.GetRequiredService<SqlCaptureInterceptor>());
});

// Modelo EDM compartilhado (usado também pelo DiagnosticsController)
IEdmModel edmModel = EdmModelBuilder.Build();
builder.Services.AddSingleton(edmModel);

builder.Services
    .AddControllers()
    .AddOData(options =>
    {
        options.Select().Filter().OrderBy().Expand().Count().SetMaxTop(100);
        options.AddRouteComponents(
            routePrefix: "odata",
            model: edmModel,
            configureServices: services =>
            {
                services.AddSingleton<ISearchBinder, StringSearchBinder>();
                services.AddSingleton<ODataBatchHandler>(new DefaultODataBatchHandler());
            });
    });

var app = builder.Build();

// Cria/popula o SQLite na inicialização (offline e portátil)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    DbSeeder.Seed(db);
}

// Expõe no header X-OData-SQL o SQL traduzido pelo EF (fecha o ciclo OData -> SQL no front)
app.Use(async (ctx, next) =>
{
    ctx.Response.OnStarting(() =>
    {
        if (ctx.Items[SqlCaptureInterceptor.ItemsKey] is List<string> sql && sql.Count > 0)
        {
            var joined = string.Join("\n---\n", sql).Replace("\r", " ").Replace("\n", " \\n ");
            ctx.Response.Headers["X-OData-SQL"] = joined.Length > 7000 ? joined[..7000] : joined;
        }
        return Task.CompletedTask;
    });
    await next();
});

if (app.Environment.IsDevelopment())
{
    app.UseODataRouteDebug(); // GET /$odata lista todas as rotas mapeadas
}

app.UseCors(CorsPolicy);
app.UseODataBatching();
app.UseRouting();
app.MapControllers();

app.Run();
