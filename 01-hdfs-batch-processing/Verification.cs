using System.Text.Json;

namespace HdfsBatch;

public static class Verification
{
    public static async Task<int> RunAsync(bool unitOnly)
    {
        var checks = new List<VerificationCase>();
        async Task Check(string name, Func<Task> action)
        {
            try { await action(); checks.Add(new(name, name.Replace('_', ' '), true, null)); }
            catch (Exception ex) { checks.Add(new(name, name.Replace('_', ' '), false, ex.Message)); throw; }
        }
        static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
        static void Reject(Action action)
        {
            try { action(); } catch (BatchValidationException) { return; }
            throw new InvalidOperationException("Expected validation rejection.");
        }
        try
        {
            await Check("mapper_counts_blank_lines_and_unterminated_final_line", async () =>
            {
                var output = new StringWriter();
                await Streaming.MapperAsync(new StringReader("a\n\nb"), output, "hdfs://127.0.0.1:9000/in/nested/a.txt", "/in");
                Require(output.ToString().Replace("\r\n", "\n") == "nested/a.txt\t1\nnested/a.txt\t1\nnested/a.txt\t1\n", "Mapper records differ.");
            });
            await Check("mapper_empty_input_has_no_records", async () =>
            {
                var output = new StringWriter();
                await Streaming.MapperAsync(new StringReader(""), output, "/in/empty.txt", "/in");
                Require(output.ToString() == "", "Empty mapper output differs.");
            });
            await Check("relative_keys_distinguish_duplicate_basenames", () =>
            {
                Require(Streaming.RelativeInputKey("/in/a/file.txt", "/in") == "a/file.txt", "Relative path missing.");
                Require(Streaming.RelativeInputKey("/in/a/file.txt", "/in") != Streaming.RelativeInputKey("/in/b/file.txt", "/in"), "Duplicate basenames collide.");
                return Task.CompletedTask;
            });
            await Check("reducer_groups_and_sums_long_counts", async () =>
            {
                var output = new StringWriter();
                await Streaming.ReducerAsync(new StringReader("a.txt\t2147483648\na.txt\t2\nb.txt\t1\n"), output);
                Require(output.ToString().Replace("\r\n", "\n") == "a.txt\t2147483650\nb.txt\t1\n", "Reducer output differs.");
            });
            await Check("reducer_rejects_overflow_and_unsorted_records", async () =>
            {
                var overflow = false; var unsorted = false;
                try { await Streaming.ReducerAsync(new StringReader("a\t9223372036854775807\na\t1\n"), new StringWriter()); } catch (OverflowException) { overflow = true; }
                try { await Streaming.ReducerAsync(new StringReader("b\t1\na\t1\n"), new StringWriter()); } catch (InvalidDataException) { unsorted = true; }
                Require(overflow && unsorted, "Reducer accepted invalid input.");
            });
            await Check("validation_rejects_paths_duplicates_null_and_invalid_unicode", () =>
            {
                Reject(() => BatchService.Validate(new([new("../x.txt", "x")])));
                Reject(() => BatchService.Validate(new([new("same.txt", "x"), new("same.txt", "y")])));
                Reject(() => BatchService.Validate(new([new("x.txt", null)])));
                Reject(() => BatchService.Validate(new([new("x.txt", "\ud800")])));
                Reject(() => BatchService.Validate(new(null)));
                return Task.CompletedTask;
            });
            await Check("validation_enforces_utf8_byte_limit_and_file_limit", () =>
            {
                Require(BatchService.Validate(new([new("x.txt", new string('x', 65536))]))[0].Bytes.Length == 65536, "Boundary rejected.");
                Reject(() => BatchService.Validate(new([new("x.txt", new string('я', 32769))])));
                Reject(() => BatchService.Validate(new(Enumerable.Range(0, 13).Select(x => new InputFile("x" + x + ".txt", "")).ToArray())));
                return Task.CompletedTask;
            });
            await Check("counter_parser_uses_actual_last_values_and_nullable_missing", () =>
            {
                var job = JobRun.FromLog("Running job: job_local123_0001\n Map input records=9\n Reduce input groups=3\n Reduce output records=3\n HDFS: Number of bytes read=27\n");
                Require(job.MapInputRecords == 9 && job.ReduceInputGroups == 3 && job.BytesRead == 27 && job.BytesWritten is null, "Counter parser differs.");
                return Task.CompletedTask;
            });
            if (!unitOnly)
            {
                await using var runtime = await HadoopRuntime.StartAsync();
                var service = new BatchService(runtime);
                await Check("base_hdfs_upload_read_count_write_and_list", async () =>
                {
                    var path = "/base-example-" + Guid.NewGuid().ToString("N");
                    await runtime.Hdfs.MkdirsAsync(path);
                    var bytes = System.Text.Encoding.UTF8.GetBytes("перший\n\nтретій");
                    await runtime.Hdfs.CreateAsync(path + "/input.txt", bytes);
                    var readback = await runtime.Hdfs.OpenAsync(path + "/input.txt");
                    Require(bytes.AsSpan().SequenceEqual(readback), "Base HDFS readback differs.");
                    using var reader = new StringReader(System.Text.Encoding.UTF8.GetString(readback));
                    long lines = 0;
                    while (reader.ReadLine() is not null) lines++;
                    Require(lines == 3, "Base C# line count differs.");
                    await runtime.Hdfs.CreateAsync(path + "/result.txt", System.Text.Encoding.UTF8.GetBytes("input.txt\t" + lines + "\n"));
                    var listing = await runtime.Hdfs.ListAsync(path);
                    Require(listing.Length == 2 && listing.All(x => x.Type == "FILE" && x.Replication == 1), "Base HDFS listing differs.");
                    Require(System.Text.Encoding.UTF8.GetString(await runtime.Hdfs.OpenAsync(path + "/result.txt")) == "input.txt\t3\n", "Base result readback differs.");
                });
                await Check("real_hdfs_streaming_default_sample", async () =>
                {
                    var result = await service.RunAsync(new(Samples.Files));
                    Require(result.TotalLines == 9 && result.Files.Length == 4, "Sample counts differ.");
                    Require(result.Files.Single(x => x.Name == "alpha.txt").LineCount == 3, "alpha differs.");
                    Require(result.Files.Single(x => x.Name == "beta.txt").LineCount == 4, "beta differs.");
                    Require(result.Files.Single(x => x.Name == "unicode.txt").LineCount == 2, "unicode differs.");
                    Require(result.Files.Single(x => x.Name == "empty.txt").LineCount == 0, "empty differs.");
                    Require(result.Job.MapInputRecords == 9 && result.Job.ReduceInputGroups == 3 && result.Job.ReduceOutputRecords == 3, "Actual Hadoop counters differ.");
                    Require(result.OutputFiles.Any(x => x.Name == "result.tsv" && x.Content.Contains("empty.txt\t0")), "HDFS summary missing empty file.");
                    Require(result.Directory.Any(x => x.Type == "FILE" && x.Name == "part-00000" && x.Replication == 1), "Actual HDFS listing differs.");
                    await File.WriteAllTextAsync("result.json", JsonSerializer.Serialize(result, Program.Json));
                });
                await Check("real_hdfs_streaming_all_empty_batch", async () =>
                {
                    var result = await service.RunAsync(new([new("zero.txt", "")]));
                    Require(result.TotalLines == 0 && result.Files.Single().LineCount == 0, "Empty batch differs.");
                    Require(result.Job.MapInputRecords == 0 && result.Job.ReduceOutputRecords == 0, "Empty batch actual counters differ.");
                });
                await Check("real_hdfs_streaming_crlf_unicode_and_no_terminal_newline", async () =>
                {
                    var result = await service.RunAsync(new([new("crlf.txt", "перший\r\n\r\nостанній"), new("lf.txt", "\n")]));
                    Require(result.TotalLines == 4 && result.Files.Single(x => x.Name == "crlf.txt").LineCount == 3, "Newline handling differs.");
                });
                await Check("published_path_serves_json_api_and_executes_batch", async () =>
                {
                    var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
                    listener.Start();
                    var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
                    listener.Stop();
                    var process = new System.Diagnostics.ProcessStartInfo("dotnet")
                    {
                        WorkingDirectory = AppContext.BaseDirectory,
                        RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false
                    };
                    process.ArgumentList.Add(typeof(Program).Assembly.Location);
                    process.ArgumentList.Add("serve");
                    process.Environment["ASPNETCORE_URLS"] = $"http://127.0.0.1:{port}";
                    process.Environment["HDFS_PATH_BASE"] = "/apps/hdfs-batch-processing";
                    await using var server = LoggedProcess.Start(process, Path.Combine(runtime.Workspace, "http-verification"));
                    using var client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}/apps/hdfs-batch-processing/"), Timeout = TimeSpan.FromSeconds(60) };
                    var ready = false;
                    var deadline = DateTime.UtcNow.AddSeconds(90);
                    while (DateTime.UtcNow < deadline)
                    {
                        if (server.HasExited) throw new IOException("HTTP verification server exited: " + await server.TailAsync());
                        try
                        {
                            using var response = await client.GetAsync("api/config");
                            Require(response.Content.Headers.ContentType?.MediaType == "application/json", "Prefixed API returned HTML instead of JSON.");
                            response.EnsureSuccessStatusCode();
                            using var config = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync());
                            Require(config.RootElement.GetProperty("ready").GetBoolean(), "HTTP runtime not ready.");
                            ready = true;
                            break;
                        }
                        catch (HttpRequestException) { await Task.Delay(250); }
                    }
                    Require(ready, "HTTP server did not become ready.");
                    using var input = new StringContent(JsonSerializer.Serialize(new RunRequest([new("http.txt", "one\n\nthree")]), Program.Json), System.Text.Encoding.UTF8, "application/json");
                    using var runResponse = await client.PostAsync("api/run", input);
                    runResponse.EnsureSuccessStatusCode();
                    using var run = JsonDocument.Parse(await runResponse.Content.ReadAsByteArrayAsync());
                    Require(run.RootElement.GetProperty("totalLines").GetInt64() == 3 && run.RootElement.GetProperty("job").GetProperty("state").GetString() == "SUCCEEDED", "HTTP batch result differs.");
                    using var page = await client.GetAsync("");
                    Require(page.IsSuccessStatusCode && page.Content.Headers.ContentType?.MediaType == "text/html", "Application page did not load.");
                });
            }
            var report = new { passed = true, successful = true, testsRun = checks.Count, failures = 0, errors = 0, skipped = 0,
                mode = unitOnly ? "pure-csharp-fixtures" : Program.Mode, checks, cases = checks };
            var json = JsonSerializer.Serialize(report, Program.Json);
            await File.WriteAllTextAsync("test-results.json", json);
            Console.WriteLine(json);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            var json = JsonSerializer.Serialize(new { passed = false, successful = false, testsRun = checks.Count,
                failures = checks.Count(x => !x.Passed), errors = checks.Any(x => !x.Passed) ? 0 : 1, skipped = 0,
                mode = unitOnly ? "pure-csharp-fixtures" : Program.Mode, checks, cases = checks, error = ex.ToString() }, Program.Json);
            await File.WriteAllTextAsync("test-results.json", json);
            Console.Error.WriteLine(json);
            return 1;
        }
    }
}

public sealed record VerificationCase(string Name, string Description, bool Passed, string? Error);
