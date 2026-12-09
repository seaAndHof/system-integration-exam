# Message ordering when scaling out consumers

Code and results for the System Integration synopsis. Needs .NET 10 and Docker.

Start RabbitMQ, wait about 10 seconds for it to start, then enable the plugin:

```sh
docker run -d --name synopsis-rabbit --user rabbitmq -p 5673:5672 rabbitmq:3.12.4-management-alpine
docker exec synopsis-rabbit rabbitmq-plugins enable rabbitmq_consistent_hash_exchange
```

Run the tests and the experiment (about 5 minutes, writes `results/`):

```sh
dotnet test
dotnet run -c Release --project src/OrderingLab
```
