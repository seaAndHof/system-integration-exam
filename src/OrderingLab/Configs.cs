namespace OrderingLab;

public enum Topology
{
    SingleQueue,
    SingleActiveQueue,
    Partitioned,
}

public sealed record RunConfig(string Name, string Setup, int Consumers, Topology Topology, StoreMode Mode)
{
    public static readonly IReadOnlyList<RunConfig> All =
    [
        new("Baseline",                  "1 consumer",                              1, Topology.SingleQueue,       StoreMode.Naive),
        new("Scale-out",                 "3 consumers on 1 queue",                  3, Topology.SingleQueue,       StoreMode.Naive),
        new("Version check",             "Scale-out + version check",               3, Topology.SingleQueue,       StoreMode.VersionCheck),
        new("Version check + tombstone", "Scale-out + version check + tombstone",   3, Topology.SingleQueue,       StoreMode.VersionCheckTombstone),
        new("Partitioned",               "3 queues by entity id, 1 consumer each",  3, Topology.Partitioned,       StoreMode.Naive),
        new("Single active consumer",    "3 consumers on 1 queue, only 1 active",   3, Topology.SingleActiveQueue, StoreMode.Naive),
    ];
}

public sealed record RunResult(
    string Config, int Seed, int Messages, int Entities, double Seconds, int Stale, int Zombie, bool TimedOut,
    string? Example)
{
    public int Wrong => Stale + Zombie;
    public double Throughput => Seconds > 0 ? Messages / Seconds : 0;
}
