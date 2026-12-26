# Классы, скиллы, эффекты

Классы, перки, скиллы и заклинания — это **данные** (`ClassConfig`, `AbilityConfig`), а поведение — `switch` по перечислениям в `AdventurerComponent`. Скриптов-на-способность и полиморфизма нет: новая способность — это либо новые числа для существующего `AbilityKind`, либо новая ветка в одном методе. Правила системы классов — [Классы: правила системы](#/gameplay/classes), уровни и слоты — [Прогрессия](#/gameplay/progression), формулы статов — [Атрибуты](#/gameplay/attributes), каталог — [Классы, перки и скиллы](#/catalog/classes).

## От библиотеки до тела

```diagram
lib = DungeonClassLibrary | ClassDef, AbilityDef, | PerkDef @green
cls = ClassConfig | Skills[], Spells[], | Perks[], Subclasses[] @gold
ab = AbilityConfig | Kind + числа @gold
ses = PlayerSessionComponent | SkillA/B, PerkMask, | SpellLayout, Subclass @ember
perk = Perk(PerkEffect) | сумма по PerkMask @ember
adv = AdventurerComponent | _abilities: 2 скилла + | все заклинания класса @ember
apply = ApplyAbility | switch (ability.Kind) @ember
stats = AdventurerStats | Recalculate @gold
fx = StatusEffectComponent | 16 слотов @ember

row Данные: lib, cls, ab
row Билд: ., ses, .
row Тело: perk, adv, apply
row: stats, ., fx

lib -> cls
cls -> ab
cls -> ses : индексы
ses -> adv : Setup
adv -> perk
adv -> apply
perk -> stats
apply -> fx : Add
fx -> stats
```

| Класс | Файл | Роль |
|---|---|---|
| `DungeonClassLibrary` | `Editor/Dungeon/DungeonClassLibrary.cs` | Источник истины: `CreateClasses()` возвращает `ClassDef` со скиллами, заклинаниями, перками, подклассами |
| `ClassConfig` | `Dungeon/Config/ClassConfig.cs` | Ассет класса: `Id`, базовые атрибуты, `Skills`, `Spells`, `Perks` (`PerkDefinition`), `Subclasses`, стартовый кит, разрешённое оружие, фокус каста; здесь же перечисление `PerkEffect` и правила уровней |
| `AbilityConfig` | `Dungeon/Config/AbilityConfig.cs` | Один тип на скилл и заклинание: `Kind` (`AbilityKind`), `IsSpell`, заряды или кулдаун, `CastTime`, `Channel`, `Magnitude / Duration / Radius / Range`, `Effect` и `SecondEffect`, тип урона, поля снаряда и зоны, цена, флаги, `Vfx`, звуки, иконка |
| `PlayerSessionComponent` | `Dungeon/Content/PlayerSessionComponent.cs` | Билд игрока: `SkillA`, `SkillB` (индексы в `Skills`), `PerkMask` (биты по `Perks`), `SpellLayout` (два колеса по 5 слотов, 5 бит на слот), `Subclass`, `SubclassMask`; правится RPC только в `Lobby` |
| `AdventurerComponent` | `Dungeon/Content/AdventurerComponent.cs`, `.Perks.cs` | Копия билда при спавне, кулдауны и заряды, каст, применение, хуки перков |
| `AdventurerStats` | `Dungeon/Core/AdventurerStats.cs` | Единственное место, где складываются класс, вещи, перки и эффекты |
| `StatusEffectComponent` | `Dungeon/Core/StatusEffectComponent.cs` | Сетевой массив эффектов, тики урона и лечения |
| `AbilityZoneComponent` | `Dungeon/Content/AbilityZoneComponent.cs` | Сетевая зона на земле (огонь, лечение, дым…), бьёт «от имени» владельца |
| `AbilityVfx`, `AbilityVfxConfig` | `Dungeon/View/AbilityVfx.cs`, `Dungeon/Config/AbilityVfxConfig.cs` | Статический конструктор частиц: `Cast`, `Burst`, `Zone`, `Beam`, `Projectile`, `Status`… Не сетевой |

Правила уровней — таблицы `s_perkSlotLevels`, `s_skillSlotLevels`, `s_subclassLevels` в `ClassConfig` (значения — в [Прогрессии](#/gameplay/progression#unlocks)). Принадлежность подклассу — число на записи (`AbilityConfig.Subclass`, `PerkDefinition.Subclass`; −1 — общее).

Билд фиксируется при спавне тела: `DungeonDirector.SpawnAdventurer` → `AdventurerComponent.Setup(classId, session, floor, team)` копирует `SkillA/B`, `PerkMask`, `Subclass`, `SpellLayout`; `Spawned` строит `_abilities` (`BuildAbilityList`: сначала выбранные скиллы, затем все заклинания класса). **Индекс способности в рантайме — позиция в этом списке**, а не слот и не id.

## Каст заклинания

```sequence
c = Клиент-владелец @cyan
h = Хост | state authority @ember
all = Все клиенты | Render @violet

c : SpellWheelDriver: Q / E зажата → колесо, | курсор вошёл в сектор
c -> h : RpcReadySpell(index)
h : ReadiedSpell = index
c -> h : ввод: Secondary зажата
h : TryCastReadiedSpell: фокус, кулдаун, заряд | StartBusy(BusyCast), _isHoldingCast
h --> all : Pending, BusyKind
all : SpellChargeComponent: заряд в руке или | на навершии посоха, звук стихии, клип каста
c -> h : ввод: Secondary отпущена
h : FinishCast: StartBusy(BusyRelease) | с посохом — ждёт WeaponConfig.CastEmit / ActionSpeed, | без него — сразу
h : ApplySpell → ApplyAbility | switch (Kind): снаряд / зона / эффект… | списать заряд или запустить кулдаун
h --> all : RpcCast, RpcImpact
all : AbilityVfx + звук
```

- Каст готов через `CastTime / SpellCastSpeed`; отпустить раньше — отмена без траты; Silence или F прерывают.
- **Выпуск с посохом не мгновенный.** У оружия с `WeaponConfig.CastEmit > 0` (Magic Staff) `FinishCast` запускает клип выпуска (`CastReleaseTime / ActionSpeed`, `BusyRelease`), а заклинание применяется в `SimulatePending` через `CastEmit / ActionSpeed` — когда навершие ложится на цель. `Pending` всё это время остаётся `Ability`: стаггер до вылета срывает каст без траты заряда; F выпуск не отменяет. Полоса каста стоит полной до вылета (`IsReleasingCast`).
- **Откуда летит.** `HandPoint` — навершие посоха в момент вылета (`WeaponConfig.CastMuzzle`, снимается билдером с клипа `<Prefix>CastReleaseFp` на `CastEmit`), без посоха — рука. Снаряд (`FireSpell`) выходит из навершия и сводится на точку под прицелом (`AimReceiver`, не ближе `MuzzleClearance`).
- Нужен фокус (`HasFocus`): посох или книга, инструмент либо пустые руки — зависит от `ClassConfig.Focus` (перечисление `CastFocus`; сейчас у всех классов `Magic`). Пока заклинание наготове, блок подавлен (`SetBlockSuppressed`).
- **Скилл (Q / E)** проще: `OnSimulateInput` → `TryUseAbility(i)` — кулдаун, заряды, `CanAfford` (Silence, здоровье, ресурс подкласса), `RequiresShield`; затем `StartBusy(AbilityTime / speed, BusyAbility)` и эффект в момент `AbilityPeak` (`SimulatePending` → `ApplyAbility`). Канальные скиллы (`Channel > 0`) держат игрока на месте.
- Любое действие с длительностью — одна схема: `PendingAction` (Ability, Consumable, Interact, Utility, Shapeshift, Throw) + `CombatComponent.StartBusy` + `_pendingCompleteTick`. Отмена — `CancelPending`.

### Диспетчер: `ApplyAbility`

`AdventurerComponent.ApplyAbility(index, …)` — единственная точка входа: тратит ресурс подкласса, шлёт `RpcCast`, выполняет `switch (ability.Kind)`, потом списывает заряд или запускает `_cooldowns[index]`. Ветки зовут помощников того же файла: лечение, аура, очищение, `FireSpell` (снаряд через `combat.Projectiles.Fire(..., ability: index)`), цепная молния, удар, `Blink`, `AreaDamage`, `Push`, `SpawnZone` (`AbilityZoneComponent`), `SpawnObject` (`ability.SpawnPrefab`, например капкан). Попадание снаряда возвращается в `OnProjectileHit` / `OnProjectileImpact`.

Заряды заклинаний восстанавливает отдых сидя (`IsResting`): `SimulateSpellRecovery` копит долю следующего заряда в `_recovery[i]`; у костра (`CampfireComponent.IsWarming`) — в 4 раза быстрее (`FireRestBoost`). Скиллы с флагом Campfire возвращаются только у костра.

## Стихии заклинаний

Стихия заклинания — его `AbilityConfig.Vfx` (`VfxStyle`). От неё зависят и эффекты, и звуки: все огненные звучат и выглядят одним набором, электрические — другим, ледяные — третьим.

| Что | Где |
|---|---|
| Набор звуков | `SpellElementConfig` (`Configs/Dungeon/Elements/<Стихия>.asset`): `Start` (начало каста), `Loop` (удержание), `Release` (вылет), `Impact` (попадание), по нескольку дублей |
| Исходники | `Audio/Dungeon/Elements/<Стихия>/Start_NN.wav`, `Loop_01.wav`, `Release_NN.wav`, `Impact_NN.wav`; собраны скиллом `dad-sound-alike` из CC0-записей по событиям DaD (`recipes/element_*.json`) |
| Привязка | `DungeonContentBuilder.SpellElement(def.Vfx)` → `AbilityConfig._element` у заклинаний. Наборы есть у Fire, Lightning, Frost, Arcane, Holy, Dark; Heal и Light берут Holy, Blood / Poison / Smoke — Dark; у остальных (`Nature`, `Alchemy`, `Shout`, `Physical`) набора нет — остаются свои `<Имя>_cast/_impact.wav` |
| Вылет и попадание | `AbilityConfig.CastSound` / `ImpactSound` отдают случайный дубль стихии, если она задана |
| Начало и удержание | `SpellChargeComponent` (на всех клиентах по сетевому состоянию каста): `Start` разово, `Loop` — свой `AudioSource`, затухает за 0.15 с |
| Эффект заряда | с посохом — `AbilityVfx.FocusCharge(style, tip, color)` на навершии: огонь — языки, искры и дым вверх; молния — треск искр и вспышки; лёд — морозный пар вниз и кристаллы; тьма / кровь / яд / дым — стягивающиеся клубы; остальные — свечение и мошки внутрь. Кристалл светится цветом заклинания; при вылете — `AbilityVfx.Burst` на навершии. Без посоха — прежний шар в пальцах |

Новая стихия со своими звуками: папка `Audio/Dungeon/Elements/<VfxStyle>` с дублями → `Build Classes`. Новый вид заряда — ветка в `AbilityVfx.FocusCharge`.

## Перки

`PerkMask` — биты по `ClassConfig.Perks`. Перк — это либо `StatModifier` (уходит в `AdventurerStats.Recalculate`), либо значение `PerkEffect`. `RefreshStats` суммирует активные эффекты в `_perks[]` (`ClassConfig.SumPerkEffects`), а код спрашивает `Perk(PerkEffect.X)` в нужном хуке:

| Хук (`AdventurerComponent.Perks.cs`, если не указано иное) | Кто вызывает | Что там живёт |
|---|---|---|
| `ModifyOutgoingHit` | `DamageReceiverComponent.ApplyHit` жертвы — для атакующего | условные бонусы урона, пробитие брони, «следующий удар» (`SpendWeaponBuffs`) |
| `ModifyIncomingDamage` | `ApplyHit` — для жертвы | броня и сопротивления (`Stats.ModifyIncomingDamage`), уязвимости, плоское снижение, щит `Absorb` |
| `OnHitDealt` → `OnWeaponHit`, `OnDamageDealt`, `OnKill` (`AdventurerComponent.cs`) | событие `Receiver.OnHitDealt` | чары оружия, вампиризм, ресурс подкласса, метки, эффекты за убийство |
| `OnHitTaken` | событие `Receiver.OnHitTaken` | ответ на удар в блок, толчок, ярость |
| `OnProjectileHit` (`AdventurerComponent.cs`) | `ProjectileComponent.OnReceiverHit` | бонус в голову, ресурс стрелка, кража жизни |
| `ModifyShot` (`AdventurerComponent.cs`) | `CombatComponent.Shoot` | залп, прицельный выстрел |
| `ApplyEffectTo` | любой дебафф, который накладывает искатель | усиление и продление эффектов |
| `HealTarget` | все лечения | бонус лечения |
| `ZoneHit` | зоны и ловушки владельца | чтобы перки владельца считались и там |
| `SimulatePerkAuras` | `FixedUpdateNetwork` хоста, раз в 0,5 с | ауры союзникам в 6 м |
| `IOwner.CanEquip` (`AdventurerComponent.cs`) | инвентарь | «любое оружие», «латы» |

## Статы

`AdventurerStats.Recalculate(class, inventory, …)` складывает: базовые атрибуты класса (Strength, Vitality, Spirit, Knowledge, Agility, Dexterity) → модификаторы и аффиксы надетых вещей (оружие и предметы пояса — только пока в руках) → стат-перки → статус-эффекты → форму оборотня. Производные считают кривые `DungeonFormulas`: здоровье, сила урона по типам, скорость каста, скорость действий (из Dexterity), скорость ходьбы, броня и магическое сопротивление.

Пересчёт ленивый: `IsStatsChanged` сравнивает версию инвентаря, слот пояса, набор в руках, подпись эффектов (`_effects.GetSignature()`), ресурс и форму. `RefreshStats` идёт на **каждом пире** (в `FixedUpdateNetwork` и `Render`), поэтому `Stats` и `Perk()` валидны и у прокси; на хосте он ещё ставит максимум здоровья и слоты оружия. В бой статы попадают через `ICombatStats` (`_fighter.SetStats(_stats)`).

## Статус-эффекты

`StatusEffectComponent`: `[Networked] NetworkArray<StatusEffect>` на 16 слотов, запись — `{Kind, Magnitude, Remaining, Duration}`; `StatusEffectKind` — байтовое перечисление.

- `Add`: длительность × `IResistance.GetDurationScale` (0 — иммунитет); **эффект того же вида перезаписывается** — стаков и правила «оставить сильнейший» нет; свободных слотов нет — затирается слот 0.
- Тикают только три семейства: HealOverTime, Burn / Poison (величина — урон за всю длительность), Drain. Тиковый урон идёт сразу в `HealthComponent.TakeDamage`, мимо брони и хуков.
- Остальные виды — просто флаги, которые читают `AdventurerStats.Recalculate`, хуки ударов и `CombatComponent` (`Has(kind)`).
- `OnExpired` — только при естественном истечении; смерть чистит всё.
- Вид: `StatusEffectVisualComponent` следит за `GetSignature` и строит эффект через `AbilityVfx.Status(kind)`; иконки HUD — `DungeonHudView.UpdateEffects`.
- Мобы пользуются тем же компонентом; `StatusDamage` (`Dungeon/Core/StatusDamage.cs`) — общие множители «получает больше» и «наносит больше».

## Точки расширения

- **Перк:** запись `Perk(...)` или `Stats(...)` в `Perks` нужного класса в `DungeonClassLibrary`. Новое поведение — значение в `PerkEffect` (перед `Count`) и чтение `Perk(PerkEffect.X)` в подходящем хуке из таблицы. Затем `Tools/Game/Dungeon/Build Content`.
- **Скилл:** `AbilityDef` в `Skills` класса (`Subclass = n` — только подклассу). Хватает существующего `AbilityKind` — больше ничего; новый вид: значение в `AbilityKind`, ветка в `ApplyAbility`, `Targeting` в `AbilityConfig`, символ иконки в `DungeonAbilityIconBuilder.SymbolFor`.
- **Заклинание:** то же с `IsSpell = true` в `Spells`; `Charges ≥ 99` — работает от кулдауна. Звуки и вид каста даёт стихия (`Vfx`, см. «Стихии заклинаний»); у стихии без набора звуки ищутся по имени: `<Имя>_cast.wav`, `<Имя>_impact.wav`.
- **Статус-эффект:** значение в конец `StatusEffectKind`; потребление там, где он должен действовать (`Recalculate`, хук удара или `Tick`); `IsHarmful` и `Cleanse`, если это дебафф; вид в `AbilityVfx.BuildStatus`; иконка в таблице `DungeonUiBuilder`.
- **Класс или подкласс:** `ClassDef` с уникальным `Id` в `CreateClasses`; ассет появится в `Configs/Dungeon/Classes`. Префабы `Adventurer` и `PlayerSession` и `DungeonContext` получают массив классов от билдера — нужна пересборка контента и сцен.

## Грабли

- **Всё сохранённое — индексы.** `PerkMask` — биты по позиции, `SkillA/B` — индексы в `Skills`, `SpellLayout` — индексы заклинаний. Вставка в середину массива класса тихо переназначит сохранённые билды; `PlayerSessionComponent.FitBuild` только срезает недопустимое. Добавлять — в конец; общие скиллы стоят первыми, чтобы билд по умолчанию (0, 1) подходил любому подклассу.
- **Лимит 16 способностей на тело** (`AdventurerComponent.AbilityCapacity`: кулдауны, заряды, восстановление — массивы на 16). Сейчас у Confessor 15 заклинаний + 2 скилла = 17: запись заряда с индексом 16 выходит за массив. В игре не проверено; лечится подъёмом константы (на неё же завязан `_carriedCharges` в `PlayerSessionComponent`).
- Ещё лимиты: 32 перка на класс (маска `int`), 30 заклинаний на класс (5 бит на слот колеса).
- `FindClass` при неизвестном `ClassId` молча возвращает первый класс.
- Поля каста на хосте (`_aura`, `_traps`, `_drain*`, `_isChanneling`…) не сетевые: клиент о них не знает, вью должны опираться на `Pending`, `BusyKind`, `ReadiedSpell` и массив эффектов.
- Удар-бонус (`BonusHit`: чары, усиленный удар) сам ничего не триггерит — стоит защита `_isBonusHit` от рекурсии; он попадает в тело, даже если оружие ударило в блок.
- Аура не должна перезаписывать более сильный эффект того же вида — из-за правила «перезапись при `Add`» это проверяется вручную (`SimulatePerkAuras`).
- Комментарии в коде говорят о порогах атрибутов «30», а `DungeonFormulas.Threshold = 25` — верить константе.
- В хабе вне фехтовального зала скиллы, заклинания и броски отключены (`OnSimulateInput`).
