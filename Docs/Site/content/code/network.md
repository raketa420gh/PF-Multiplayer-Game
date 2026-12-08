# Сеть и сессии

Photon Fusion 2.1, режим клиент–сервер. Правила очередей, окна позднего входа и свойства сессий описаны в [Матчмейкинге и сессиях](#/multiplayer/matchmaking), требования к серверной авторитетности — в [Сетевых правилах](#/multiplayer/security); здесь — как это устроено в коде.

Главное в трёх строках:

- У каждой сцены свой `NetworkRunner`; его создаёт `BattleBootstrapper`, а *как* подключаться — решает `LaunchPlan`, оставленный предыдущей сценой.
- Подземелье — сессия одного этажа. Серверный код один и тот же для dedicated-сервера (`GameMode.Server`) и для игрока-хоста (`GameMode.Host`).
- Клиент шлёт только ввод и RPC-запросы. Состояние меняет state authority, остальные видят его через `[Networked]`.

## Кто запускает сессию

```diagram
prev = Предыдущая сцена | PartyService, FloorTransfer, | HubBoardView @cyan
nl = NetworkLaunch | Set(plan) / Take(scene) @gold
boot = BattleBootstrapper | Start(): AddComponent | <NetworkRunner>
plan = LaunchPlan | Start(runner, events, args) | Fail(runner, error)
t = DungeonTicket | клиент: найти или | поднять подземелье @cyan
s = ServerLaunch | dedicated: открыть | сессию в лобби @ember
p = PartyLaunch | хаб пати: | party-<код>
def = StartDefault | настройки сцены: | хаб Single

row: prev, nl, boot
row: ., plan, def
row: t, s, p

prev -> nl : Set
nl -> boot : Take
boot -> plan : есть план
boot -> def : плана нет
plan -- t
plan -- s
plan -- p
```

| Класс | Файл | Роль |
|---|---|---|
| `BattleBootstrapper` | `Battle/System/BattleBootstrapper.cs` | На `Start` создаёт раннер и `NetworkSceneManagerDefault`, берёт план `NetworkLaunch.Take(scene.name)`, вызывает `plan.Start` или стартует с полями сцены (`_gameMode`, `_sessionName`, `_playerCount`). При ошибке — `plan.Fail` |
| `NetworkLaunch` | `Dungeon/Network/NetworkLaunch.cs` | Передача плана между сценами. Без явного плана: dedicated-процесс в `DungeonScene` получает `ServerLaunch`, участник пати в `HubScene` — `PartyLaunch(false)` |
| `LaunchPlan` | `Dungeon/Network/LaunchPlan.cs` | База: `Scene`, `Start` (вернуть `null` или текст ошибки), `Fail` (по умолчанию — в хаб с `NetworkLaunch.Notice`) |
| `DungeonTicket` | `Dungeon/Network/DungeonTicket.cs` | Регистрация в очередь и поиск сессии; токен подключения 7 байт (режим, размер пати, id пати, этаж) |
| `ServerLaunch` | `Dungeon/Network/ServerLaunch.cs` | Dedicated-сервер: `GameMode.Server`, лобби `dungeons`, свойства сессии `mode / until / parties / floor` |
| `PartyLaunch` | `Dungeon/Network/PartyLaunch.cs` | Скрытая сессия хаба `party-<код>`, лобби `parties`, до 3 игроков |
| `GameServer` | `Dungeon/Network/GameServer.cs` | Роль процесса из аргументов (`-dedicatedServer -session -mode -floor -account`), константы лобби и вместимости; dedicated сам уходит в `DungeonScene` |
| `LocalServer` | `Dungeon/Network/LocalServer.cs` | Замена оркестратора в разработке: запускает `Builds/DedicatedServer/DungeonServer.exe` под одну сессию |
| `DungeonAdmission` | `Dungeon/Network/DungeonAdmission.cs` | Серверная сторона: команды по токенам, окно позднего входа, публикация свойств сессии, завершение сервера |
| `PartyService` | `Dungeon/Network/PartyService.cs` | Код пати локального игрока; `Create / Join / Leave / Depart` |
| `FloorTransfer` | `Dungeon/Network/FloorTransfer.cs` | Спуск на этаж ниже: что едет с искателем в новую сессию |

## Вход в подземелье по шагам

```sequence
c = Клиент | DungeonScene @cyan
l = Photon | лобби «dungeons» @muted
s = Сервер подземелья | DedicatedServer / Host @ember

c : хаб: session.RpcQueue → RpcDepart | PartyService.Depart: NetworkLaunch.Set(DungeonTicket) | SceneTravel.Load(DungeonScene)
c : BattleBootstrapper.Start | NetworkLaunch.Take → DungeonTicket.Start
c -> l : JoinSessionLobby
l --> c : сессии: mode, floor, | until, parties
c : лидер: FindOpen — самая полная открытая | нет → LocalServer.TryLaunch(name) | нет билда → сам Host
c -> s : StartGame(Client, token)
s : DungeonAdmission.OnPlayerJoined | команда из токена, окно входа 180 с
s : DungeonDirector.OnPlayerJoined | Spawn: MatchComponent, PlayerSession
s --> c : PlayerSessionComponent
c : Spawned: StashService → | RpcSetProfile, RpcSetBuild, RpcLoad(кит, тайник)
c -> s : RPC
s : DungeonDirector.Update: HasLoadedKit → | SpawnAdventurer (первый: Generate, Populate)
s --> c : Adventurer, Match.Seed
c : CatacombGenerator.Generate(Seed) | DungeonUiRoot: Loading → HUD
```

Детали, которые легко упустить:

- Участник пати не ищет сам: он ждёт (до 90 с), пока в списке появится сессия с его id пати в свойстве `parties`, — её туда вписывает `DungeonAdmission`, когда зашёл лидер.
- Хост-фолбэк: `LocalServer.TryLaunch` возвращает `false`, если билда нет или он **устарел** (в редакторе: старше сцен билда, `Assembly-CSharp.dll` или любого префаба в `Assets/Game/Prefabs/Dungeon`). Тогда `DungeonTicket.Host` поднимает сессию на клиенте — тот же `DungeonDirector`, но с локальным игроком.
- Хост читает свой билет не из раннера, а из `NetworkLaunch.LocalToken` (`DungeonAdmission.OnPlayerJoined`).
- Сессия полна или закрылась (`GameIsFull` / `GameClosed`) → `DungeonTicket.Fail` повторяет поиск до 3 раз, потом хаб с сообщением.
- Простаивающий сервер (`mode = Any`, `floor = 0`) берёт очередь и этаж первого вошедшего.

## Authority: кто что считает

| Что | Где считается | Как видят остальные |
|---|---|---|
| Ввод | клиент: `BattleInputPolling` копит кнопки в `Update`, отдаёт в `NetworkEvents.OnInput` | — |
| Движение, взгляд, машина боя (`FighterMoveComponent`, `CombatComponent`) | state authority **и** input authority (предсказание Fusion) | `[Networked]` + интерполяция |
| Попадания и урон (`CombatComponent.Trace`, `DamageReceiverComponent.ApplyHit`) | только state authority, лучи с lag compensation по `InputAuthority` атакующего | кольцо событий `_events`, здоровье |
| Снаряды (`ProjectileComponent`) | state authority | кольцо из 8 снарядов, полёт по формуле |
| Скиллы, заклинания, перки, отдых, поиск в сундуке (`AdventurerComponent`) | только state authority (`OnSimulateInput` выходит без `HasStateAuthority`) | `[Networked]` + косметические RPC |
| Инвентарь | state authority; клиент просит через `InventoryActionsComponent` | `[Networked]` массивы, счётчик `Version` |
| Статус-эффекты | state authority | `[Networked]` массив на 16 |
| ИИ мобов | state authority: `MonsterBrainComponent.GetInput` | состояние бойца моба |
| Этаж: генерация, спавн, часы, рой, порталы | сервер: `DungeonDirector`, `MatchComponent` | `Match.Seed`, тики старта; раскладку комнат каждый клиент строит сам |
| Сохранение кита, тайника, профиля | **клиент** (`StashService`, `PlayerPrefs`) | заливается на сервер при спавне сессии |

Симуляция идёт на стандартных настройках `NetworkProjectConfig` (ничего не переопределено); трассы клинка и клипы анимаций рассчитаны на сетку 60 Гц (`WeaponConfig._traceSampleRate`, `BattleAnimationBuilder.FrameRate`). Lag compensation включён, буфер хитбоксов 200 мс.

## Приёмы репликации

Проект использует пять приёмов, и новый код должен выбирать из них:

1. **`[Networked]` + сравнение в `Render()`.** Вью помнит прошлое значение и реагирует на смену: `PlayerSessionComponent._renderedState`, `InventoryComponent.Version` → `OnChanged`, `InteractableSoundComponent`, `AdventurerSoundComponent`. `ChangeDetector` Fusion в проекте не используется.
2. **Поза как функция тика.** Сохраняется тик начала (`StateTick`, `_openingEndTick`, `_pullTick`, `_liftTick`), а положение считается из `Runner.Tick` на каждом пире. Так двери, мосты, лифты и клипы атак совпадают у всех, включая коллайдеры.
3. **Кольцевой буфер событий.** `DamageReceiverComponent._events[8]` + `_eventCount`, `ProjectileComponent._projectiles[8]` + `_fireCount`, `CombatComponent._worldHitCount`: хост пишет, `Render` проигрывает новое. В слое `Battle` нет ни одного RPC.
4. **RPC «прошу»: InputAuthority → StateAuthority.** Все действия игрока вне тика ввода: инвентарь, билд, торговля, очередь, выбор заклинания. Сервер перепроверяет условия и молча игнорирует недопустимое.
5. **RPC «покажи»: StateAuthority → All.** Только косметика одноразовых эффектов: `RpcCast`, `RpcImpact`, `RpcBolt`, `RpcFlash`, `RpcBurst`, `RpcBeam`, `RpcItemSound`, `AbilityZoneComponent.RpcStrike`. Опоздавший клиент их не увидит — состояние через них не передаётся.

## Все RPC

| Компонент | InputAuthority → StateAuthority | StateAuthority → All |
|---|---|---|
| `PlayerSessionComponent` | `RpcSetProfile`, `RpcSetBuild`, `RpcArrive`, `RpcSetHubArrival` (загрузка при спавне); `RpcSelectClass`, `RpcSelectSubclass`, `RpcSelectSkill`, `RpcTogglePerk`, `RpcToggleSpell`, `RpcPlaceSpell` (билд, только в `Lobby`); `RpcBuy`, `RpcSell`, `RpcSellEquipped`; `RpcQueue`; `RpcResetKit`, `RpcMaxLevel`, `RpcSpawnTestMonster` (dev) | `RpcDepart` — всем в пати ехать в подземелье |
| `InventoryActionsComponent` | `RpcMove`, `RpcSplit`, `RpcSort`, `RpcEquip`, `RpcUnequip`, `RpcSwapEquipment`, `RpcLoot`, `RpcTakeAll`, `RpcStoreAll`, `RpcDrop`, `RpcDropEquipment`, `RpcUse`, `RpcLoad` | — |
| `AdventurerComponent` | `RpcReadySpell`, `RpcShapeshift`, `RpcCloseContainer` | `RpcCast`, `RpcImpact`, `RpcItemSound`, `RpcBolt`, `RpcFlash`, `RpcBurst`, `RpcBeam` |
| `AbilityZoneComponent` | — | `RpcStrike` |

## Спуск на этаж ниже и конец забега

```sequence
s1 = Сервер этажа N @ember
c = Клиент @cyan
s2 = Сервер этажа N+1 @ember

s1 : PortalComponent: Pass → adventurer.Descend | session.OnDescended: кит ← инвентарь, | State = Descending, NextFloor, заряды
s1 --> c : State = Descending
c : Render: SaveLocal (кит в PlayerPrefs) | FloorTransfer.Descend(Carry) | NetworkLaunch.Set(DungeonTicket.Deeper)
c -> s2 : новая сессия, token.floor = N+1
c -> s2 : RpcArrive(Carry), RpcLoad(кит)
s2 : SpawnAdventurer: Arrive(carry) | здоровье, заряды, убийства, опыт
```

Смерть и выход устроены так же, только без новой сессии: `OnDied` чистит кит и ставит `State = Dead`, `OnExtracted` копирует инвентарь в кит и ставит `Extracted`; клиент в `Render` видит, что `State != InDungeon`, и сохраняет. `DungeonUiRoot` показывает `ResultView`, кнопка возврата ведёт в хаб.

## Точки расширения

- **Новый способ подключения** (например, матч по приглашению): наследник `LaunchPlan` → `NetworkLaunch.Set(plan)` перед `SceneTravel.Load`. Умолчания для сцены без плана — в `NetworkLaunch.Take`.
- **Новое свойство сессии:** константа в `GameServer`, запись в `ServerLaunch.Properties`, публикация в `DungeonAdmission.Publish`, чтение в `DungeonTicket.FindOpen`.
- **Новые данные в билете:** `DungeonTicket.Token / Read` и `TokenSize`; сервер читает их в `DungeonAdmission.OnPlayerJoined`.
- **Новая очередь:** значение в `QueueMode`, `GameServer.Capacity / Title`, пункт в книге спусков `HubBoardView`.
- **Новый сетевой префаб:** `NetworkObject` на корне и перестройка таблицы префабов Fusion (`Tools/Fusion/Rebuild Prefab Table`; из билдеров её вызывает только путь Apply Mockups). Серверный билд после этого устарел.

## Грабли

- **Устаревший серверный билд** — самая частая причина «сервер не поднялся, играю хостом»: любое изменение кода, сцены или префаба подземелья делает его старым. Пересборка: `Tools/Game/Network/Build Dedicated Server`. Признак несовпадения — ошибка Fusion «Behaviour count mismatch».
- **Сервер верит клиенту** в профиле, ките, тайнике и переносе между этажами: `RpcLoad` проверяет только существование id и тип слота. Античита нет ([Безопасность](#/multiplayer/security)).
- **В забеге кит не сохраняется** — только при смене `State`. Клиент, вышедший посреди забега, остаётся с тем китом, с которым вошёл.
- **Поля-модификаторы `CombatComponent` не сетевые** (`_isBlockSuppressed`, `_blockRaiseSpeed`, `_isGuardUnbreakable`, статы): `AdventurerComponent` выставляет их в `FixedUpdateNetwork` на каждом пире, где объект симулируется. Новый такой флаг должен выставляться так же, иначе предсказание клиента разойдётся с хостом.
- **Хаб вне пати — `GameMode.Single`:** код хаба выполняется как state authority, сетевые ошибки там не проявятся. Проверять сеть — в пати или в подземелье ([Тестирование](#/pipelines/testing)).
- **Dedicated в редакторе** определяется по клону ParrelSync с аргументом, содержащим `server` (`GameServer`), там же `test / trio / solo` выбирают очередь.
- **Хост ушёл — сессия умерла:** `DungeonDirector.OnShutdown` возвращает клиентов в хаб с китом, с которым они вошли. Host migration не используется.
