using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using CarCompass;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 32768);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);
builder.Services.AddSingleton<Catalog>();
var app = builder.Build();
var pathBase = Environment.GetEnvironmentVariable("CAR_COMPASS_PATH_BASE");
if (!string.IsNullOrWhiteSpace(pathBase)) app.UsePathBase(pathBase);
var catalog = app.Services.GetRequiredService<Catalog>();
app.Use(async (context, next) => {
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    await next();
});
app.UseStaticFiles(new StaticFileOptions { FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(Path.Combine(app.Environment.ContentRootPath,"web")) });
app.MapGet("/", () => Results.File(Path.Combine(app.Environment.ContentRootPath,"web/index.html"),"text/html; charset=utf-8"));
app.MapGet("/api/health", () => new { status="ok",app="car-compass",cars=catalog.Cars.Length,model=catalog.Model.Name });
app.MapGet("/api/meta", () => new { count=catalog.Cars.Length,modelsByBrand=catalog.ModelsByBrand,brands=catalog.Cars.Select(c=>c.Brand).Distinct().Order(),fuels=catalog.Cars.Select(c=>c.Fuel).Distinct().Order(),transmissions=catalog.Cars.Select(c=>c.Transmission).Distinct().Order(),currency="GBP",minYear=catalog.Cars.Min(c=>c.Year),maxYear=catalog.Cars.Max(c=>c.Year),provenance=catalog.Provenance });
app.MapGet("/api/experiment", () => Results.File(Path.Combine(app.Environment.ContentRootPath,"results/experiment.json"),"application/json"));
app.MapPost("/api/recommend", (Preferences p) => {
    var error=catalog.Validate(p);
    if(error is not null)return Results.BadRequest(new {error});
    var timer=Stopwatch.StartNew();var result=catalog.Recommend(p);
    return Results.Ok(new { preferences=p,eligible=result.Eligible,items=result.Items,milliseconds=timer.Elapsed.TotalMilliseconds,currency="GBP",catalogueDate="2020",model=catalog.Model.Name });
});
app.MapGet("/api/cars/{id}", (string id) => catalog.ById.TryGetValue(id,out var car) ? Results.Ok(car) : Results.NotFound(new {error="Unknown car"}));
app.MapGet("/api/similar/{id}", (string id) => catalog.ById.TryGetValue(id,out var car) ? Results.Ok(catalog.Similar(car)) : Results.NotFound(new {error="Unknown car"}));
app.MapPost("/api/predict", (Car car) => {
    if(!Catalog.ValidFeatures(car))return Results.BadRequest(new {error="Invalid vehicle features"});
    return Results.Ok(new {estimatedPrice=catalog.Model.Predict(car),currency="GBP",model=catalog.Model.Name,unknownCategories=catalog.Model.UnknownCategories(car),note="Historical asking-price model; not a current valuation or inspection"});
});
if(args.Contains("--verify")){Verifier.Run(catalog,app.Environment.ContentRootPath);return;}
app.Run();
