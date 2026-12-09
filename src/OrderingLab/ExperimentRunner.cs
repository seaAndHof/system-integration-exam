using System.Diagnostics;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace OrderingLab;

public static class ExperimentRunner
{
    public static async Task<RunResult> RunAsync(RunConfig cfg, Scenario scenario, int seed, int port, TimeSpan timeout)
    {
        var runId = Guid.NewGuid().ToString("N")[..8];
        var exchange = $"lab.{runId}.x";
        var queues = cfg.Topology == Topology.Partitioned
            ? Enumerable.Range(0, cfg.Consumers).Select(i => $"lab.{runId}.q{i}").ToArray()
            : [$"lab.{runId}.q"];

        var store = new EntityStore(cfg.Mode);
        var total = scenario.Stream.Count;
        var processed = 0;
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var factory = new ConnectionFactory { HostName = "localhost", Port = port };
        await using var publisherConn = await factory.CreateConnectionAsync();
        await using var publisher = await publisherConn.CreateChannelAsync();

        if (cfg.Topology == Topology.Partitioned)
        {
            await publisher.ExchangeDeclareAsync(exchange, "x-consistent-hash", durable: false, autoDelete: false);
            foreach (var q in queues)
            {
                await publisher.QueueDeclareAsync(q, durable: false, exclusive: false, autoDelete: false);
                await publisher.QueueBindAsync(q, exchange, "100");
            }
        }
        else
        {
            var args = cfg.Topology == Topology.SingleActiveQueue
                ? new Dictionary<string, object?> { ["x-single-active-consumer"] = true }
                : null;
            await publisher.QueueDeclareAsync(queues[0], durable: false, exclusive: false, autoDelete: false, arguments: args);
        }

        var connections = new List<IConnection>();
        try
        {
            for (var i = 0; i < cfg.Consumers; i++)
            {
                var conn = await factory.CreateConnectionAsync();
                connections.Add(conn);
                var ch = await conn.CreateChannelAsync();
                await ch.BasicQosAsync(0, prefetchCount: 1, global: false);

                var consumer = new AsyncEventingBasicConsumer(ch);
                consumer.ReceivedAsync += async (_, ea) =>
                {
                    var ev = JsonSerializer.Deserialize<EntityEvent>(ea.Body.Span)!;
                    await Task.Delay(Random.Shared.Next(2, 9));
                    store.Apply(ev);
                    await ch.BasicAckAsync(ea.DeliveryTag, multiple: false);
                    if (Interlocked.Increment(ref processed) == total) done.TrySetResult();
                };

                var queue = cfg.Topology == Topology.Partitioned ? queues[i] : queues[0];
                await ch.BasicConsumeAsync(queue, autoAck: false, consumer);
            }

            var clock = Stopwatch.StartNew();
            foreach (var ev in scenario.Stream)
            {
                var body = JsonSerializer.SerializeToUtf8Bytes(ev);
                if (cfg.Topology == Topology.Partitioned)
                    await publisher.BasicPublishAsync(exchange, routingKey: ev.EntityId.ToString(), body);
                else
                    await publisher.BasicPublishAsync("", routingKey: queues[0], body);
            }

            var finished = await Task.WhenAny(done.Task, Task.Delay(timeout)) == done.Task;
            clock.Stop();

            var verdict = store.Verify(scenario, out var wrongId);
            string? example = null;
            if (wrongId is { } id)
            {
                var kind = scenario.Expected[id].Deleted ? "zombie" : "stale";
                var published = string.Join(' ', scenario.ByEntity[id].Select(e => e.Short));
                example = $"{kind} entity {id}: published [{published}] applied [{store.AppliedOrder(id)}]";
            }

            return new RunResult(cfg.Name, seed, total, scenario.Expected.Count, clock.Elapsed.TotalSeconds,
                verdict.Stale, verdict.Zombie, !finished, example);
        }
        finally
        {
            foreach (var c in connections) await c.DisposeAsync();
            foreach (var q in queues) await publisher.QueueDeleteAsync(q);
            if (cfg.Topology == Topology.Partitioned) await publisher.ExchangeDeleteAsync(exchange);
        }
    }
}
