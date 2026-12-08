# Структура и сцены

Unity 6 (6000.5), Photon Fusion 2.1, весь игровой код — в `Assets/Game/Scripts`, без asmdef: рантайм собирается в `Assembly-CSharp`, папка `Editor` — в `Assembly-CSharp-Editor`. Около 310 файлов `.cs`, из них 87 — в `Editor`.

## Папки и слои

```text
Assets/Game/Scripts/
├── Battle/              namespace Game.Scripts.Battle — боец вообще, без подземелья
│   ├── Config/          ScriptableObject: WeaponConfig, MovementConfig, BodyConfig, HitZoneConfig, WeaponSoundConfig
│   ├── Core/            симуляция: CombatComponent, DamageReceiverComponent, FighterMoveComponent, ProjectileComponent
│   ├── Content/         FighterComponent — фасад префаба и драйвер тика
│   ├── System/          сцена: BattleBootstrapper, BattleContext, BattleInputPolling
│   ├── View/            вид: FighterAnimComponent, камера, оружие в руках, фидбек, редактор анимаций
│   ├── AI/              BotBrainComponent — бот для спарринга
│   └── Common/          расширения, WorldSurface, SocketMirror
├── Dungeon/             namespace Game.Scripts.Dungeon — всё про игру-экстракшен
│   ├── Config/          ClassConfig, AbilityConfig, ItemConfig*, MonsterConfig, LootTableConfig, DungeonConfig, формулы
│   ├── Core/            InventoryComponent, StatusEffectComponent, AdventurerStats, MatchComponent, InteractableComponent
│   ├── Content/         сетевые объекты мира: AdventurerComponent, PlayerSessionComponent, мобы, двери, порталы, ловушки
│   ├── System/          DungeonDirector, HubDirector, CatacombGenerator, DungeonContext, SceneTravel, StashService
│   ├── Network/         запуск сессий: LaunchPlan и наследники, GameServer, DungeonAdmission, PartyService, FloorTransfer
│   ├── AI/              MonsterBrainComponent
│   └── View/            HUD, инвентарь, карта, визуал тел, VFX, звук
├── Common/              DisplayableView, настройки мыши и громкости, FpsCounter
├── System/Input/        PlayerInputData, PlayerInputButtons — сетевой ввод (общий для всего)
├── GameObjects/, Player/, System/*.cs   первый прототип на Fusion (SampleScene); из него живы HealthComponent и ввод
└── Editor/{Battle,Dungeon}/             билдеры контента, меню Tools/Game/*, RebuildVerify
```

Суффиксы папок означают одно и то же в обоих слоях:

| Папка | Что кладём | Сеть |
|---|---|---|
| `Config` | `ScriptableObject` с данными, чистые формулы | нет |
| `Core` | Симуляция, переиспользуемая разными объектами | `NetworkBehaviour`, логика в `FixedUpdateNetwork` |
| `Content` | Конкретные объекты мира (один префаб — один главный компонент) | `NetworkBehaviour` |
| `System` | Объекты сцены и статические сервисы | обычные `MonoBehaviour` / `static` |
| `View` | Всё, что только показывает или звучит | читает `[Networked]` в `Render()`, состояния не меняет |
| `Network` | Как и куда подключаться | без `NetworkBehaviour`, работает до старта раннера |

Зависимость слоёв односторонняя по смыслу: `Dungeon` знает `Battle`, `Battle` о `Dungeon` — нет (исключения — три файла с `using Game.Scripts.Dungeon`: `BattleBootstrapper` берёт `LaunchPlan` из `Dungeon/Network`, `WorldSurface` и `ProjectileViewComponent`). Подключение идёт через интерфейсы, объявленные в `Battle`:

