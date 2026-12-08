# QA Strategy

## Functional
- Combat
- Inventory
- Loot
- Quests
- Extraction
- Progression
- UI

## Multiplayer
- 2 players
- 3 players
- multiple teams
- PvE + PvP
- boss + players
- simultaneous loot

### Local Setup
Second editor (ParrelSync clone), clone as dedicated server, server build, Photon region — [Тестирование и запуск → мультиплеер и dedicated server](#/pipelines/testing#мультиплеер-и-dedicated-server).

### Recipes
- Solo vs solo: both register for Solo → same dungeon, different start rooms.
- Party: create a party, join by code from the clone, Trio queue → one session, one start room.
- Late join: a second player registering within 180 s of the first joins the same dungeon; after the window a new one is opened.
- Portals: four escape portals rise one by one at 7:00, 10:00, 12:00 and 14:30 of the floor clock (pedestal + map mark, hold F, walk in).
- Descend: not testable now — the Tangled Catacombs are floor 1 and the only floor, no descend portals are placed (DD-036). The transfer code stays: health, charges and kit arrive on the next floor; teammates descending later land in the same session.

## Network
- high latency
- packet loss
- disconnect
- reconnect
- late join (180 s window, see Recipes)
- host fallback: the dungeon ends when the hosting player leaves

## Security
- duplication
- currency manipulation
- inventory injection
- movement manipulation
- damage manipulation
- extraction abuse

## Regression Checklist

### Before Playtest
- [ ] Build launches
- [ ] Login works
- [ ] Matchmaking works
- [ ] Spawn works
- [ ] Combat works
- [ ] Loot works
- [ ] Extraction works
- [ ] Death works
- [ ] Persistence works
- [ ] Post-raid works

### Multiplayer
- [ ] Team formation
- [ ] Player visibility
- [ ] Damage authority
- [ ] AI authority
- [ ] Inventory authority
- [ ] Disconnect handling
