using System.Text.Json;

namespace InterestNeighbors;

public static class Verification
{
    public static object Run(MovieDataset data, string dataFolder)
    {
        var cases = new List<object>();
        void Check(string name, Action action) { action(); cases.Add(new { name, passed = true }); }
        static void Require(bool value, string message) { if (!value) throw new InvalidDataException(message); }
        static MovieDataset Fixture(Rating[] rows, int[]? users = null)
        {
            users ??= rows.Select(x => x.UserId).Distinct().Order().ToArray();
            var movies = rows.Select(x => x.MovieId).Distinct().ToDictionary(id => id, id => new Movie(id, "Movie " + id));
            return new(rows, users, movies, new("fixture", rows.Length, users.Length, movies.Count, "", "", "fixture"));
        }
        static Dictionary<long, int> Oracle(LikesIndex likes)
        {
            var ids = likes.ByUser.Keys.Order().ToArray(); var result = new Dictionary<long, int>();
            for (var a = 0; a < ids.Length; a++)
                for (var b = a + 1; b < ids.Length; b++)
                {
                    var common = likes.ByUser[ids[a]].Intersect(likes.ByUser[ids[b]]).Count();
                    if (common > 0) result[Analytics.Key(ids[a], ids[b])] = common;
                }
            return result;
        }
        var tiny = Fixture([new(1, 1, 5), new(1, 2, 4), new(1, 3, 2), new(2, 1, 5), new(2, 2, 5), new(2, 4, 4), new(3, 2, 5), new(4, 8, 1)], [1, 2, 3, 4, 5]);
        Check("known_intersections_and_jaccard", () =>
        {
            var input = Analytics.Prepare(tiny, 4); var p = new AnalysisRequest(1, 4, 1, 10, 2);
            var a = Analytics.Finish(input, Analytics.MapReduce(input, 2), p);
            var b = Analytics.Finish(input, Analytics.PlinqSelfJoin(input, 2), p);
            Require(Analytics.Equal(a, b), "Known engines differ.");
            var neighbor = a.Top[1].First(); Require(neighbor.UserId == 2 && neighbor.Common == 2 && neighbor.Union == 3 && Math.Abs(neighbor.Jaccard - 2.0 / 3) < 1e-12, "Known Jaccard differs.");
        });
        Check("deduplicates_user_movie_observations", () =>
        {
            var input = Analytics.Prepare(Fixture([new(1, 1, 4), new(1, 1, 5), new(2, 1, 5)]), 4);
            Require(input.Likes.Length == 2 && Analytics.MapReduce(input, 1).Single().Value == 1, "Duplicate inflated intersection.");
        });
        Check("threshold_is_inclusive_and_common_filter_is_after_reduce", () =>
        {
            var input = Analytics.Prepare(tiny, 4); var p = new AnalysisRequest(1, 4, 2, 10, 4);
            var result = Analytics.Finish(input, Analytics.MapReduce(input, 4), p);
            Require(input.ByUser[1].Contains(2) && !input.ByUser[1].Contains(3), "Rating filter differs.");
            Require(result.Top[1].Length == 1 && result.Top[1][0].UserId == 2, "Common threshold differs.");
        });
        Check("no_self_neighbors_zero_like_users_and_empty_results", () =>
        {
            var input = Analytics.Prepare(tiny, 4); var p = new AnalysisRequest(1, 4, 50, 10, 1);
            var result = Analytics.Finish(input, Analytics.PlinqSelfJoin(input, 1), p);
            Require(result.Top.Count == 5 && result.Top.All(x => x.Value.Length == 0) && result.Metrics.Coverage == 0 && result.Metrics.MeanJaccard == 0, "Empty result differs.");
        });
        Check("deterministic_ties_and_top_k", () =>
        {
            var input = Analytics.Prepare(Fixture([new(1, 1, 5), new(2, 1, 5), new(3, 1, 5)]), 4);
            var result = Analytics.Finish(input, Analytics.MapReduce(input, 2), new(1, 4, 1, 1, 2));
            Require(result.Top[1].Single().UserId == 2 && result.Top.All(x => x.Value.All(n => n.UserId != x.Key)), "Tie order or self-edge differs.");
        });
        Check("random_fixtures_match_independent_set_oracle", () =>
        {
            var random = new Random(20261101);
            for (var trial = 0; trial < 24; trial++)
            {
                var rows = new List<Rating>();
                for (var user = 1; user <= 12; user++) for (var movie = 1; movie <= 15; movie++)
                    if (random.NextDouble() < .4) rows.Add(new(user, movie, random.Next(1, 6)));
                var input = Analytics.Prepare(Fixture(rows.ToArray(), Enumerable.Range(1, 12).ToArray()), random.Next(1, 6));
                var oracle = Oracle(input);
                foreach (var count in new[] { 1, 2, 4, 8 })
                {
                    var a = Analytics.MapReduce(input, count); var b = Analytics.PlinqSelfJoin(input, count);
                    Require(a.Count == oracle.Count && b.Count == oracle.Count && oracle.All(x => a.GetValueOrDefault(x.Key) == x.Value && b.GetValueOrDefault(x.Key) == x.Value), "Oracle mismatch.");
                }
            }
        });
        Check("rejects_invalid_parameters", () =>
        {
            foreach (var p in new[] { new AnalysisRequest(0), new AnalysisRequest(RatingThreshold: 6), new AnalysisRequest(MinCommon: 0), new AnalysisRequest(K: 26), new AnalysisRequest(Partitions: 0) })
            {
                var rejected = false; try { Analytics.Validate(p, data); } catch (ArgumentException) { rejected = true; }
                Require(rejected, "Invalid parameters accepted.");
            }
        });
        Check("full_movielens_metadata_and_two_engine_equivalence", () =>
        {
            var result = Analytics.Analyze(data, new());
            Require(result.Dataset.Ratings == 100000 && result.Dataset.Users == 943 && result.Dataset.Movies == 1682 && result.ResultsEqual, "Full dataset mismatch.");
            Require(result.Csv.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length == result.Metrics.DirectedNeighbors + 1, "CSV does not contain all directed top-K rows.");
        });
        Check("full_movielens_user42_matches_set_oracle_and_partition_invariance", () =>
        {
            var likes = Analytics.Prepare(data, 4); var p = new AnalysisRequest();
            var first = Analytics.Finish(likes, Analytics.MapReduce(likes, 1), p);
            var second = Analytics.Finish(likes, Analytics.PlinqSelfJoin(likes, 8), p);
            Require(Analytics.Equal(first, second), "Partitions changed full output.");
            foreach (var other in data.Users.Where(x => x != 42))
            {
                var key = Analytics.Key(Math.Min(42, other), Math.Max(42, other));
                Require(first.Common.GetValueOrDefault(key) == likes.ByUser[42].Intersect(likes.ByUser[other]).Count(), "User 42 oracle differs.");
            }
        });
        Check("http_prefixed_routes_json_validation_and_complete_csv", () =>
        {
            var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            listener.Start(); var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port; listener.Stop();
            var start = new System.Diagnostics.ProcessStartInfo("dotnet")
            {
                WorkingDirectory = Directory.GetCurrentDirectory(), UseShellExecute = false,
                RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true
            };
            foreach (var argument in new[] { typeof(Program).Assembly.Location, "serve", "--data", Path.GetFullPath(dataFolder) }) start.ArgumentList.Add(argument);
            start.Environment["ASPNETCORE_URLS"] = $"http://127.0.0.1:{port}";
            start.Environment["INTEREST_PATH_BASE"] = "/apps/movie-interest-neighbors";
            using var process = System.Diagnostics.Process.Start(start)!;
            var stdout = process.StandardOutput.ReadToEndAsync(); var stderr = process.StandardError.ReadToEndAsync();
            try
            {
                using var client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}/apps/movie-interest-neighbors/"), Timeout = TimeSpan.FromSeconds(90) };
                HttpResponseMessage? config = null;
                for (var attempt = 0; attempt < 150; attempt++)
                {
                    try { config = client.GetAsync("api/config").GetAwaiter().GetResult(); if (config.IsSuccessStatusCode) break; } catch (HttpRequestException) { }
                    if (process.HasExited) throw new InvalidDataException("HTTP test process exited: " + stderr.GetAwaiter().GetResult());
                    Thread.Sleep(100);
                }
                Require(config?.IsSuccessStatusCode == true && config.Content.Headers.ContentType?.MediaType == "application/json", "Prefixed config route is not JSON.");
                using var configuration = JsonDocument.Parse(config!.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                Require(configuration.RootElement.GetProperty("dataset").GetProperty("ratings").GetInt32() == 100000, "HTTP dataset differs.");
                var html = client.GetStringAsync("").GetAwaiter().GetResult();
                Require(html.Contains("Interest Atlas"), "Static frontend missing.");
                using var invalid = client.PostAsync("api/analyze", new StringContent("{\"k\":0}", System.Text.Encoding.UTF8, "application/json")).GetAwaiter().GetResult();
                Require((int)invalid.StatusCode == 400, "HTTP parameters not validated.");
                using var invalidChunk = client.PostAsync("api/experiment/chunk", new StringContent("{}", System.Text.Encoding.UTF8, "application/json")).GetAwaiter().GetResult();
                Require((int)invalidChunk.StatusCode == 400, "HTTP chunk route not validated.");
                using var response = client.PostAsync("api/analyze", new StringContent("{}", System.Text.Encoding.UTF8, "application/json")).GetAwaiter().GetResult();
                Require(response.IsSuccessStatusCode, "HTTP analysis failed.");
                using var analysis = JsonDocument.Parse(response.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                var result = analysis.RootElement;
                Require(result.GetProperty("resultsEqual").GetBoolean() && result.GetProperty("neighbors").GetArrayLength() == 10, "HTTP analysis differs.");
                Require(result.GetProperty("csv").GetString()!.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length == result.GetProperty("metrics").GetProperty("directedNeighbors").GetInt32() + 1, "HTTP CSV incomplete.");
            }
            finally
            {
                if (!process.HasExited) process.Kill(true);
                process.WaitForExit(); Task.WhenAll(stdout, stderr).GetAwaiter().GetResult();
            }
        });
        return new { successful = true, testsRun = cases.Count, failures = 0, errors = 0, skipped = 0, cases,
            mode = "csharp-mapreduce-plinq-movielens-100k", dataset = data.Info, runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription };
    }
}
