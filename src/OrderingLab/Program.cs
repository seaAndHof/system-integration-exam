using OrderingLab;

var opts = args.Chunk(2).Where(c => c.Length == 2).ToDictionary(c => c[0].TrimStart('-'), c => c[1]);
int Opt(string key, int fallback) => opts.TryGetValue(key, out var v) ? int.Parse(v) : fallback;

var entities = Opt("entities", 500);
var repeats = Opt("repeats", 5);
var firstSeed = Opt("seed", 1);
var port = Opt("port", 5673);
var outDir = opts.GetValueOrDefault("out", "results");
var timeout = TimeSpan.FromSeconds(180);

Directory.CreateDirectory(outDir);
var results = new List<RunResult>();

for (var seed = firstSeed; seed < firstSeed + repeats; seed++)
{
    var scenario = Scenario.Generate(entities, seed);
    foreach (var cfg in RunConfig.All)
    {
        var r = await ExperimentRunner.RunAsync(cfg, scenario, seed, port, timeout);
        results.Add(r);
        Console.WriteLine($"seed {seed}  {cfg.Name,-26} wrong {r.Wrong,3} (zombie {r.Zombie,2}, stale {r.Stale,3})  " +
                          $"{r.Throughput,4:F0} msg/s" + (r.TimedOut ? "  TIMEOUT" : ""));
    }
}

File.WriteAllText(Path.Combine(outDir, "runs.csv"), Report.Csv(results));
File.WriteAllText(Path.Combine(outDir, "summary.md"), Report.Summary(results));
File.WriteAllText(Path.Combine(outDir, "examples.txt"), Report.Examples(results));
Console.WriteLine();
Console.WriteLine(Report.Summary(results));