| Интерфейс (где объявлен) | Кто реализует | Зачем |
|---|---|---|
| `ICombatStats` (`CombatComponent.cs`) | `AdventurerStats`, `MonsterComponent` | множитель урона, скорость действий, скорость ходьбы |
| `DamageReceiverComponent.IHitModifier` | `AdventurerComponent`, `MonsterComponent`, `SpiderNestComponent`, `TrainingDummyComponent` | бонусы атакующего и броня жертвы |
| `DamageReceiverComponent.IOwner` | `CombatComponent` | активный блок, реакция на попадание |
| `CombatComponent.IShotModifier` | `AdventurerComponent` | выстрел: перки, патроны, перезарядка |
| `FighterComponent.IInputSource` | `MonsterBrainComponent`, `BotBrainComponent` | ввод вместо игрока |
| `HitFeedbackComponent.IBodySource` | `AdventurerComponent` | по чему звучит удар (ткань, кожа, латы) |
| `IWorldHitReceiver`, `IMovingPlatform` (`Battle/Core`) | `DoorComponent`, `RoomLiftComponent` | удар по геометрии, езда на платформе |

## Сцены и переходы

```diagram
cs = CharacterSelectScene | CharacterSelectUiRoot | сети нет
hub = HubScene | HubDirector, HubUiRoot | сессия «Hub» (Single) | или party-<код>
dun = DungeonScene | DungeonDirector, | DungeonAdmission | сессия dungeon-<id>

row: cs, hub, dun

cs -> hub : Enter
hub -> dun : Start
dun -> hub : итог
```

