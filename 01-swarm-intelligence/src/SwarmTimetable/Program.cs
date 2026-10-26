using SwarmTimetable;
using SwarmTimetable.Web;
using SwarmTimetable.Web.Services;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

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

app.Run();
