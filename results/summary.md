Mean of 5 run(s) per configuration, 500 entities per run.

| Configuration | Setup | Wrong entities (min-max) | Zombies | Stale | msg/s | x Baseline |
|---|---|---|---|---|---|---|
| Baseline | 1 consumer | 0.0 (0-0) | 0.0 | 0.0 | 151 | 1.0 |
| Scale-out | 3 consumers on 1 queue | 14.6 (11-18) | 2.8 | 11.8 | 498 | 3.3 |
| Version check | Scale-out + version check | 2.4 (1-4) | 2.4 | 0.0 | 489 | 3.2 |
| Version check + tombstone | Scale-out + version check + tombstone | 0.0 (0-0) | 0.0 | 0.0 | 497 | 3.3 |
| Partitioned | 3 queues by entity id, 1 consumer each | 0.0 (0-0) | 0.0 | 0.0 | 428 | 2.8 |
| Single active consumer | 3 consumers on 1 queue, only 1 active | 0.0 (0-0) | 0.0 | 0.0 | 151 | 1.0 |
