using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace CarCompass;

public static class HostedEndpoints
{
    public static void MapCarCompass(this WebApplication app, string prefix, string root)
    {
        var catalog = new Lazy<Catalog>(() => new Catalog(root));
        var routes = app.MapGroup(prefix);
        routes.MapGet("/{asset}", (string asset) => asset switch
        {
            "app.js" or "chat.js" => Results.File(Path.Combine(root, "web", asset), "text/javascript; charset=utf-8"),
            "style.css" => Results.File(Path.Combine(root, "web", asset), "text/css; charset=utf-8"),
            _ => Results.NotFound()
        });
        routes.MapGet("/", () => Results.File(Path.Combine(root,"web/index.html"),"text/html; charset=utf-8"));
        routes.MapGet("/api/health", () => new { status="ok",app="car-compass",cars=catalog.Value.Cars.Length,model=catalog.Value.Model.Name });
        routes.MapGet("/api/meta", () => new { count=catalog.Value.Cars.Length,modelsByBrand=catalog.Value.ModelsByBrand,brands=catalog.Value.Cars.Select(c=>c.Brand).Distinct().Order(),fuels=catalog.Value.Cars.Select(c=>c.Fuel).Distinct().Order(),transmissions=catalog.Value.Cars.Select(c=>c.Transmission).Distinct().Order(),currency="GBP",minYear=catalog.Value.Cars.Min(c=>c.Year),maxYear=catalog.Value.Cars.Max(c=>c.Year),provenance=catalog.Value.Provenance });
        routes.MapGet("/api/experiment", () => Results.File(Path.Combine(root,"results/experiment.json"),"application/json"));
        routes.MapPost("/api/recommend", (Preferences p) => {
            var error=catalog.Value.Validate(p);
            if(error is not null)return Results.BadRequest(new {error});
            var timer=Stopwatch.StartNew();var result=catalog.Value.Recommend(p);
            return Results.Ok(new { preferences=p,eligible=result.Eligible,items=result.Items,milliseconds=timer.Elapsed.TotalMilliseconds,currency="GBP",catalogueDate="2020",model=catalog.Value.Model.Name });
        });
        routes.MapGet("/api/cars/{id}", (string id) => catalog.Value.ById.TryGetValue(id,out var car) ? Results.Ok(car) : Results.NotFound(new {error="Unknown car"}));
        routes.MapGet("/api/similar/{id}", (string id) => catalog.Value.ById.TryGetValue(id,out var car) ? Results.Ok(catalog.Value.Similar(car)) : Results.NotFound(new {error="Unknown car"}));
        routes.MapPost("/api/predict", (Car car) => {
            if(!Catalog.ValidFeatures(car))return Results.BadRequest(new {error="Invalid vehicle features"});
            return Results.Ok(new {estimatedPrice=catalog.Value.Model.Predict(car),currency="GBP",model=catalog.Value.Model.Name,unknownCategories=catalog.Value.Model.UnknownCategories(car),note="Historical asking-price model; not a current valuation or inspection"});
        });
    }
}