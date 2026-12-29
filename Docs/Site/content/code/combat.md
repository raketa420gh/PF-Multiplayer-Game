# Бой

Весь бой — в `Assets/Game/Scripts/Battle`. Центр — `Core/CombatComponent.cs`: машина состояний, привязанная к тикам, одна и та же для игроков, мобов и ботов. Дизайн-правила (нет стамины, нет отмены удара, рипост после блока) — в [Бое](#/gameplay/combat), общие числа — в [Балансе боя](#/balance/combat), числа оружия — в [Оружии](#/catalog/weapons).

Коротко, как проходит удар:

1. `FighterComponent.FixedUpdateNetwork` вызывает `CombatComponent.Simulate(buttons, previous)` — на хосте и у владельца (предсказание).
2. Состояние = `State` + `StateTick`; время внутри состояния `StateTime = SecondsSince(StateTick) × TimeScale`. Все тайминги — секунды клипа из `WeaponConfig`; скорость действий масштабирует часы, а не конфиг.
3. В активной фазе хост трассирует **запечённую траекторию клинка** лучами с lag compensation.
4. По каждой цели за взмах собирается один `HitRequest` → `DamageReceiverComponent.ApplyHit`: блок, зона, модификаторы, здоровье.
5. Блок, жёсткий предмет или стена отправляют атакующего в `Deflected`; защитник уходит в `BlockImpact` (окно рипоста). Удар тяжелее блока (`BlockReaction.Heavy`) атакующего не отбивает.
6. Никаких RPC: результат уходит сетевыми полями и кольцом событий, вью проигрывают его в `Render`.

## Машина состояний

```diagram
Idle = Idle @ember
Equip = Equip | смена слота 1–4
Draw = Draw | натяжение лука
Reload = Reload | Recoil, Restock
Attack = Attack | Windup → Active | → Recovery @ember
Deflected = Deflected | клинок отбит
Stagger = Stagger | удар, стан
BlockRaise = BlockRaise
Block = Block | хитбокс блока
BlockImpact = BlockImpact | окно рипоста
Busy = Busy | каст, предмет, F

row: Equip, Idle, Draw, Reload
row: BlockRaise, Attack, Deflected, Stagger
row: Block, BlockImpact, Busy, .

Idle <-> Equip
Idle -> Draw : ЛКМ
Draw -> Reload
Idle -> Attack : ЛКМ
Idle -> BlockRaise : ПКМ
Attack -> Deflected
BlockRaise -> Block
Block -> BlockImpact
BlockImpact -> Attack : рипост
```

`CombatState` (`CombatComponent.cs`): Idle, Equip, Attack, Deflected, BlockRaise, Block, BlockImpact, Draw, Reload, Stagger, Busy, Recoil, Restock. Фаза атаки (`AttackPhase`: Windup / Active / Recovery) не хранится, а выводится из `StateTime` и полей `ActiveStart`, `ActiveEnd`, `Duration` текущей атаки. Каждый переход идёт через `SetState`, который сбрасывает `StateTick`, индекс атаки, флаги рипоста и очереди комбо.

| Переход | Условие (метод) |
|---|---|
| Idle → Attack | нажата атака, серия не на кулдауне (`SimulateIdle` → `StartAttack(0)`; мобы выбирают первый удар через `SetSeriesStart`) |
| Attack → Attack (комбо) | атака зажата внутри `[ComboWindowStart, ComboWindowEnd]` → `_comboQueued`; на `ActiveEnd + ChainDelay` стартует `StartAttack(AttackIndex + 1)` (`SimulateAttack`) |
| Attack → Idle | прошла `Duration`; после последнего удара серии — кулдаун `ComboCooldown` |
| Attack → BlockRaise | блок зажат: восстановление обрезается с `ActiveEnd + RecoveryTime × 0.5` |
| Attack → Deflected | удар заблокирован, цель жёсткая (`IsRigid`) или задета геометрия при `weapon.IsStoppedByWorld` (`ResolveTallies`); длина — `BlockedDuration` от блока, `DeflectDuration` от стены |
| BlockRaise → Block | прошло `Block.RaiseTime`; атака, нажатая раньше, ждёт в `_comboQueued` |
| Block → BlockImpact | принят удар в блок: `BlockConfig.GetReaction(impact)` → `Reaction` (Weak / Mid / Heavy), длина `GetReactionTime` (`IOwner.OnHitReceived`) |
| BlockImpact → Attack (рипост) | заново нажат `weapon.BlockButton`, `weapon.HasRiposte && !weapon.HasShield` → `StartRiposte`, данные из `WeaponConfig.Riposte` |
| любое → Stagger | пропущенный удар со `staggerDuration > 0`, но **не** во время своей атаки |
| Idle / Block → Equip | клавиша слота; `StartEquip`: убрать старое, затем достать новое за `GetEquipTime` |
| Idle → Busy | `StartBusy(duration, kind)` из слоя Dungeon; отказ во время Attack, Stagger, Busy |

Скорость (`TimeScale`): Attack, Draw — `stats.ActionSpeed × CombatConfig.BaseActionSpeed` (0,525: удар длится примерно вдвое дольше клипа); BlockRaise — ещё и `× _blockRaiseSpeed`; Equip, Reload, Restock — `stats.HandlingSpeed`; Busy — своя `_busySpeed`; BlockImpact — реальное время, клип подгоняется под реакцию (`BlockConfig.GetClipPace`).

Длины фаз удара можно растянуть (`MeleeAttackConfig.Stretch`): время состояния переводится во время клипа через `ToClipTime`, клип и трасса идут за ним. Следующий удар серии стартует через `ChainDelay` после активной фазы. Крутится вживую в [Workbench](#/pipelines/workbench).

Чего нет: отмены и финтов (взмах всегда доигрывается), хит-стопа, замедления от полученного урона. Парное оружие: кнопка блока запускает серию второй руки (`IsOffAttack`), блокировать таким набором нельзя.

## Удар: от ввода до фидбека

```sequence
c = Атакующий | клиент-владелец @cyan
h = Хост | state authority @ember
all = Все клиенты | Render @violet

c -> h : ввод: Primary
c : Simulate: Idle → Attack | (предсказано, клип уже играет)
h : Simulate: Idle → Attack, | фаза Active → Trace()
h : 5 лучей между прошлым и новым положением | клинка + 1 вдоль клинка, lag compensation
h : AddToTally по HitboxRoot → ResolveTallies | один HitRequest на цель за взмах
h : victim.ApplyHit: блок? → зона × | ModifyOutgoingHit → ModifyIncomingDamage | → Health.TakeDamage
h : атакующий: Deflected? | жертва: BlockImpact / Stagger
h --> all : State, StateTick, | _events, Health
all : FighterAnim: CrossFade по StateTick | HitFeedback → BattleFeedback: звук, искры
```

### Трассировка (`CombatComponent.Trace`, только state authority)

- Траектория клинка **запечена** в `MeleeAttackConfig`: `_traceBase` и `_traceTip` — точки основания и острия в пространстве корня, с шагом 60 Гц. Их снимает `BattleContentBuilder` (`TraceSampler`) с готового клипа, поэтому анимации собираются раньше контента.
- В мир точки переводит `FighterBodyComponent.UpperToWorld` (наклон по pitch, присед) — то есть траектория следует за прицелом.
- `CastRay` → `Runner.RaycastAllSorted` (`Battle/Common/BattleExtensions.cs`) — обёртка над `LagCompensation.RaycastAll` для `Object.InputAuthority`; у ботов и мобов без input authority запрос идёт по текущему тику. Опции `SubtickAccuracy | IncludePhysX`, маска `_hitMask` = слой Hitbox + Default.
- Попадание в PhysX-коллайдер без хитбокса — удар о мир: луч на этом кончается.
- Пропускаются: свой корень, корни, уже задетые этим взмахом (`_hitRoots`), промахи мимо круглого щита (`ZoneHitbox.IsInsideShape`).
- Зоны (`HitZone`: Torso, Head, Legs, Block): из нескольких лучей по одной цели берётся самая приоритетная зона (голова > торс > прочее). Множители — `HitZoneConfig.GetMultiplier`.

### Урон (`DamageReceiverComponent.ApplyHit(in HitRequest)`)

1. `BaseDamage` уже умножен на `ICombatStats.GetDamageMultiplier` (`CombatComponent.ScaleDamage`).
2. Блок действителен, если владелец `IsGuarding` (`BlockRaise` или `Block`). Лучи в недействительный блок считаются попаданиями в тело.
3. Результат «заблокировано» — только когда в тело не попал ни один луч: клинок, задевший и блок, и тело, наносит полный урон. Тик атаки делится на части по 5 см пути острия (`TraceStep`); блок, встреченный раньше тела, останавливает клинок (`Tally.IsStopped`).
4. `IHitModifier.ModifyOutgoingHit` атакующего (перки, баффы, «следующий удар»).
5. Урон = `BaseDamage × множитель зоны` (0 при блоке).
6. `IHitModifier.ModifyIncomingDamage` жертвы — здесь броня и сопротивления; `IgnoreArmor` — флаг, который модификатор обязан уважать сам.
7. `HealthComponent.TakeDamage`, запись `HitEventData` в кольцо `_events`.
8. `IOwner.OnHitReceived` (реакция боевой машины жертвы), события `OnHitTaken` и `OnHitDealt` — только на хосте.

Кто может быть целью: `CanBeHitBy` — жив и (команда 0, либо команды разные, либо оба в спарринге).

### Удар о мир

`_worldHitPoint / Normal / Surface / Count` — сетевые; поверхность определяет `WorldSurface.Of` (`FootstepSurfaceTag`, иначе ключевые слова в имени материала, по умолчанию камень). Объект с `IWorldHitReceiver` (ищется через `GetComponentInParent`) получает `OnWorldHit(weapon, isHandle)` — так ломаются двери (`DoorComponent`).

## Стрельба

- Лук: зажать → `Draw`; отпустить → `ReleaseDraw` (нужно `MinDrawTime`, сила — `Ranged.GetPower`); блок отменяет натяжение; после выстрела — `Reload`. Колчан: `_spentArrows`, пополнение клавишей R (`Restock`).
- Арбалет (`IsManualReload`): нажатие стреляет, если болт заряжен (`_loadedSlots`), затем `Recoil`; R — `Reload` → `LoadBolt`.
- `Shoot` собирает `ShotRequest`, даёт его изменить `IShotModifier.ModifyShot` (перки стрелка) и для каждого снаряда вызывает `ProjectileComponent.Fire`.
- `ProjectileComponent`: кольцо из 8 сетевых снарядов на стрелка, полёт аналитический; хост каждый тик бросает луч по отрезку пути → `ApplyHit` или `Explode` (сфера, спад урона). Вид — `ProjectileViewComponent` (8 визуалов в пуле, застрявшие стрелы).

## Данные оружия

`WeaponConfig` (`Battle/Config/WeaponConfig.cs`): `Kind`, `MainHand`, `AnimationPrefix`, `Attachments` (префабы с `WeaponVisual`), `Attacks[]` (`MeleeAttackConfig`: тайминги, окно комбо, урон, трассы), `Riposte`, `Block` (`RaiseTime`, `Stability`, ход в блоке и в реакции, длительности), `Ranged`, `Sounds`, `Impact` (блок, пропы, двери), `EquipTime`. Ассеты `Configs/Battle/*.asset` генерирует `BattleContentBuilder.BuildWeapons` из `DungeonWeaponLibrary`; порядок каталога (`CatalogOrder`) = индекс оружия в `CombatComponent._loadout`, им же пользуются мобы.

## Точки расширения

- **Новое оружие:** определение в `DungeonWeaponLibrary` (константа, `Create…`, запись в `CreateAll`, `CatalogOrder` — в конец, `s_force`, `s_chains`; одноручному — строка в `ShieldPairs`), вложение в словаре `attachments` (`BattleContentBuilder.BuildWeapons`), набор звуков в `CombatSoundBuilder`, предмет в `DungeonItemLibrary`. Состояния аниматора `<Prefix>_*` и хитбокс блока создаются билдерами. Полный порядок — [Контент подземелья → новое оружие](#/pipelines/dungeon-content).
- **Новая атака в серии:** `AttackDefinition` в библиотеке → клипы `<Prefix>_Attack{n}` и `_AttackLegs{n}` → пересборка контента (трассы). Звук взмаха знает только индексы 0–3 (`WeaponSoundConfig.GetSwing`).
- **Новая зона попадания:** `HitZone`, `HitZoneConfig.GetMultiplier`, `CombatComponent.GetPriority`, `HitFeedbackComponent.GetSurface`, новый `ZoneHitbox` под `HitboxRoot`.
- **Новый ломаемый или бьющийся предмет:** `HealthComponent` + `HitboxRoot` с хитбоксами + `DamageReceiverComponent` (`_isRigid` — клинок отскакивает); при желании `SetModifier(IHitModifier)` и `HitFeedbackComponent`. Геометрия без здоровья — `IWorldHitReceiver`.
- **Новый модификатор боя от класса:** сеттер в `CombatComponent` по образцу `SetGuardSteady` и вызов из `AdventurerComponent.FixedUpdateNetwork` (на каждом симулирующем пире).
- **Новое состояние:** значение в `CombatState` → ветка в `Simulate` → длительность в `SetState` → маппинг в `FighterAnimComponent.UpdateUpperBody` → `TimeScale`.

## Грабли

- Запечённая траектория обязана проходить через луч прицела в пике удара, иначе прицельные попадания не регистрируются. Билдер проверяет это (`CheckPeak`, допуск 1 см) и пишет ошибку — она видна в `RebuildVerify` как «logged errors».
- Правка позы или тайминга без пересборки контента оставляет старые трассы: клип машет одно, урон идёт по другому.
- Слоты оружия хранят индекс каталога **+ 1** (ноль — «пусто»). `SetSlotWeapon` с оружием, которого нет в каталоге, молча ставит запись 0.
- Кольца событий по 8: больше восьми попаданий по одной цели между двумя кадрами клиента или больше восьми живых снарядов стрелка — часть потеряется или перезапишется. Урон в событиях — `short`.
- Удар не обрывает чужой взмах и не замедляет: прервать атаку можно только блоком с отбитием или станом.
- Хитбокс блока активен в `BlockRaise` и `Block` и только у текущего оружия. Fusion берёт под один `HitboxRoot` не больше 31 хитбокса и молча отбрасывает остальные, поэтому оружие с одинаковым блоком (все связки с одним щитом) делит один хитбокс: `BattleContentBuilder.CreateBlockHitboxes`, сейчас 27; при переполнении билдер пишет ошибку.
- Меню `Tools/Game/Battle/Refit Guards` за секунды пересобирает хитбоксы блока у Fighter и Adventurer и числа блока и рипоста у всего оружия, без полного билда.
- Комментарий у `FighterComponent.OnDied` обещает вызов на хосте до обработки ввода — по коду событие поднимается только в `Render`.
- Команды (`DamageReceiverComponent.CanBeHitBy`): 0 — бьют все; одинаковая ненулевая команда — свои, урон не проходит, кроме спарринга. Искатель получает команду из `DungeonAdmission.TeamOf` (пати — id пати, одиночка — `-1 - PlayerId`), у мобов одна общая.