Порядок в Build Settings: `CharacterSelectScene`, `HubScene`, `SampleScene` (прототип), `DungeonScene`. `AnimationEditor.unity` — инструмент, в билд не входит ([Animation Test Scene](#/pipelines/anim-test-scene)).

| Сцена | Что в ней работает | Сессия Fusion |
|---|---|---|
| `CharacterSelectScene` | `CharacterSelectUiRoot`: слоты аккаунта из `StashService`, создание персонажа, `SceneTravel.Load(HubScene)` | нет |
| `HubScene` | `[System]`: `NetworkEvents`, `BattleBootstrapper`, `BattleInputPolling`, `BattleContext`, `HubDirector`, `DungeonContext`; `[UI]` с `HubUiRoot`; `HubBlockout.prefab` | по умолчанию `GameMode.Single`, сессия «Hub» на 1 игрока; в пати — `party-<код>`, `AutoHostOrClient`, до 3 |
| `DungeonScene` | то же ядро `[System]` + `DungeonAdmission`, `DungeonDirector`; `[Dungeon]/Floor1` с `CatacombGenerator`; `[UI]` с `DungeonUiRoot` | `dungeon-<id>`: dedicated-сервер (`GameMode.Server`) + клиенты, либо игрок-хост |

Переход всегда один и тот же — `SceneTravel.Load(runner, scene, title)` (`Dungeon/System/SceneTravel.cs`): гасит текущий раннер (`runner.Shutdown`), возвращает его объект в уходящую сцену, грузит новую, шлёт прогресс в `SceneTravel.OnProgress` для `LoadingView`. Новая сцена поднимает свой раннер в `BattleBootstrapper.Start`. Спуск на этаж ниже — тоже «`DungeonScene` → `DungeonScene`» с новой сессией (`FloorTransfer.Descend`).

Сцены тоже сгенерированы: `DungeonSceneBuilder`, `HubSceneBuilder`, `CharacterSelectSceneBuilder` ([Генерация контента](#/code/editor)). Ручные правки в сцене пропадут при следующей пересборке.

## Что переживает смену сцены

Сетевые объекты умирают вместе с сессией. Между сценами состояние несут только статические классы и `PlayerPrefs`:

| Носитель | Что хранит | Кто читает |
|---|---|---|
| `StashService` (`PlayerPrefs`) | слот персонажа, кит, тайник, уровень, класс, билд | `PlayerSessionComponent.Spawned` на клиенте-владельце → RPC на хост |
| `NetworkLaunch` | `LaunchPlan` следующей сцены, `Notice` (сообщение хабу об ошибке), `LocalToken`, `Arrival` (где появиться в хабе) | `BattleBootstrapper`, `HubUiRoot`, `PlayerSessionComponent` |
| `PartyService` | код пати (0 — нет пати) | `NetworkLaunch.Take`, `HubBoardView` |
| `FloorTransfer` | `Carry`: этаж, здоровье, заряды, убийства и опыт забега | `PlayerSessionComponent.Spawned` → `RpcArrive` |
| `DungeonTicket.s_current` | очередь и пати последнего билета | `DungeonTicket.Deeper` при спуске |
| `GameServer` | роль процесса (dedicated или клиент), аргументы командной строки, префикс аккаунта | все |

## Зависимости: сервис-локаторы вместо DI

Zenject в проекте не подключён — в коде нет ни одного инсталлера и ни одного `[Inject]`. Правило из `CLAUDE.md` про инъекцию через метод действует на случай, когда DI появится. Сейчас зависимости приходят тремя путями:

1. **Сериализованные ссылки.** Основной способ. Их проставляют билдеры по имени поля: `BattleEditorUtility.Set(serializedObject, "_field", value)` — опечатка в имени роняет сборку, а переименование поля требует поправить билдер.
2. **Сервис-локаторы сцены** — для сетевых префабов, которым нужны объекты сцены:
   - `BattleContext.Instance` (`Battle/System/BattleContext.cs`): `Camera`, `Input` (`BattleInputPolling`), `Feedback` (`BattleFeedback`), `LocalFighter` + событие `OnLocalFighterChanged`.
   - `DungeonContext.Instance` (`Dungeon/System/DungeonContext.cs`): `Battle`, `Items` (`ItemDatabase`), `Classes`, `Config`, `Director`, `Catacombs`, `Match`, `LocalSession`, `LocalAdventurer` + события `OnLocalSessionChanged`, `OnLocalAdventurerChanged`.
   - `DungeonAudioComponent.Instance`, `AbilityVfxConfig.Instance` — звук и материалы эффектов.
3. **Статические реестры** живых объектов: `FighterComponent.All`, `DamageReceiverComponent.All`, `CampfireComponent` (список горящих костров). Поиск по сцене (`FindObjectsOfType` и родня) запрещён.

Локальный игрок регистрирует себя сам: `PlayerSessionComponent.Spawned` → `DungeonContext.SetLocalSession`, `AdventurerComponent.Spawned` → `SetLocalAdventurer` (оба — только при `HasInputAuthority`). UI подписан на события контекста и ничего не ищет.

## Точки расширения

- **Новый сервис сцены:** поле + свойство в `DungeonContext` (или `BattleContext`), проставить в `DungeonSceneBuilder` и `HubSceneBuilder` через `BattleEditorUtility.Set`, пересобрать сцены.
- **Новая сцена с сетью:** билдер по образцу `HubSceneBuilder` (ядро `[System]` + свой директор), константа в `SceneTravel`, при особом способе подключения — свой `LaunchPlan` ([Сеть и сессии](#/code/network)), добавить сцену в Build Settings (это делает билдер).
- **Новый слой данных между сценами:** статический класс рядом с `FloorTransfer` + отправка на хост по RPC из `PlayerSessionComponent.Spawned`. Помни, что это данные клиента.

## Грабли

- `DungeonContext.Instance` и `BattleContext.Instance` — это объекты сцены: в `Awake` чужих компонентов и на dedicated-сервере до загрузки `DungeonScene` их ещё нет. Сетевой код проверяет `Instance != null`.
- Статические носители не сбрасываются сами. `NetworkLaunch.Take` и `FloorTransfer.Take` забирают значение один раз; забытый `PartyService.Code` означает, что следующий заход в хаб пойдёт в сессию пати.
- В редакторе статика переживает Play Mode только при выключенном Domain Reload; `GameServer` читает аргументы в статическом конструкторе — роль процесса не меняется до перезапуска.
- Код прототипа (`GameObjects/`, `Player/`, `System/FusionBootstraper.cs`) выглядит как альтернативная архитектура, но игрой не используется, кроме `HealthComponent` и структур ввода. Новое туда не добавлять.
