# Фазы и вехи

Roadmap описывает проверяемые результаты, а не только список фич. Текущий порядок работ — [Рабочий roadmap](#/plan/roadmap); скоуп закрытого бета-теста — [Closed Beta Test](#/plan/cbt). Правила версий — [Версии и релиз](#/pipelines/release), DD-018.

## Phases
| # | Фаза | Stage | Ориентир версии |
|---|---|---|---|
| 1 | Prototype | Pre-Alpha | `0.1.x` |
| 2 | Core Multiplayer Prototype | Pre-Alpha | `0.2.x` |
| 3 | Vertical Slice | Pre-Alpha | `0.3.x` |
| 4 | Alpha (closed → open) | Alpha | `0.4.x`–`0.5.x` |
| 5 | Beta | Beta | `0.6.x`–`0.7.x` |
| 6 | Early Access | Early Access | `0.8.x`+ |
| 7 | Release Candidate | Release Candidate | `0.9.x` |
| 8 | Release | Release | `1.0.0` |

Каждая фаза должна иметь Definition of Done.

## Stages
- **Pre-Alpha** — игра собирается как система: много прототипов, механики могут исчезать целиком.
- **Alpha** — основные механики есть, но игра нестабильна и активно меняется.
- **Beta** — основные механики определились; фокус — баланс, баги, UX, производительность.
- **Early Access** — игра доступна игрокам в Steam, разработка продолжается.
- **Release Candidate** — если критических проблем не найдено, этот билд становится релизом.
- **Release (1.0)** — первый полноценный релиз; дальше обновления, патчи, DLC.

Alpha ≠ плохая игра, Beta ≠ почти готовая игра: стадия описывает, насколько стабилизировалась разработка.

## MVP
Цель — доказать, что базовый рейдовый цикл интересен: `Enter → Explore → Fight → Loot → Risk Decision → Extract/Die → Progress`.

- [ ] 1 подземелье (7×7, DD-025)
- [ ] Solo
- [ ] 1 playable character
- [ ] movement
- [ ] melee combat
- [ ] PvE enemies
- [ ] loot
- [ ] inventory
- [ ] extraction
- [ ] death/loss
- [ ] persistence
- [ ] multiplayer
- [ ] basic matchmaking
- [ ] basic UI

## Vertical Slice
Полный небольшой игровой опыт: `Hub → Loadout → Matchmaking → Spawn → Explore → PvE → Loot → PvP → Extraction → Death / Success → Rewards → Inventory → Next Raid`.

- [ ] End-to-end flow works
- [ ] Multiplayer stable
- [ ] One compelling POI
- [ ] PvE encounter
- [ ] PvP encounter
- [ ] Extraction tension
- [ ] Persistent result
