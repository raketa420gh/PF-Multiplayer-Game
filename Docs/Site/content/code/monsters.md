# Мобы и ИИ

Моб — тот же боец слоя `Battle`, что и игрок: `FighterComponent`, `CombatComponent`, `WeaponConfig`, хитбоксы, урон. Отличие одно — ввод ему выдаёт не клиент, а `MonsterBrainComponent` на хосте. Поэтому моб бьёт теми же клипами и трассами, его удар можно блокировать и рипостить, а клиенты ИИ не исполняют вовсе. Дизайн — [PvE](#/world/pve), [Боссы](#/world/bosses).

## Как устроен моб

```diagram
nav = NavMesh.CalculatePath | углы пути → MoveDirection @muted
brain = MonsterBrainComponent | IInputSource, хост @ember
cfg = MonsterConfig | здоровье, скорости, | WeaponIndex, LootTable @gold
fig = FighterComponent | TryGetInput → GetInput() @ember
mon = MonsterComponent | ICombatStats, | IHitModifier, | сон, награда @ember
vis = MonsterVisualComponent | CreatureAnim, FoldedBody, | BoneBurst @violet
combat = CombatComponent | то же оружие и атаки, | что у игрока @ember

row: nav, brain, cfg
row: ., fig, mon
row: vis, combat, .

brain -> nav
cfg -> brain
brain -> fig : PlayerInputData
cfg -> mon
fig -> combat : Simulate
mon -> combat : статы, SetSlotWeapon
combat --> vis
```

| Класс | Файл | Роль |
|---|---|---|
| `MonsterComponent` | `Dungeon/Content/MonsterComponent.cs` | Статы (`ICombatStats`), броня и уязвимости (`IHitModifier`), команда мобов, сон и пробуждение, награда за убийство. Сетевое: `Floor`, `IsRewarded`, `IsAlerted`, `IsDormant`, `_riseTimer` |
| `MonsterBrainComponent` | `Dungeon/AI/MonsterBrainComponent.cs` | ИИ: выбор цели, путь, бой. Сетевого состояния нет — существует только на хосте |
| `MonsterConfig` | `Dungeon/Config/MonsterConfig.cs` | Все числа и флаги моба |
| `MonsterSpellComponent` | `Dungeon/Content/MonsterSpellComponent.cs` | Заклинание моба-кастера: фаза выводится из `Combat.State / BusyKind`, хост тикает магический `ApplyHit` |
| `StatueComponent`, `SpiderNestComponent` | `Dungeon/Content/` | Особые механики (ниже) |
| `MonsterVisualComponent`, `CreatureAnimComponent`, `FoldedBodyComponent`, `BoneBurstComponent`, `FlyingHeadVisualComponent`, `MonsterSpellVisualComponent` | `Dungeon/View/` | Вид; всё локально из реплицированного состояния |
| `MonsterSoundConfig` | `Dungeon/Config/MonsterSoundConfig.cs` | Голос, шаги, взмах, падение |

Ключевые места:

- `FighterComponent.TryGetInput` вызывает `IInputSource.GetInput()` **только при state authority** — клиенты моба не симулируют и не предсказывают, они интерполируют его состояние.
- `MonsterComponent.Spawned` на хосте ставит максимум здоровья и `Combat.SetSlotWeapon(0, _config.WeaponIndex)` — индекс в том же каталоге оружия, что у игроков (`DungeonWeaponLibrary.CatalogOrder`).
- Пока моб бьёт, множитель движения — 0 («ставит ноги», чтобы удар читался и от него можно было уйти); исключения — замах выпада и активная фаза тарана.
- Трассы запросов лагокомпенсации у моба идут по текущему тику сервера — у него нет input authority.

## Мозг

```diagram
Idle = Idle | Patrol при PatrolRadius
Chase = Chase | FollowPath, OpenDoorAhead @ember
Fight = Fight | FightMelee, FightRanged, | FightCharge, FightCast @ember
Return = Return | дома — полное лечение

row: Idle, Chase, Fight
row: ., Return, .

Idle -> Chase : цель
Chase <-> Fight : рядом
Chase -> Return : поводок
Return -> Idle
```

- **Цель (`FindTarget`)**: ближайший искатель в `AggroRange` с прямой видимостью (луч глаз → грудь). Пропускаются боты, мёртвые, невидимые и `IsLoadingIn`; присед режет дальность обнаружения, Taunt притягивает.
- **Потеря цели**: дальше `LeashRange` от дома или не видел дольше 6 с → `Return`; дома — полное лечение.
- **Путь (`FollowPath`)**: `NavMesh.CalculatePath` раз в 0,4 с, углы пути превращаются в `MoveDirection`. `NavMeshAgent` не используется — тело двигает тот же `FighterMoveComponent`. `OpenDoorAhead` открывает двери (`DoorComponent.ForceOpen`).
- **Ближний бой (`FightMelee`)**: `ReachesHead` по запечённым трассам решает, достаёт ли удар; длина серии — 1 при `PicksAttack`, полная у босса, иначе случайная; при `CanBlock` — блок-реакция с шансом 50 %.
- **Другие стили**: `FightRanged` (лук или арбалет с ручной перезарядкой), `FightCharge` + `Ram` (таран летающей головы), `FightCast` (кастер).
- **Сон**: `IsDormant` — хитбоксы выключены, скелет лежит кучей; `Wake()` — когда цель вошла в аггро или моба ударили; подъём 2 с. `FoldedBodyComponent` смешивает сложенную позу с анимацией.

`MonsterConfig`: `DisplayName`, `Tier`, `MaxHealth`, `DamageMultiplier`, `MoveSpeed`, `ActionSpeed`, `AggroRange`, `LeashRange`, `ArmorReduction`, `MagicReduction`, `WeaponIndex`, `Experience`, `LootTable`, флаги `IsRanged`, `CanBlock`, `PicksAttack`, `IsDirect`, `IsDormant`, `IsUndead`, `IsBoss`, а также `AttackPause`, `LungeImpulse`, `ChargeSpeed`, `HitSlow`, `PatrolRadius`, `Spell`, `Scale`, `BodyMaterial`, `Attachments`, `Voice`, `Sounds`.

## Особые мобы

| Моб | Что особенного |
|---|---|
| Живая статуя (`StatueComponent`, DD-032) | Хост ставит `IsWatched`, если на неё смотрят (конус 40°, дальность, прямая видимость); мозг в это время отдаёт пустой ввод, атака сбрасывается, клиенты замораживают аниматор |
| Костяное гнездо (`SpiderNestComponent`) | Горшок с «здоровьем-прочностью»; пока рядом (12 м) чужой боец, выпускает до 3 пауков; заклинание или ловушка разбивают сразу |
| Скелет-маг (`MonsterSpellComponent`, DD-034) | Каст и канал — это `Busy`-состояния боя, поэтому стан прерывает их как любое занятое действие |
| Летающая голова | `IsCharger`: таран `Ram`, свой вид `FlyingHeadVisualComponent` |
| Свёрнутые скелеты | `IsDormant` + `FoldedBodyComponent`: куча костей → подъём → обратно при смерти |

## Смерть и лут

Хост: `MonsterComponent.Reward()` — опыт и убийство уходят `LastAttacker`, встроенный `ContainerComponent` трупа (`_corpse`) наполняется из `config.LootTable` (нет контейнера — обыскивать нечего). Тело лежит до `ResetDungeon`. Вид смерти локальный: рэгдолл или `BoneBurstComponent` (`IsBursting`: все скелеты, кроме мага) — меш разлетается на куски, лежит и уходит в пол. Кости с лутом лежат, пока их не обыщут до конца.

`Battle/AI/BotBrainComponent.cs` — не моб, а спарринг-бот арены и хаба: тоже `IInputSource`, сетевой `Mode` (Passive / Block / Attack / Spar), без NavMesh.

## Как добавить моба

1. Определение `MonsterDef` в `Editor/Dungeon/DungeonContentBuilder.cs` (числа, оружие по имени из каталога, лут) → `BuildMonsterConfig` и `BuildMonster` соберут `Configs/Dungeon/Monsters/<Имя>.asset` и префаб: боец + `MonsterComponent` + `MonsterBrainComponent` + вид (`AddMonsterLogic`). Нестандартное тело — свой билдер по образцу `DungeonSpiderBuilder`, `BuildStatue`.
2. Оружие и атаки моба — запись в `DungeonWeaponLibrary` (в конец `CatalogOrder`) и клипы; у мобов свои файлы движений, например `SkeletonSwordMotions`.
3. Зарегистрировать: маркер комнаты — значение в `CatacombRoomBuilder.Mob` + ветка `MonsterPrefab` (маркер кита `Monster <Kind>`); в `DungeonSceneBuilder` — в `_monsters` директора (с весом: точки без своего префаба и список F2); моб, которого нет в `_monsters`, — **в `_testExtras`** — правило проекта: любой моб должен вызываться из списка F2 в Dungeon Test.
4. Звуки — `Audio/Dungeon/Monsters/<Kind>` и `CombatSoundBuilder`.
5. Пересборка: `Build Content` → `Build Combat Sounds` → `Build Scene`; затем таблица префабов Fusion и серверный билд. Пошагово — [Контент подземелья → как добавить монстра](#/pipelines/dungeon-content).

Новое поведение: флаг в `MonsterConfig` + ветка в `MonsterBrainComponent` (стиль боя — новый `Fight*`), особая механика — отдельный `NetworkBehaviour` рядом (как `StatueComponent`), который мозг опрашивает.

## Грабли

- У клиентов нет NavMesh и нет мозга: любая логика «моб решил» должна выражаться сетевым состоянием бойца или `MonsterComponent`, иначе клиент её не увидит.
- Таран нельзя прерывать сменой режима: чарджер «предан» своему рывку и не должен начинать погоню посреди атаки.
- Удары с футажа рассчитаны на голову прямо перед мобом: если целиться ниже, дуги уйдут под цель (`MonsterBrainComponent`, выбор высоты прицела).
- Спавн мобов в забеге целиком выключается флагом `DungeonConfig.IsMonstersEnabled` (сейчас false, ставит `DungeonContentBuilder.BuildSwarmStages`); Dungeon Test флаг не смотрит: там стоят мобы комнат из `_testRooms`, остальных зовут из F2.
- Мобы не спавнятся рядом с точками появления игроков, а `IsLoadingIn` делает вошедшего невидимым для них — иначе аггро случается, пока игрок смотрит на экран загрузки.
- Скорость и урон моба идут через тот же `ICombatStats`, что у игрока: `ActionSpeed` масштабирует часы состояний, а не длину клипов.
- Удар моба не сбивает каст игрока: `MonsterComponent.ModifyOutgoingHit` обнуляет `HitRequest.StaggerDuration`, если у жертвы `AdventurerComponent.Pending == PendingAction.Ability`. Сбивает каст только стаггер (состояние `Busy` пропадает → `CancelPending`), поэтому новый источник урона от моба должен передавать `Attacker` = приёмник моба.
- Новый моб не появится у клиентов без записи в таблице сетевых префабов и со старым серверным билдом.
