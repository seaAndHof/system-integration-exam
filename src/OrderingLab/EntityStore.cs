namespace OrderingLab;

public enum StoreMode
{
    Naive,
    VersionCheck,
    VersionCheckTombstone,
}

public readonly record struct Verdict(int Stale, int Zombie)
{
    public int Wrong => Stale + Zombie;
}

public sealed class EntityStore(StoreMode mode)
{
    private sealed record Row(int Version, bool Deleted);

    private readonly object _gate = new();
    private readonly Dictionary<int, Row> _rows = new();
    private readonly Dictionary<int, List<string>> _applied = new();

    public void Apply(EntityEvent e)
    {
        lock (_gate)
        {
            if (!_applied.TryGetValue(e.EntityId, out var trace)) _applied[e.EntityId] = trace = [];
            trace.Add(e.Short);

            if (mode != StoreMode.Naive && _rows.TryGetValue(e.EntityId, out var row) && row.Version >= e.Version)
                return;

            if (e.Type != EventType.Deleted) _rows[e.EntityId] = new Row(e.Version, Deleted: false);
            else if (mode == StoreMode.VersionCheckTombstone) _rows[e.EntityId] = new Row(e.Version, Deleted: true);
            else _rows.Remove(e.EntityId);
        }
    }

    public string AppliedOrder(int entityId)
    {
        lock (_gate) return _applied.TryGetValue(entityId, out var t) ? string.Join(' ', t) : "";
    }

    public Verdict Verify(Scenario scenario, out int? example)
    {
        int stale = 0, zombie = 0;
        int? firstStale = null, firstZombie = null;
        lock (_gate)
        {
            foreach (var (id, exp) in scenario.Expected.OrderBy(kv => kv.Key))
            {
                _rows.TryGetValue(id, out var row);
                var present = row is { Deleted: false };
                if (exp.Deleted && present) { zombie++; firstZombie ??= id; }
                else if (!exp.Deleted && (!present || row!.Version != exp.FinalVersion)) { stale++; firstStale ??= id; }
            }
        }
        example = firstZombie ?? firstStale;
        return new Verdict(stale, zombie);
    }
}
