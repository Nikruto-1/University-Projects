using SwarmTimetable.Examples;
using SwarmTimetable;
using SwarmTimetable.Web;
using SwarmTimetable.Web.Services;

if(args is ["--verify-handout"]) {Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(TspExample.Verify()));return;}

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// A hosted service can share a domain with the academic portal.
// Leave this variable unset for the original local root URL.
var pathBase = Environment.GetEnvironmentVariable("SWARM_PATH_BASE");
if (!string.IsNullOrWhiteSpace(pathBase)) app.UsePathBase(pathBase);

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();

app.MapGet("/api/config", () => Results.Ok(new
{
    rooms = TimetableProblem.Rooms.Select((room, index) => new { id = index, name = room.Name, capacity = room.Capacity }),
    slots = TimetableProblem.Slots.Select((name, index) => new { id = index, name }),
    lessons = TimetableProblem.Lessons.Select((lesson, index) => new
    {
        id = index + 1,
        subject = lesson.Subject,
        teacher = lesson.Teacher,
        group = lesson.Group,
        students = lesson.Students,
        unavailableSlots = lesson.UnavailableSlots.OrderBy(x => x)
    }),
    variant = 9,
    implementation = "ASP.NET Core / C#"
}));

app.MapPost("/api/run", (RunRequest request) =>
{
    var error = TimetableService.Validate(request);
    return error is not null ? Results.BadRequest(new { error }) : Results.Ok(TimetableService.Run(request));
});

app.MapPost("/api/compare", (CompareRequest request) =>
{
    var error = TimetableService.Validate(request);
    if (error is not null) return Results.BadRequest(new { error });
    if (request.Repeats < 1 || request.Repeats > 12) return Results.BadRequest(new { error = "Кількість повторів має бути від 1 до 12." });
    if (request.Seed + request.Repeats > 1_000_000) return Results.BadRequest(new { error = "Некоректна комбінація seed і повторів." });
    return Results.Ok(TimetableService.Compare(request));
});


var workedExampleGate=new SemaphoreSlim(1,1);
app.MapGet("/api/examples/tsp/config",()=>TspExample.Config());
app.MapPost("/api/examples/tsp/run",async Task<IResult> (TspRequest request)=>{
    try {TspExample.Validate(request);}catch(ArgumentException ex){return Results.BadRequest(new{error=ex.Message});}
    if(!await workedExampleGate.WaitAsync(0))return Results.Json(new{error="An example is running. Please retry."},statusCode:429);
    try {return Results.Ok(await Task.Run(()=>TspExample.Compare(request)));}finally{workedExampleGate.Release();}
});

app.Run();
