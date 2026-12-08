# KPI и аналитика

Баланс хранится как измеримые параметры, а не только как ощущения. Каждое изменение баланса должно иметь причину и ожидаемый эффект. Аналитики в игре пока нет — ниже список того, что собирать.

## KPI
- **Вовлечение:** сессий на игрока, забегов на игрока, средняя длительность забега, возвращаемость.
- **Геймплей:** доля выходов и смертей, PvP-встречи и убийства, PvE-убийства, участие в боссах, время до первого боя, время до выхода.
- **Экономика:** заработано и потрачено валюты, вынесено и потеряно лута (средняя ценность лута, доля потери снаряжения).

## События
GameStarted, MatchFound, Spawned, ItemLooted, ItemLost, EnemyKilled, PlayerKilled, PlayerKilledByPlayer, BossKilled, QuestCompleted, ExtractionStarted, ExtractionSuccessful, ExtractionFailed, PlayerDied, MatchEnded.

```text
event_name, timestamp, player_id, session_id, match_id, map_id, mode, payload
```
