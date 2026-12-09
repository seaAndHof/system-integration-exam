using System.Globalization;
using System.Text;

namespace OrderingLab;

public static class Report
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Csv(IEnumerable<RunResult> runs)
    {
        var sb = new StringBuilder("config,seed,messages,entities,seconds,throughput,wrong,zombie,stale,timed_out\n");
        foreach (var r in runs)
            sb.AppendLine(string.Join(',', r.Config, r.Seed, r.Messages, r.Entities, r.Seconds.ToString("F2", Inv),
                r.Throughput.ToString("F0", Inv), r.Wrong, r.Zombie, r.Stale, r.TimedOut ? "yes" : "no"));
        return sb.ToString();
    }

    public static string Summary(IReadOnlyList<RunResult> runs)
    {
        var seeds = runs.Select(r => r.Seed).Distinct().Count();
        var baseline = runs.Where(r => r.Config == RunConfig.All[0].Name).Average(r => r.Throughput);
        var sb = new StringBuilder();
        sb.AppendLine($"Mean of {seeds} run(s) per configuration, {runs[0].Entities} entities per run.");
        sb.AppendLine();
        sb.AppendLine("| Configuration | Setup | Wrong entities (min-max) | Zombies | Stale | msg/s | x Baseline |");
        sb.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var cfg in RunConfig.All)
        {
            var rs = runs.Where(r => r.Config == cfg.Name).ToList();
            string Mean(Func<RunResult, double> f) => rs.Average(f).ToString("F1", Inv);
            var throughput = rs.Average(r => r.Throughput);
            var wrong = $"{Mean(r => r.Wrong)} ({rs.Min(r => r.Wrong)}-{rs.Max(r => r.Wrong)})";
            var factor = (throughput / baseline).ToString("F1", Inv);
            sb.AppendLine($"| {cfg.Name} | {cfg.Setup} | {wrong} | {Mean(r => r.Zombie)} | {Mean(r => r.Stale)} | " +
                          $"{throughput.ToString("F0", Inv)} | {factor} |" + (rs.Any(r => r.TimedOut) ? " timeout" : ""));
        }
        return sb.ToString();
    }

    public static string Examples(IReadOnlyList<RunResult> runs)
    {
        var sb = new StringBuilder("One wrong entity per configuration. C = Created, U = Updated, D = Deleted; the number is the version.\n\n");
        foreach (var cfg in RunConfig.All)
        {
            var r = runs.Where(x => x.Config == cfg.Name && x.Example is not null)
                .OrderByDescending(x => x.Example!.StartsWith("zombie")).FirstOrDefault();
            if (r is not null) sb.AppendLine($"{cfg.Name} (seed {r.Seed}): {r.Example}");
        }
        return sb.ToString();
    }
}
