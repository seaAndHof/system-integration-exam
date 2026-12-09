namespace OrderingLab.Tests;

public class EntityStoreTests
{
    private static EntityEvent C(int id, int v) => new(id, v, EventType.Created);
    private static EntityEvent U(int id, int v) => new(id, v, EventType.Updated);
    private static EntityEvent D(int id, int v) => new(id, v, EventType.Deleted);

    private static Scenario TwoEntities() => new()
    {
        Stream = [C(0, 1), U(0, 2), U(0, 3), C(1, 1), U(1, 2), D(1, 3)],
        Expected = new Dictionary<int, Expected> { [0] = new(false, 3), [1] = new(true, 3) },
        ByEntity = new Dictionary<int, IReadOnlyList<EntityEvent>>(),
    };

    private static Verdict Verify(EntityStore s) => s.Verify(TwoEntities(), out _);

    [Fact]
    public void InOrder_IsCorrect_ForEveryMode()
    {
        foreach (var mode in Enum.GetValues<StoreMode>())
        {
            var store = new EntityStore(mode);
            foreach (var e in TwoEntities().Stream) store.Apply(e);
            Assert.Equal(0, Verify(store).Wrong);
        }
    }

    [Fact]
    public void Naive_LateUpdateOverwritesNewerState()
    {
        var store = new EntityStore(StoreMode.Naive);
        foreach (var e in new[] { C(0, 1), U(0, 3), U(0, 2), C(1, 1), U(1, 2), D(1, 3) }) store.Apply(e);
        Assert.Equal(1, Verify(store).Stale);
    }

    [Fact]
    public void Naive_LateUpdateAfterDelete_ResurrectsEntity()
    {
        var store = new EntityStore(StoreMode.Naive);
        foreach (var e in new[] { C(0, 1), U(0, 2), U(0, 3), C(1, 1), D(1, 3), U(1, 2) }) store.Apply(e);
        Assert.Equal(1, Verify(store).Zombie);
    }

    [Fact]
    public void VersionCheck_DiscardsLateUpdate()
    {
        var store = new EntityStore(StoreMode.VersionCheck);
        foreach (var e in new[] { C(0, 1), U(0, 3), U(0, 2), C(1, 1), U(1, 2), D(1, 3) }) store.Apply(e);
        Assert.Equal(0, Verify(store).Wrong);
    }

    [Fact]
    public void VersionCheck_WithoutTombstone_StillResurrectsDeletedEntity()
    {
        var store = new EntityStore(StoreMode.VersionCheck);
        foreach (var e in new[] { C(0, 1), U(0, 2), U(0, 3), C(1, 1), D(1, 3), U(1, 2) }) store.Apply(e);
        Assert.Equal(1, Verify(store).Zombie);
    }

    [Fact]
    public void VersionCheck_WithTombstone_KeepsDeletedEntityDeleted()
    {
        var store = new EntityStore(StoreMode.VersionCheckTombstone);
        foreach (var e in new[] { C(0, 1), U(0, 2), U(0, 3), C(1, 1), D(1, 3), U(1, 2) }) store.Apply(e);
        Assert.Equal(0, Verify(store).Wrong);
    }

    [Fact]
    public void AppliedOrder_RecordsArrivalOrder()
    {
        var store = new EntityStore(StoreMode.Naive);
        store.Apply(C(7, 1)); store.Apply(U(7, 3)); store.Apply(U(7, 2));
        Assert.Equal("C1 U3 U2", store.AppliedOrder(7));
    }
}
