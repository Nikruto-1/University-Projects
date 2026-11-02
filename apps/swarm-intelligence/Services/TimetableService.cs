using System.Diagnostics;
using SwarmTimetable;
using SwarmTimetable.Web;

namespace SwarmTimetable.Web.Services;

public static class TimetableService
{
    public static string? Validate(RunRequest request)
    {
        if (request.Algorithm is not ("pso" or "abc" or "cuckoo")) return "Невідомий алгоритм.";
        if (request.Agents < 5 || request.Agents > 90) return "Кількість агентів має бути від 5 до 90.";
        if (request.Iterations < 5 || request.Iterations > 300) return "Кількість ітерацій має бути від 5 до 300.";
        if (request.Seed < 0 || request.Seed > 1_000_000) return "Seed має бути від 0 до 1 000 000.";
        if (request.W < 0 || request.W > 1) return "w має бути від 0 до 1.";
        if (request.C1 < 0 || request.C1 > 4 || request.C2 < 0 || request.C2 > 4) return "c1 і c2 мають бути від 0 до 4.";
        if (request.Limit < 1 || request.Limit > 200) return "limit має бути від 1 до 200.";
        if (request.Pa <= 0 || request.Pa >= 1) return "pa має бути між 0 та 1.";
        if (request.Lambda < 1.01 || request.Lambda > 3) return "lambda має бути від 1.01 до 3.";
        return null;
    }

    public static OptimizationResult Execute(RunRequest input, string algorithm, int seed)
    {
        return algorithm switch
        {
            "pso" => SwarmAlgorithms.PSO(seed, input.Agents, input.Iterations, input.W, input.C1, input.C2),
            "abc" => SwarmAlgorithms.ABC(seed, input.Agents, input.Iterations, input.Limit),
            "cuckoo" => SwarmAlgorithms.CuckooSearch(seed, input.Agents, input.Iterations, input.Pa, input.Lambda),
            _ => throw new ArgumentOutOfRangeException(nameof(algorithm))
        };
    }

    public static object Run(RunRequest input)
    {
        var watch = Stopwatch.StartNew();
        var result = Execute(input, input.Algorithm, input.Seed);
        watch.Stop();
        return new
        {
            algorithm = input.Algorithm,
            bestViolations = result.BestViolations,
            history = result.History,
            schedule = BuildSchedule(result.BestPermutation),
            conflicts = BuildConflicts(result.BestPermutation),
            elapsedMs = watch.ElapsedMilliseconds,
            agents = input.Agents,
            iterations = input.Iterations,
            seed = input.Seed,
            source = "csharp"
        };
    }

    public static object Compare(CompareRequest input)
    {
        var watch = Stopwatch.StartNew();
        var data = new List<object>();
        foreach (string algorithm in new[] { "pso", "abc", "cuckoo" })
        {
            var scores = new List<int>();
            OptimizationResult? bestRun = null;
            for (int repeat = 0; repeat < input.Repeats; repeat++)
            {
                var result = Execute(input, algorithm, input.Seed + repeat);
                scores.Add(result.BestViolations);
                if (bestRun is null || result.BestViolations < bestRun.BestViolations) bestRun = result;
            }
            data.Add(new
            {
                algorithm,
                average = Math.Round(scores.Average(), 2),
                best = scores.Min(),
                worst = scores.Max(),
                successRate = Math.Round(100.0 * scores.Count(x => x == 0) / input.Repeats, 1),
                scores,
                history = bestRun!.History
            });
        }
        watch.Stop();
        return new { algorithms = data, repeats = input.Repeats, iterations = input.Iterations, agents = input.Agents, elapsedMs = watch.ElapsedMilliseconds, source = "csharp" };
    }

    public static object[] BuildSchedule(int[] permutation)
    {
        var rows = new List<object>();
        for (int i = 0; i < TimetableProblem.Lessons.Length; i++)
        {
            TimetableProblem.DecodeAssignment(permutation[i], out var slot, out var room);
            var lesson = TimetableProblem.Lessons[i];
            rows.Add(new
            {
                id = i + 1,
                subject = lesson.Subject,
                teacher = lesson.Teacher,
                group = lesson.Group,
                students = lesson.Students,
                slot,
                room,
                slotLabel = TimetableProblem.Slots[slot],
                roomName = TimetableProblem.Rooms[room].Name,
                roomCapacity = TimetableProblem.Rooms[room].Capacity
            });
        }
        return rows.ToArray();
    }

    public static object[] BuildConflicts(int[] permutation)
    {
        var conflicts = new List<object>();
        var lessons = TimetableProblem.Lessons;
        for (int i = 0; i < lessons.Length; i++)
        {
            TimetableProblem.DecodeAssignment(permutation[i], out var slot, out var room);
            if (TimetableProblem.Rooms[room].Capacity < lessons[i].Students)
                conflicts.Add(new { type = "capacity", lessons = new[] { i + 1 }, detail = $"Недостатня місткість: {lessons[i].Group}, {TimetableProblem.Rooms[room].Name}." });
            if (lessons[i].UnavailableSlots.Contains(slot))
                conflicts.Add(new { type = "unavailable", lessons = new[] { i + 1 }, detail = $"Викладач {lessons[i].Teacher} недоступний у {TimetableProblem.Slots[slot]}." });
            for (int j = i + 1; j < lessons.Length; j++)
            {
                TimetableProblem.DecodeAssignment(permutation[j], out var otherSlot, out var otherRoom);
                if (slot != otherSlot) continue;
                if (room == otherRoom)
                    conflicts.Add(new { type = "room", lessons = new[] { i + 1, j + 1 }, detail = $"Зайнята аудиторія {TimetableProblem.Rooms[room].Name} ({TimetableProblem.Slots[slot]})." });
                if (lessons[i].Teacher == lessons[j].Teacher)
                    conflicts.Add(new { type = "teacher", lessons = new[] { i + 1, j + 1 }, detail = $"Накладка викладача {lessons[i].Teacher} ({TimetableProblem.Slots[slot]})." });
                if (lessons[i].Group == lessons[j].Group)
                    conflicts.Add(new { type = "group", lessons = new[] { i + 1, j + 1 }, detail = $"Накладка групи {lessons[i].Group} ({TimetableProblem.Slots[slot]})." });
            }
        }
        return conflicts.ToArray();
    }
}
