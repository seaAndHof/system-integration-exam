namespace OrderingLab.Tests;

public class ScenarioTests
{
    [Fact]
    public void SameSeed_GivesSameStream()
    {
        var a = Scenario.Generate(100, 5).Stream;
        var b = Scenario.Generate(100, 5).Stream;
        Assert.Equal(a, b);
    }

    [Fact]
    public void PerEntityOrder_IsAlwaysIncreasing_AndDeleteIsLast()
    {
        var s = Scenario.Generate(300, 3);
        foreach (var (_, events) in s.ByEntity)
        {
            Assert.Equal(EventType.Created, events[0].Type);
            Assert.Equal(Enumerable.Range(1, events.Count), events.Select(e => e.Version));
            Assert.DoesNotContain(events.Take(events.Count - 1), e => e.Type == EventType.Deleted);
        }
    }

    [Fact]
    public void Expected_MatchesStream()
    {
        var s = Scenario.Generate(200, 9);
        foreach (var (id, exp) in s.Expected)
        {
            var last = s.ByEntity[id][^1];
            Assert.Equal(last.Version, exp.FinalVersion);
            Assert.Equal(last.Type == EventType.Deleted, exp.Deleted);
        }
    }

    [Fact]
    public void Events_OfOneEntity_AreClose_SoConcurrentConsumersCanOvertake()
    {
        var s = Scenario.Generate(300, 1);
        var position = s.Stream.Select((e, i) => (e, i)).ToDictionary(x => x.e, x => x.i);
        var gaps = s.ByEntity.Values.SelectMany(events =>
            events.Zip(events.Skip(1), (x, y) => position[y] - position[x])).ToList();
        Assert.True(gaps.Average() < 15, $"mean message distance between consecutive events was {gaps.Average():F1}");
    }
}
