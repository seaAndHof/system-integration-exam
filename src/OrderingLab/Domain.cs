namespace OrderingLab;

public enum EventType { Created, Updated, Deleted }

public sealed record EntityEvent(int EntityId, int Version, EventType Type)
{
    public string Short => $"{Type.ToString()[0]}{Version}";
}

public sealed record Expected(bool Deleted, int FinalVersion);

public sealed class Scenario
{
    private const int MaxGap = 3;
    private const double DeleteProbability = 0.3;

    public required IReadOnlyList<EntityEvent> Stream { get; init; }
    public required IReadOnlyDictionary<int, Expected> Expected { get; init; }
    public required IReadOnlyDictionary<int, IReadOnlyList<EntityEvent>> ByEntity { get; init; }

    public static Scenario Generate(int entities, int seed)
    {
        var rng = new Random(seed);
        var slots = new List<(int Slot, EntityEvent Event)>();
        var expected = new Dictionary<int, Expected>();

        for (var id = 0; id < entities; id++)
        {
            var updates = rng.Next(2, 6);
            var deleted = rng.NextDouble() < DeleteProbability;
            var slot = id * 2;
            var version = 1;
            slots.Add((slot, new EntityEvent(id, version, EventType.Created)));
            for (var u = 0; u < updates; u++)
            {
                slot += rng.Next(1, MaxGap + 1);
                slots.Add((slot, new EntityEvent(id, ++version, EventType.Updated)));
            }
            if (deleted)
            {
                slot += rng.Next(1, MaxGap + 1);
                slots.Add((slot, new EntityEvent(id, ++version, EventType.Deleted)));
            }
            expected[id] = new Expected(deleted, version);
        }

        var stream = slots.OrderBy(s => s.Slot).ThenBy(s => s.Event.EntityId).ThenBy(s => s.Event.Version)
            .Select(s => s.Event).ToList();
        var byEntity = stream.GroupBy(e => e.EntityId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<EntityEvent>)g.ToList());
        return new Scenario { Stream = stream, Expected = expected, ByEntity = byEntity };
    }
}
