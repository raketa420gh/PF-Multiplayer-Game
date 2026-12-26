# Huntsman

**Ловчий** · класс (`Id = 4`) · арбалет и лук, без магии

```hex
Сила 7
Живучесть 7
Дух 4
Знание 8
Ловкость 12
Проворство 12
```

Охотник с мёртвых лесов: пыль из отвалов вытравила леса наверху, дичь ушла. Теперь его дичь — твари жилы, трофеи скупает Дом Весов.

> A hunter from the dead forests: dust from the spoil heaps poisoned the woods above and the game left. Now his game is the creatures of the vein, and the House of Scales buys the trophies.

| Параметр | Значение |
|---|---|
| Роль | Ranged / Trapper |
| Играбелен | нет: `IsPlayable` не выставлен, в выборе персонажа помечен «class unavailable» |
| Подклассы | Marksman (Стрелок), Tracker (Следопыт), Trapper (Капканщик) |
| Разрешённое оружие (`WeaponClass`) | Bow, Crossbow, Sword, Spear, Torch — луки, арбалеты, армейский меч, копья, факел |
| Стартовый набор | Crossbow, Arming Sword, Veinworker Hood, Throwing Knife ×2, Bandage ×2, Torch, Crossbow Bolts ×20 (в сумке); одежда всех классов: Pauper's Shirt, Pauper's Breeches, Bast Shoes |
| Фокус каста | `CastFocus.Magic` по умолчанию; заклинаний у класса нет |
| Навыков / заклинаний / перков | 8 / 0 / 17 |

Охотник из мёртвых лесов: арбалет и лук, меч на крайний случай. Без магии.

