# Рантайм подземелья

Одна сессия Fusion — один этаж. Сервером этажа управляет `DungeonDirector` (обычный `MonoBehaviour` в сцене, логика только при `runner.IsServer`), общее сетевое состояние держит `MatchComponent`. Раскладку комнат каждый пир строит сам из общего зерна; по сети ходят только двери, сундуки, ловушки, механизмы и мобы. Дизайн и числа — [Дизайн карты](#/world/map), [Эвакуация](#/world/extraction), [Ловушки и секреты](#/world/traps), DD-011; сборка комнат — [Макеты → комнаты](#/pipelines/mockups).

## Жизнь этажа на сервере

```sequence
s = Сервер | DungeonDirector @ember
m = MatchComponent | [Networked] @gold
c = Каждый клиент @cyan

s : OnPlayerJoined: Spawn(Match), Spawn(PlayerSession)
s : Update: сессия в Lobby и HasLoadedKit → | SpawnAdventurer
== первый искатель на этаже ==
s -> m : SetSeed(seed, isTest)
s : CatacombGenerator.Generate → BakeNavMesh | Populate: двери, сундуки, ловушки, мобы
s -> m : StartMatch → Begin
m --> c : Seed, StartTick
c : CatacombGenerator.Update: Seed изменился → | Generate локально
== забег ==
s : UpdateRunning: порталы по времени
c : часы, рой, порталы на карте — | функции StartTick и DungeonConfig
s : никого InDungeon → Match.Finish, | затем ResetDungeon
```

| Класс | Файл | Роль |
|---|---|---|
| `DungeonDirector` | `Dungeon/System/DungeonDirector.cs` | Спавн сессий и искателей, генерация и заселение этажа, порталы, конец и сброс забега, тестовые мобы |
| `MatchComponent` | `Dungeon/Core/MatchComponent.cs` | `State` (Waiting / Running / Finished), `StartTick`, `Round`, `Seed`, `IsTest`, центры и радиусы роя по этажам |
| `DungeonConfig` | `Dungeon/Config/DungeonConfig.cs` | Длительность, стадии роя, времена порталов, уровни и опыт |
| `CatacombGenerator` | `Dungeon/System/CatacombGenerator.cs` | Раскладка и сборка комнат, NavMesh, карта |
| `DungeonAdmission` | `Dungeon/Network/DungeonAdmission.cs` | Этаж и очередь сессии, команды — [Сеть и сессии](#/code/network) |
| `DungeonContext` | `Dungeon/System/DungeonContext.cs` | Доступ к `Match`, `Director`, `Catacombs` из сетевых объектов и UI |

Порядок в `DungeonDirector`:

1. `OnPlayerJoined` — спавнит `MatchComponent` (один раз) и `PlayerSessionComponent` игрока. `MatchComponent.Spawned` регистрируется в `DungeonContext.SetMatch` на каждом пире.
2. `Update` — для каждой сессии в `Lobby` с загруженным китом вызывает `SpawnAdventurer`.
3. `SpawnAdventurer` для первого искателя на незаселённом этаже: `_seed = Environment.TickCount`, закрыть порталы, `Match.SetSeed(_seed | 1, isTest)` (ноль генератор игнорирует), `Generate`, `BakeNavMesh`, `Populate`, затем `StartMatch`. Потом — точка спавна команды, `Runner.Spawn(_adventurerPrefab, …)` с `Setup`, копией кита и `Arrive(carry)` при спуске сверху.
4. `Populate` (`System.Random(_seed + floorIndex)`): двери на каждом проёме между комнатами, по маркерам комнат — сундуки (`ContainerComponent.Fill`), «ловушки как есть» (всё, что стоит на маркере Trap: ловушки, лампы, механизмы, гнёзда), мобы (префаб маркера или взвешенный выбор из `_monsters`), босс. Мобов `SpawnMonster` ставит при `DungeonConfig.IsMonstersEnabled` (сейчас false — в забеге мобов нет) либо в Dungeon Test (там все маркеры комнат, без броска `_monsterSpawnChance`), босса — только в забеге; слот босса `_bossPrefab` в сцене пуст.
5. `StartMatch` → `Match.Begin`: тик старта, центр и радиус этажа, финальная точка роя.
6. `UpdateRunning`: порталы спуска и выхода по времени из `DungeonConfig` (выходной портал может переехать в случайную точку NavMesh).
7. Конец: прошло больше 5 с и ни одной сессии в `InDungeon` → `Match.Finish`; через `_resetDelay` (или сразу при следующем входящем) `ResetDungeon` деспавнит всё из `_spawned` и возвращает `Waiting`.

Точки появления: команда = `DungeonAdmission.TeamOf(player)`; `CollectSpawnSpots` резервирует «дома» (комнаты с маркерами Start рядом с ключевой комнатой), один дом на команду, участники занимают его точки по очереди. Мобы не спавнятся ближе `_spawnSafety` к точкам появления, а только что вошедший искатель помечен `IsLoadingIn` — мобы его не видят.

## Что сетевое, а что локальное

```diagram
seed = MatchComponent.Seed | [Networked] @gold
gen = CatacombGenerator | Lay(seed) → Generate
rooms = Комнаты, стены, столбы | Instantiate у каждого, | не сетевые @cyan
nav = NavMesh | BakeNavMesh, | только на хосте @ember
mark = Маркеры комнат | Monster, Container, | Trap, Start @gold
view = Карта, туман, куллинг | MapView, MapFogView, | CatacombCullingView @violet
pop = DungeonDirector.Populate | Runner.Spawn по маркерам @ember
net = Двери, сундуки, ловушки, | лампы, механизмы, мобы | NetworkObject @ember

row: seed, gen, rooms
row: nav, mark, view
row: ., pop, net

seed -> gen
gen -> rooms
gen -> nav
rooms -> mark
rooms -> view
mark -> pop
pop -> net
```

## Генератор катакомб

`CatacombGenerator` стоит в сцене на объекте этажа; `Generate(seed, isTest)` уничтожает прошлый `[Generated]`, раскладывает и инстанцирует комнаты, склеивает статику (`StaticBatchingUtility.Combine`), рисует карту, собирает проёмы и увеличивает `Version`.

- **Раскладка (`Lay`)**: сетка `_grid × _grid` клеток с шагом `_pitch`; ключевая комната — в центральной клетке (длинная занимает и соседнюю). От неё — остовное дерево обходом в глубину: каждый проход открывает один из двух проёмов стороны, с вероятностью `_loops` — оба; плюс случайные проёмы для петель. Комнаты выбирает `PickKind` — взвешенно и без повторов, пока пул не исчерпан; угловые клетки берут комнаты с `IsCorner`.
- **Стыковка — по соглашению, а не по сокетам**: комната = одна клетка, на каждой стороне два проёма на `±_doorOffset` от середины. Стены между клетками ставит сам генератор (`_sides[маска проёмов]`): сторона толщиной `_sideThickness` (2,4 м) заполняет зазор между модулями, открытый проём в ней — коридор-перемычка с дверью посередине (DD-045); столбы — на узлы сетки. `_pitch` = модуль 34,2 + зазор 1,8 = 36 м.
- **Детерминизм**: единственный источник случайности — `System.Random(seed)`; результат одинаков у всех пиров, пока у них одинаков порядок `_kinds` в сцене (ещё одна причина держать серверный билд свежим).
- **Клиент**: `CatacombGenerator.Update` видит, что `match.Seed` отличается от своего, и строит этаж локально.
- **NavMesh**: только на хосте и только в рантайме — `BakeNavMesh` собирает коллайдеры слоя Default под генератором; объекты с именами `Wall*`, `Ceiling*`, `Catacomb*` помечаются непроходимыми, кроме пола `Floor` коридоров-перемычек внутри сторон (и сторон ключевой комнаты `Wall Doorways`). У клиентов NavMesh нет.
- **Тест**: `LayTest` раскладывает `_testRooms` рядами по три.
- **Свет**: `RoomLightmapComponent.Awake` добавляет лайтмапы префаба в `LightmapSettings` (общие для экземпляров комнаты; в batch mode пропускается). `CatacombLampComponent` — сетевой «горит / потух», свет гаснет дальше 40 м от зрителя. Слои света — `DungeonLightLayers` (DD-027).

### Что нужно генератору от комнаты

Префаб с `CatacombRoomComponent` (`Title`, `IsCorner`, читаемая текстура `Map`), размером в одну клетку, с проёмами на своих местах на каждой стороне (угловой — только север и восток), без внешних стен и столбов; маркеры `CatacombMarkerComponent` (Monster, Container, Trap, Start); коллайдеры пола на слое Default; имена `Wall*` / `Ceiling*` у того, по чему нельзя ходить; свои «Wall Upper» выше 6 м (между модулями зазор, общих стен нет). Комнату надо добавить в `_kinds` (это делает `DungeonMapBuilder.SetRoomPool`) и, для теста, в `_testRooms`. Проверка проходимости — `Tools/Game/Dungeon/Catacombs/Check Rooms`.

## Интерактив и механизмы

Контракт — `InteractableComponent` (`Dungeon/Core/InteractableComponent.cs`): `Prompt`, `HoldTime`, `IsAvailable`, `IsMagical`, `IsRooting`, `BusyKind`; `abstract Complete(AdventurerComponent)`, виртуальные `Begin` и `Cancel`. Вызывает только хост: `AdventurerComponent.OnSimulateInput` → `TryInteract` (длительность = `HoldTime / скорость взаимодействия`, `Combat.StartBusy`) → `Complete` по завершении. Клиент лишь подсвечивает цель (`FindInteractable`, `InteractOutline`).

| Объект | Сетевое состояние | Поведение |
|---|---|---|
| `DoorComponent` | `IsOpen`, `IsLocked`, тик конца открытия, направление, `_damage` | Створка вращается вокруг своей грани со стороны открывания (`_hingeDepth` = половина толщины), чтобы не входить в косяк. Удержание F открывает; запертая требует порог Dexterity или отмычку; мобы открывают сами (`ForceOpen`); ломается ударами: `IWorldHitReceiver.OnWorldHit` копит `max(0, weapon.Impact − _resistance)` до `_endurance` |
| `ContainerComponent` | `IsOpen` + инвентарь | См. [Предметы → лут и контейнеры](#/code/items#лут-и-контейнеры) |
| `PortalComponent` | `IsActive`, `IsOpened`, `Passes` | Выход: постамент поднимается по `Activate`, открывается удержанием; спуск: открывается сам. Хост в `FixedUpdateNetwork` пропускает живых искателей в зоне → `adventurer.Extract()` / `Descend()` |
| `TrapComponent` (не `Interactable`) | `IsArmed`, `TriggerTick`, владелец, кулдаун | Шипы, маятник, чеснок, вентиль: хост делает `OverlapBox` → `ApplyHit` с `DamageTag.Trap` |
| `LeverComponent`, `RoomLeverComponent`, `BridgeLeverComponent` | `IsPulled` / — / `_pullTick` | Отпирает дверь или обезвреживает ловушку; шаг механизма комнаты; мост как функция тика |
| `RoomMechanismComponent` | `_openTick`, `_progress`, `_liftTick`… | Плиты открываются от любого рычага, по порядку или набором; ошибка сбрасывает и может уронить моба; лифт — `RoomLiftComponent : IMovingPlatform` |
| `RoomPlateComponent`, `CollapsingFloorComponent` | `_isDown` / `_triggerTick` | Нажимная плита; пол, который трясётся, падает и отрастает |
| `ShrineComponent`, `CampfireComponent` | — | Бафф святилища; костёр для отдыха |
| `ResurrectionAltarComponent` | `Revivals`, `_channelEndTick` | Алтарь воскрешения (DD-037): доступность зависит от подошедшего (`CanUse(adventurer)` — сердце союзника в сумке и здоровье больше цены); `Complete` снимает сердце и цену, зовёт `DungeonDirector.Revive`. Расставляет `DungeonDirector.SpawnAltars` |

Звук интерактива — `InteractableSoundComponent`: смотрит на сетевое состояние в `Render` и играет нужное на каждом пире.

## Порталы, рой, конец забега

- Проход через портал: `AdventurerComponent.Extract / Descend` → `PlayerSessionComponent.OnExtracted / OnDescended` (кит ← инвентарь, смена `State`), тело деспавнится через 1,5 с. Дальше — [Сеть → спуск и конец забега](#/code/network#спуск-на-этаж-ниже-и-конец-забега).
- Рой — не объект, а формула: `MatchComponent.GetSafeRadius`, `GetSwarmCenter`, `GetSwarmDamage` считают из `StartTick` этажа и `DungeonConfig.SwarmStages` на любом пире. Урон наносит хост в `AdventurerComponent.SimulateSwarm`; когда время вышло (`IsTimeUp`) — `Health.Kill()`.
- Вид роя — `SwarmWallView` (кольцо в мире) и `SwarmZoneGraphic` (на карте).

## Карта, туман, куллинг

Рисуется всё локально; по сети ходит только украденная разведка (см. ниже):

- `MapView` (клавиша M) и `MinimapView` рисуют `catacombs.Map`, подписи модулей `GetTitle(i)`, активные порталы из `Director.Floors`.
- `MapFogView` (DD-035) — альфа-маска 256 px: открывается в радиусе 12 м вокруг локального искателя, сбрасывается при смене этажа или `Version` раскладки; не сохраняется и не делится с командой.
- Кража карты (DD-038): сервер ведёт для каждого искателя `MapChart` — маску 64×64 клетки по 4 м, не `[Networked]`; при смерти маска уходит в `CorpseComponent`. `InventoryActionsComponent.RpcStealMap` (или `Take all`) сливает маску трупа в маску вора и шлёт ему адресный RPC кусками по 128 байт; клиент штампует круги в `MapFogView`. Строка уведомления — `NoticeView` / `DungeonContext.Notify`.
- `CatacombCullingView` выключает рендеры, свет и частицы комнат дальше одной клетки (по Чебышёву) от игрока; `FloorVisibilityView` показывает только свой этаж и его атмосферу.

## Dungeon Test и хаб

- **Dungeon Test** — очередь `QueueMode.Test`: `Match.IsTest`, этаж из `_testRooms` со всеми мобами, расставленными в этих комнатах (кроме тех, что ближе `_spawnSafety` = 18 м к точкам старта; `PlayerSpawns` и `Arrivals` этажа в тесте не считаются), тестовые сундуки. F2 открывает `DungeonTestView` со списком `Director.TestMonsters` (`_monsters` + `_testExtras` + `_bossPrefab`, сейчас пустой); кнопка → `PlayerSessionComponent.RpcSpawnTestMonster` → `DungeonDirector.SpawnTestMonster`. Рецепты — [Тестирование](#/pipelines/testing).
- **Хаб** — `HubDirector` (`Dungeon/System/HubDirector.cs`): спавнит сессии и тренировочные манекены, держит каждому жителю неубиваемое тело (пересоздаёт при смене билда), в фехтовальном зале включает спарринг, ставит прибывших по `session.HubArrival`. Станции — `HubStationComponent`, обычные объекты сцены, их читает `HubUiRoot`. Сборка хаба из макета — [Макеты → комнаты](#/pipelines/mockups).

## Точки расширения

- **Интерактив:** наследник `InteractableComponent`, состояние в `[Networked]`, вид и звук в `Render`, коллайдер на слое из `AdventurerComponent._interactMask`; в комнату ставится маркером Trap с префабом.
- **Ловушка:** значение в `TrapKind` + ветка в `TrapComponent.FixedUpdateNetwork`, либо свой `NetworkBehaviour`, который зовёт `DamageReceiverComponent.ApplyHit` с `DamageTag.Trap`.
- **Механизм комнаты:** собирается из макета `RoomMechanismBuilder` в сетевой префаб `Mech<Комната>`; новые типы шагов — `RoomMechanismComponent.Press`.
- **Правило портала:** `PortalKind` и `PortalComponent.Activate / IsAvailable / Pass`; расписание — `DungeonDirector.UpdateRunning` + `DungeonConfig`; последствия — `AdventurerComponent.Extract / Descend` → `PlayerSessionComponent`.
- **Стадии роя, длительность:** `DungeonConfig` (ассет генерирует `DungeonContentBuilder`).
- **Новый тип маркера:** `CatacombMarkerComponent.Kind`, сбор в `CatacombRoomComponent`, обработка в `DungeonDirector.Populate`, расстановка — в `CatacombRoomBuilder`.

## Грабли

- Комнаты на клиенте и сервере собираются независимо: расхождение префабов комнат или порядка `_kinds` даёт «невидимые стены» и мобов в стенах — не ошибку. Лечится пересборкой серверного билда.
- Сетевые объекты этажа позиционируются по позам маркеров **сгенерированной** раскладки — их нельзя класть в префаб комнаты как `NetworkObject`.
- Позы дверей, мостов и лифтов — функции сетевых тиков, чтобы коллайдеры совпадали у всех в каждом тике; анимация через `Update` или твины сломает предсказание движения.
- Открытая створка не мешает телу, но остаётся препятствием для клинков и стрел; у сломанной двери поздно зашедший клиент видит уже пустой проём.
- Статическая склейка: над «статическими частями» комнаты не должно быть ничего сетевого, физического, анимированного или мерцающего — иначе оно склеится и перестанет двигаться.
- Карта, миникарта и туман считают, что этаж центрирован в начале координат мира.
- Пауки из гнезда и мобы, упавшие из механизма, не входят в `_spawned` директора — за их удаление отвечает породивший объект.
- Выбор «дома» команды использует `UnityEngine.Random` без зерна — на сервере это безопасно, но не воспроизводимо по `Seed`.
- Комната с `RoomLightmapComponent` без своего запекания в сцене: сцена без собственного бейка принимает лайтмапы за directional — компонент принудительно ставит режим NonDirectional.

## См. также

- Воскрешение и предмет-карта игрока добавляются в код в эти же дни — после слияния дополнить эту страницу.
