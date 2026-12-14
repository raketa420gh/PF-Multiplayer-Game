# Персонаж игрока

Тело искателя — один сетевой префаб `Prefabs/Dungeon/Adventurer.prefab`: боец слоя `Battle` (его собирает `BattleContentBuilder.CreateFighter`) плюс компоненты слоя `Dungeon` (их добавляет `DungeonContentBuilder.BuildAdventurer`). Мобы собраны из того же бойца — см. [Мобы и ИИ](#/code/monsters). Что игрок *несёт между сценами* (профиль, кит, тайник) — это другой объект, `PlayerSessionComponent` ([Предметы и сохранение](#/code/items)).

## Из чего собран префаб

```diagram
fig = FighterComponent | фасад и драйвер тика @ember
move = FighterMoveComponent | CharacterController @ember
combat = CombatComponent | машина боя, слоты оружия @ember
recv = DamageReceiverComponent | HitboxRoot, Health @ember
adv = AdventurerComponent | класс, скиллы и заклинания, предмет в руке, взаимодействие, смерть @ember
inv = InventoryComponent | + InventoryActions @ember
fx = StatusEffectComponent @ember
stats = AdventurerStats | не компонент @gold
vis = AdventurerVisualComponent | ArmorDresser, CarriedGear @violet
anim = FighterAnimComponent | WeaponViewComponent @violet
cam = FighterCameraComponent | только у владельца @violet

row Battle: fig*3
row: move, combat, recv
row Dungeon: adv*3
row: inv, fx, stats
row Вид: vis, anim, cam

fig -> move : Simulate
fig -> combat : Simulate
combat -> recv
adv -> combat : ICombatStats, IShotModifier
adv -> recv : IHitModifier
adv -> inv
adv -> fx
adv -> stats
inv --> vis : Version
```

| Компонент | Файл | За что отвечает |
|---|---|---|
| `FighterComponent` | `Battle/Content/FighterComponent.cs` | Читает ввод, по порядку вызывает движение, хитбоксы и бой; флаги `SetRooted`, `SetSeat`, `SetInputBlocked`, `SetCrouchForced`; событие `OnSimulateInput` |
| `FighterMoveComponent` | `Battle/Core/FighterMoveComponent.cs` | Ходьба, прыжок, присед, рывок (`Dash`), импульс, падение, езда на платформах |
| `FighterBodyComponent` | `Battle/Core/FighterBodyComponent.cs` | Модель корпуса без аниматора: наклон по pitch, присед; двигает хитбоксы, даёт точку глаз и перевод «тело → мир» для трасс клинка |
| `CombatComponent` | `Battle/Core/CombatComponent.cs` | Машина состояний боя, 4 слота оружия, трассировка ударов, стрельба — [Бой](#/code/combat) |
| `DamageReceiverComponent` + `HealthComponent` | `Battle/Core/`, `GameObjects/Core/HealthComponent.cs` | Приём удара, блок, зоны, здоровье |
| `ProjectileComponent` | `Battle/Core/ProjectileComponent.cs` | Снаряды стрелка: сетевое кольцо из 8 штук |
| `AdventurerComponent` | `Dungeon/Content/AdventurerComponent.cs`, `.Perks.cs` | Всё поверх бойца: билд, способности, предметы пояса, взаимодействие, отдых, смерть, выход — [Классы, скиллы, эффекты](#/code/abilities) |
| `InventoryComponent`, `InventoryActionsComponent` | `Dungeon/Core/` | Сумка и экипировка, RPC-запросы игрока |
| `StatusEffectComponent` | `Dungeon/Core/StatusEffectComponent.cs` | Баффы и дебаффы |
| `AdventurerStats` | `Dungeon/Core/AdventurerStats.cs` | Обычный класс: сумма класса, вещей, перков и эффектов; реализует `ICombatStats` |
| Вид | `Battle/View/*`, `Dungeon/View/*` | `FighterAnimComponent`, `WeaponViewComponent`, `FighterCameraComponent`, `HitFeedbackComponent`, `ProjectileViewComponent`, `AdventurerVisualComponent`, `AdventurerSoundComponent`, `FootstepComponent`, `StatusEffectVisualComponent`, `SpellChargeComponent`, `TrackingViewComponent` |

Дочерние объекты: `Model` (Animator + `CharacterModelComponent` — модульная одежда, прячущая части тела), `Hitboxes` (`ZoneHitbox`: голова, грудь, живот, бёдра, голени) и по одному хитбоксу блока на каждое оружие каталога — на сокете руки или щита.

## Один тик

```sequence
c = Клиент-владелец | input authority @cyan
h = Хост | state authority @ember
all = Остальные клиенты | прокси @violet

c : BattleInputPolling.Update: копит кнопки | OnInput → PlayerInputData
c -> h : ввод тика
c : FighterComponent.FixedUpdateNetwork | предсказание: Move → Body → Combat
h : FighterComponent.FixedUpdateNetwork | 1. Move.Simulate  2. Body.UpdateHitboxes | 3. Combat.Simulate (+ Trace и урон)
h : 4. OnSimulateInput → AdventurerComponent | скиллы, заклинания, пояс, F, отдых
h : AdventurerComponent.FixedUpdateNetwork | смерть, ауры, рой, поиск в сундуке, падение
h --> c : [Networked]
h --> all : [Networked]
all : Render: анимация, оружие в руках, | одежда, звук, эффекты
```

- Ввод: `BattleInputPolling` (`Battle/System/`) опрашивает старый `UnityEngine.Input` в `Update` и **накапливает** нажатия до следующего `OnInput`, чтобы короткий клик не потерялся между тиками. Открытое меню (`SetUiOpen`) освобождает курсор, но оставляет ходьбу, прыжок и смену оружия.
- `PlayerInputData` (`System/Input/`): `MoveDirection`, `LookRotation` (x — pitch, y — yaw), `Buttons`. Значения `PlayerInputButtons` — **номера битов**, не маски (несмотря на `[Flags]`); свободны 22, 23 и всё после 24.
- `FighterComponent.TryGetInput`: у игрока — `GetInput` (без ввода в этом тике берётся прошлый взгляд и кнопки), у мобов и ботов — `IInputSource.GetInput()` и только на хосте.
- Скорость ходьбы в тике = `combat.MoveMultiplier × stats.MoveSpeedMultiplier`.
- Клиент предсказывает только слой `Battle`. `AdventurerComponent.OnSimulateInput` начинается с `if (!HasStateAuthority) return;` — каст и использование предметов игрок видит с задержкой сети.

## Движение

`FighterMoveComponent` работает поверх штатного `NetworkCharacterController` Fusion и `CharacterController` Unity; параметры — в `MovementConfig` (значения — [Передвижение](#/gameplay/movement)). Поворот корпуса (yaw) пишется прямо в transform, pitch хранится в `[Networked] Pitch`.

- Скорость (`GetSpeed`): базовый бег × ходьба (кнопка Sprint — это *ходьба*) × присед × движение назад или вбок × внешний множитель × вода (`IsWading`).
- Присед меняет высоту капсулы (`UpdateCollider`); прыжок запрещён в глубоком приседе; в воздухе присед поджимает ноги.
- `Dash(velocity, duration)`, `AddImpulse`, `Teleport`, `TakeFall()` (высота падения для урона) — этим пользуются способности.
- Платформы: `Ride()` прибавляет `IMovingPlatform.GetStep(Runner.Tick)` — шаг обязан быть чистой функцией тика, иначе предсказание разойдётся (`RoomLiftComponent`).

## Вид от первого лица и анимация

Отдельного рига рук нет: у всех, включая владельца, одна модель и один `Animator` (`Fighter.controller`). Владелец видит собственное тело с камерой в точке глаз; голова локального игрока масштабируется в ноль.

- `FighterCameraComponent` включён только при input authority; в `LateUpdate` ставит `BattleContext.Camera` в `Body.GetEyePosition`; толчок камеры — только при ударе в блок; на смерти — крен и падение.
- `FighterAnimComponent` (`Battle/View/FighterAnimComponent.cs`): слои Base (ноги), Upper, Hit и именные PickUp / OffArm / MainArm; параметры MoveX, MoveY, Crouch, Mirror, Flip, ActionSpeed.
- Имя состояния = `WeaponConfig.AnimationPrefix` + суффикс: `_Idle`, `_Attack{i}`, `_AttackLegs{i}`, `_AttackRiposte`, `_Block`, `_BlockImpact`, `_Deflect`, `_Draw`, `_Release`, `_Reload`, `_Equip`, `_Unequip`.
- Синхронизация с боем: `UpdateUpperBody` переводит `CombatState` в состояние аниматора и вызывает `CrossFadeInFixedTime(state, 0.1, UpperLayer, combat.StateTime)`; повторный запуск того же состояния ловится по смене `StateTick`. Скорость клипа = `combat.TimeScale`.
- `LateUpdate`: зеркалирование сокетов для левшей (`SocketMirror`), наклон позвоночника по pitch, реакция на удар, удержание таза и IK ног (`HoldUpperBody`). Руки владельца на экране неподвижны — отдачу видят только другие.

Как клипы появляются и правятся — [Анимации](#/pipelines/animation), [Видео → анимация](#/pipelines/video-to-anim).

## Оружие в руках и вещи на теле

| Что видно | Кто рисует | Откуда данные |
|---|---|---|
| Оружие и щит в руках | `WeaponViewComponent`: при спавне создаёт вложения **всех** оружий каталога в сокетах и включает нужные | `CombatComponent.WeaponIndex`, `OffWeaponIndex`, `IsWeaponOut` |
| След клинка, тетива, стрела, раскрытая книга | `WeaponVisual` на префабе оружия | фаза атаки, натяжение |
| Предмет пояса в руке (зелье, факел, бинт, шприц) | `HandItem`, модель из `ItemConfig.WorldModel`; дочерний `Grip` модели задаёт хват (z — к большому пальцу, y — к костяшкам), без него — посадка бутылки/плашмя | `AdventurerComponent.BeltSlot` |
| Броня и одежда | `AdventurerVisualComponent.Render` → `ArmorDresser.Apply(inventory)` при смене `Version`; жёсткие детали на костях, скиннутые наборы — через `CharacterModelComponent.Show` | `InventoryComponent` |
| Оружие за спиной, вещи на бёдрах | `CarriedGear.Apply(inventory, heldSet, heldBelt)` | `InventoryComponent`, `HeldWeaponSet` |
| Заряд заклинания в руке | `SpellChargeComponent` | `IsHoldingCast`, `CastCharge`, `ReadiedSpellConfig` |

Путь «вещь надета → оружие в бою»: `AdventurerComponent.RefreshStats` (хост) → `ApplyWeaponSlots` → `ResolveWeaponIndex` (`CombatComponent.FindCatalogIndex`) → `CombatComponent.SetSlotWeapon(slot, index, isPutAway, offIndex)`. Пустой набор — кулаки, один щит — «кулак со щитом». Из четырёх слотов `CombatComponent` искатель занимает два (`ApplyWeaponSlots`: наборы `Weapon1*` и `Weapon2*`, клавиши 1 и 2).

## Смерть

Что теряется и что остаётся — [Смерть и потери](#/gameplay/death). `AdventurerComponent.FixedUpdateNetwork` на хосте видит `Health.IsDead` → `Die()`: `SpawnCorpse` (сетевой `CorpseComponent` получает копию инвентаря и толчок последнего удара, инвентарь тела очищается) → `session.OnDied` → деспавн тела через 2,5 с. Рэгдолл (`RagdollComponent`) локальный и у каждого клиента падает по-своему; сервер разрешает обыскивать труп после задержки. Камера владельца следит за телом, пока `CorpseComponent.IsDeathCamActive`, и лишь потом `DungeonUiRoot` показывает экран итога.

Воскрешение (DD-037): `SpawnCorpse` кладёт в труп «Сердце души» (`ItemStack.Seed` = `PlayerId` павшего; взять может только союзник — `IOwner.CanTake`, `InventoryActionsComponent.IsLocked`). `ResurrectionAltarComponent.Complete` → `DungeonDirector.Revive(session, point, rotation, health)`: новый `AdventurerComponent` для той же сессии с пустым инвентарём, сессия `Dead` → `InDungeon`. Пока игрок мёртв и жив союзник, `SpectatorCameraView` ставит камеру за союзником. Правила — [Смерть и потери → Воскрешение](#/gameplay/death#воскрешение).

## Точки расширения

- **Новая кнопка:** бит в `PlayerInputButtons` → `Accumulate` в `BattleInputPolling.Update` → чтение в `CombatComponent.Simulate` (если это бой и должно предсказываться) или в `AdventurerComponent.OnSimulateInput` (всё остальное).
- **Новое действие с анимацией «руки заняты»:** константа `Busy*` в `AdventurerComponent`, клип в таблице `FighterAnimComponent` (`s_busy`), запуск через `CombatComponent.StartBusy(duration, kind)` + `PendingAction`.
- **Новый множитель скорости:** в `AdventurerStats` (`MoveSpeedMultiplier`) или `CombatComponent.MoveMultiplier` — не в `FighterMoveComponent`.
- **Новая часть тела или одежды:** `CharacterModelComponent` (части) и `ArmorDresser` / `ArmorPieceSetConfig`; подгонка жёстких деталей — инструмент `EquipmentFitView` в сцене `AnimationEditor`.
- **Замена модели персонажа:** `BattleCharacterBuilder`; точки глаз и оси хитбоксов заданы `BodyConfig` и не должны сдвинуться.

## Грабли

- Хитбоксы двигает не аниматор, а `FighterBodyComponent` по формуле (pitch и присед). Анимация, которая уводит корпус далеко от этой модели, даст промахи «сквозь тело».
- `HitboxRoot` раздаёт индексы хитбоксам при старте; включать и выключать хитбоксы блока раньше нельзя (`CombatComponent.UpdateBlockHitboxes` ждёт).
- `NetworkCharacterController` включает коллайдер перед каждым тиком — лежащее тело приходится убирать из физики заново каждый тик (`SetBodyActive`).
- `CharacterController` выводит скорость из смещения: подъём на ступеньку или выталкивание из чужой капсулы без поправки превращается в «запуск» вверх.
- `FighterComponent.OnDied` поднимается только в `Render` и никем не используется; смерть искателя — это `AdventurerComponent.Die` на хосте.
- Вложения всех оружий создаются на каждом бойце при спавне: новое оружие каталога удорожает спавн каждого тела и моба.