Из луков в игре есть Recurve Bow.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman(), [Лор](#/world/lore) «Ловчий». Блоки ниже — из списков `CreateHuntsman()`: `Subclasses`, `Skills`, `Perks`; описания подклассов — ещё и из лора. Иконки — те же, что в игре: `Assets/Game/Textures/Icons/Abilities` (рисованные исходники — `Icons/Painted`), копии для сайта лежат в `Docs/Site/assets/classes`.

```track
Что открывает уровень
1 | 1-й слот перка и слот навыка Q
5 | 2-й слот перка
10 | 2-й слот навыка, E
15 | 3-й слот перка
20 | 4-й слот перка
30* | первый подкласс
40* | второй подкласс
50* | третий подкласс, потолок
```

В бою одновременно работают два навыка и четыре перка. До 30 уровня выбирать можно только из общих; каждый подкласс добавляет к выбору свои два навыка и четыре перка. Сила, здоровье и урон от уровня не растут.

## Общие

Доступны с первого уровня и остаются в выборе при любом подклассе. Перки пассивные, перезарядки у них нет.

**Открытие:** навыки — с ур. 1 (слот Q; слот E — с ур. 10); перки — с ур. 1 (слоты перков 1/5/15/20).

#### Навыки · 2

### Exhale

![icon](assets/classes/Exhale.webp)
**Выдох** · навык, общий

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 30 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.Exhale` |
| Перезарядка | 30 с |
| Каст | 0.15 с |

> Your next shot within 10s deals 30% more damage.
> *«Breathe out. Then let go.»*

### Full Quiver

![icon](assets/classes/FullQuiver.webp)
**Полный колчан** · навык, общий

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 30 |
| Длительность | 8 с |
| Эффект на себя/союзника | `StatusEffectKind.QuickReload` |
| Перезарядка | 60 с |
| Каст | 0.15 с |

> Draw bows and reload crossbows 30% faster for 8s.
> *«While they stand, shoot.»*

#### Перки · 6

### Beast Habit

![icon](assets/classes/BeastHabit.webp)
**Звериная повадка** · перк, общий

> +10% damage to monsters (not to players).
> *«A beast is a beast, however much stone grows in it.»*

**Механика:** `PerkEffect.BeastHabit` 0.1

### Knack

![icon](assets/classes/Knack.webp)
**Сноровка** · перк, общий

> Reload crossbows and nock arrows 5% faster per rank (up to 10%).
> *«The hand remembers. The head may sleep.»*

**Механика:** `StatType.ReloadSpeed` 10, 2 ранга

### Quick Draw

![icon](assets/classes/QuickDraw.webp)
**Быстрое натяжение** · перк, общий

> Draw bows 5% faster per rank (up to 10%).
> *«Back to the ear before he turns.»*

**Механика:** `StatType.DrawSpeed` 10, 2 ранга

### Forest Hardened

![icon](assets/classes/ForestHardened.webp)
**Лесная закалка** · перк, общий

> +3 Agility.
> *«Thirty winters after deer through windfall.»*

**Механика:** `StatType.Agility` 3

### Lean Winters

![icon](assets/classes/LeanWinters.webp)
**Русское имя: не задано** · перк, общий

> +3 Vitality.
> *«Ate bark one year. Still here.»*

**Механика:** `StatType.Vitality` 3

### Clean Kill

![icon](assets/classes/CleanKill.webp)
**Русское имя: не задано** · перк, общий

> +10% damage of ranged hits on the head.
> *«One hole. The hide stays whole.»*

**Механика:** `StatType.HeadshotDamage` 0.1

## Marksman

![icon](assets/classes/Subclass_Marksman.webp)
**Стрелок** · подкласс Huntsman · `Subclass = 0`

> Damage from afar. The last hunter of his village.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; навыки, перки подкласса открываются вместе с ним.

#### Навыки · 2

### Armor-Piercing

![icon](assets/classes/Armor-Piercing.webp)
**Бронебойный** · навык, подкласс Marksman

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 30 |
| Длительность | 8 с |
| Эффект на себя/союзника | `StatusEffectKind.ArmorPenetration` |
| Перезарядка | 40 с |
| Каст | 0.15 с |

> For 8s your physical attacks have +30% armor penetration.
> *«Plate is the same hide, just louder.»*

### Pin Down

![icon](assets/classes/PinDown.webp)
**Пригвоздить** · навык, подкласс Marksman

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 40 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.PinningShot` |
| Перезарядка | 30 с |
| Каст | 0.15 с |

> Your next shot within 10s slows the target by 40% for 3s.
> *«The legs. Then take your time.»*

#### Перки · 4

### Taut String

![icon](assets/classes/TautString.webp)
**Тугая тетива** · перк, подкласс Marksman

> +15% damage of ranged weapons.
> *«Grandfather's bow. My string.»*

**Механика:** `StatType.RangedDamageBonus` 0.15

### Long Shot

![icon](assets/classes/LongShot.webp)
**Дальний бой** · перк, подкласс Marksman

> Shots hit harder with distance, up to +20% at 20m and beyond.
> *«Closer is for butchers.»*

**Механика:** `PerkEffect.LongShot` 0.2

### Finishing Shot

![icon](assets/classes/FinishingShot.webp)
**Добор** · перк, подкласс Marksman

> +20% damage to targets below 30% health.
> *«A wounded beast is the most dangerous. Give it no time.»*

**Механика:** `PerkEffect.FinishOff` 0.2

### Steady Hand

![icon](assets/classes/SteadyHand.webp)
**Твёрдая рука** · перк, подкласс Marksman

> +3 Dexterity.
> *«Don't shake. He doesn't.»*

**Механика:** `StatType.Dexterity` 3

## Tracker

![icon](assets/classes/Subclass_Tracker.webp)
**Следопыт** · подкласс Huntsman · `Subclass = 1`

> Scouting and support, walks first. Led hunts for the lords while there was anything to hunt.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; навыки, перки подкласса открываются вместе с ним.

#### Навыки · 2

### Flare Arrow

![icon](assets/classes/FlareArrow.webp)
**Осветительная стрела** · навык, подкласс Tracker

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 1 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.FlareShot` |
| Перезарядка | 30 с |
| Каст | 0.15 с |

> Your next shot within 10s burns where it lands and lights the place like a torch for 15s.
> *«Let's see who's breathing there.»*

### Tracking

![icon](assets/classes/Tracking.webp)
**Выслеживание** · навык, подкласс Tracker

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 15 |
| Длительность | 8 с |
| Эффект на себя/союзника | `StatusEffectKind.Tracking` |
| Перезарядка | 60 с |
| Каст | 0.3 с |

> For 8s you see the silhouettes of foes through walls within 15m.
> *«Quiet. Listen.»*

#### Перки · 4

### Cat's Eye

![icon](assets/classes/CatsEye.webp)
**Кошачий глаз** · перк, подкласс Tracker

> Your torch lights 50% farther.
> *«Nights are darker in the woods. Used to it.»*

**Механика:** `PerkEffect.CatEye` 0.5

### Trap Sense

![icon](assets/classes/TrapSense.webp)
**Глаз на ловушки** · перк, подкласс Tracker

> Traps hurt you 50% less.
> *«The same snare, only of stone.»*

**Механика:** `PerkEffect.TrapSense` 0.5

### Vein Expert

![icon](assets/classes/VeinExpert.webp)
**Знаток жилы** · перк, подкласс Tracker

> Search chests and bodies 30% faster.
> *«Skin it quick, before they come.»*

**Механика:** `PerkEffect.VeinExpert` 0.3

### Hunter's Mark

![icon](assets/classes/HuntersMark.webp)
**Метка** · перк, подкласс Tracker

> Your hits mark the target for 5s: everyone deals 10% more damage to it.
> *«That one. The lame one.»*

**Механика:** `PerkEffect.HuntersMark` 10

## Trapper

![icon](assets/classes/Subclass_Trapper.webp)
**Капканщик** · подкласс Huntsman · `Subclass = 2`

> Control. Set snares for wolves; now traps for the dead.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; навыки, перки подкласса открываются вместе с ним.

#### Навыки · 2

### Hunting Trap

![icon](assets/classes/HuntingTrap.webp)
**Капкан** · навык, подкласс Trapper

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Spawn` |
| Радиус | 0.9 м |
| Перезарядка | 20 с |
| Каст | 0.8 с |

> Set a trap at your feet: the first to step in (not you; allies too) takes 15 damage and cannot move for 2s. Up to 2 at once.
> *«Watch your step. I warned you.»*

Ставит префаб `HuntingTrap` (собирается `DungeonContentBuilder`).

### Hunting Net

![icon](assets/classes/HuntingNet.webp)
**Ловчая сеть** · навык, подкласс Trapper

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Throw` |
| Величина | 2 |
| Эффект на цели | `StatusEffectKind.Slow` 50 на 3 с |
| Перезарядка | 40 с |
| Каст | 0.2 с |

> Throw a weighted net: the one it hits is slowed by 50% for 3s.
> *«Won't kill. Won't let go either.»*

#### Перки · 4

### Heavy Jaws

![icon](assets/classes/HeavyJaws.webp)
**Тяжёлые челюсти** · перк, подкласс Trapper

> Your trap holds 1s longer.
> *«The wolf chewed off its paw. These won't.»*

**Механика:** `PerkEffect.HeavyJaws` 1

### Poisoned Teeth

![icon](assets/classes/PoisonedTeeth.webp)
**Отравленные зубья** · перк, подкласс Trapper

> Whoever steps into your trap is poisoned for 4s.
> *«Wolfsbane. The dead don't care, the living have enough.»*

**Механика:** `PerkEffect.PoisonTeeth` 4

### Iron Stock

![icon](assets/classes/IronStock.webp)
**Запас железа** · перк, подкласс Trapper

> +1 trap on the ground at once.
> *«Carries half a pood of iron on his back.»*

**Механика:** `PerkEffect.IronStock` 1

### Prey in the Snare

![icon](assets/classes/PreyintheSnare.webp)
**Добыча в силке** · перк, подкласс Trapper

> +15% damage to rooted and slowed targets.
> *«Caught? Don't struggle.»*

**Механика:** `PerkEffect.SnaredPrey` 0.15

> В макете древа пять узлов уже заменены (Finishing Shot, Set the Spear, Keep Off, Thrower, Blood Trail), в игру замены не перенесены: [семнадцатый круг](#/ideas/class-trees).

## Рогатина

Ветка древа с 2026-12-26 (титул Spearman / Копейщик), стоит на месте Trapper: копьё и вилы вместо капканов. Полный состав и ярусы — [Древо класса](#/ideas/class-trees). Перки Heavy Jaws, Poisoned Teeth, Barbed Teeth и навык Caltrops из древа убраны, Hunting Trap остался одним узлом в «Промысле». Алебарда Ловчему закрыта, Cervelliere открывает узел Iron Cap.

#### Навыки · 2

### Backstep

![icon](assets/classes/Backstep.webp)
**Отскок** · навык, ур. 10

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Dash`, `AbilityFlags.Instant` |
| Величина | 3.5 м за 0.22 с |
| Перезарядка | 14 с |
| Каст | мгновенно; не посреди удара, не в оглушении и не под `Root` |

> Hop 3.5m straight back, facing the foe. No armor against the blow: be gone before it lands.
> *«Let him cut the air.»*

### Set the Spear

![icon](assets/classes/SettheSpear.webp)
**Упереть рогатину** · навык, ур. 20

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff`, `AbilityFlags.RequiresSpear` |
| Величина | 20 |
| Длительность | 4 с |
| Эффект на себя | `StatusEffectKind.SetSpear`: стоит на месте, свой удар снимает стойку |
| Перезарядка | 35 с |

> Stand up to 4s with the butt of the spear against the ground: the first foe within 2.5m in front takes 20 damage, is thrown back and cannot move for 1s. Needs a spear or a pitchfork; an attack ends it.
> *«The boar does the work.»*

#### Перки · 4

### Sure Footing

![icon](assets/classes/SureFooting.webp)
**Твёрдый шаг** · перк, ур. 10

> Spear and pitchfork attacks slow you 20% less per rank (up to 40%).
> *«Strike on the move, or be moved.»*

**Механика:** `PerkEffect.SureFooting` 0.4, 2 ранга

### Counter-Thrust

![icon](assets/classes/Counter-Thrust.webp)
**Встречный укол** · перк, ур. 15

> For 2s after a Backstep your first spear or pitchfork hit deals 10% more damage per rank (up to +20%).
> *«He missed. You won't.»*

**Механика:** `PerkEffect.CounterThrust` 20, 2 ранга

### Keep Off

![icon](assets/classes/KeepOff.webp)
**Не подпускай** · перк, ур. 20

> Whoever strikes your raised spear or pitchfork is slowed by 15% per rank (up to 30%) for 2s.
> *«That's close enough.»*

**Механика:** `PerkEffect.KeepOff` 30, 2 ранга

### Through and Through

![icon](assets/classes/ThroughandThrough.webp)
**Насквозь** · перк, ур. 30

> Your spear and pitchfork hits have +20% armor penetration.
> *«In at the chest, out at the back.»*

**Механика:** `PerkEffect.ThroughAndThrough` 0.2
