# Knave

**Плут** · класс (`Id = 5`) · яды, ножи, удар в спину

```hex
Сила 8
Живучесть 8
Дух 6
Знание 10
Ловкость 16
Проворство 16
```

Гробокопатель: грабил кладбища наверху, Собор гнал его с каждого погоста и грозил костром. Жила — самое большое кладбище в мире, и здесь за то же самое платят. Оссарит для него — только плата; брать он привык то, что на мертвецах.

> A grave robber: the Cathedral chased him off every churchyard and threatened the stake. The vein is the biggest graveyard in the world, and here the same work pays. Takes what the dead wear.

| Параметр | Значение |
|---|---|
| Роль | Assassin / Poisoner |
| Играбелен | да (`IsPlayable = true`) |
| Подклассы | Assassin (Убийца), Poisoner (Отравитель), Thrower (Метатель) |
| Разрешённое оружие (`WeaponClass`) | Sword, Dagger, Crossbow, Bow, Spear, Torch — мечи, кинжалы, арбалеты, луки, копья, факел |
| Стартовый набор | Arming Sword, Veinworker Hood, Throwing Knife ×2, Lockpick, Bandage ×2, Torch; одежда всех классов: Pauper's Shirt, Pauper's Breeches, Bast Shoes |
| Любимое оружие | кинжал (Misericorde, Poniard); в стартовом наборе пока Arming Sword |
| Фокус каста | `CastFocus.Magic` по умолчанию; заклинаний у класса нет |
| Навыков / заклинаний / перков | 8 / 0 / 17 |

Расхититель могил: яды, ножи, удар в спину. Стелса в игре нет.

**Источник:** `DungeonClassLibrary.cs` CreateKnave(), [Лор](#/world/lore) «Плут». Блоки ниже — из списков `CreateKnave()`: `Subclasses`, `Skills`, `Perks`; описания подклассов — ещё и из лора. Иконки — те же, что в игре: `Assets/Game/Textures/Icons/Abilities` (рисованные исходники — `Icons/Painted`), копии для сайта лежат в `Docs/Site/assets/classes`.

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

### Blade Venom

![icon](assets/classes/BladeVenom.webp)
**Яд на клинок** · навык, общий

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 3 |
| Длительность | 20 с |
| Эффект на себя/союзника | `StatusEffectKind.VenomBlade` |
| Перезарядка | 50 с |
| Каст | 0.3 с |

> For 20s your weapon hits poison the target for 3s.
> *«Rat poison from the watch hut. Enough for people too.»*

### Take to Your Heels

![icon](assets/classes/TaketoYourHeels.webp)
**Ноги в руки** · навык, общий

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 20 |
| Длительность | 6 с |
| Эффект на себя/союзника | `StatusEffectKind.Haste` |
| Перезарядка | 45 с |
| Каст | 0.1 с |

> +20% move speed for 6s.
> *«The watchman woke. Run.»*

#### Перки · 5

### Knows Where to Look

![icon](assets/classes/KnowsWheretoLook.webp)
**Знает, где искать** · перк, общий

> Search bodies 50% faster (not chests).
> *«Rings on the fingers. Coins in the mouth.»*

**Механика:** `PerkEffect.GraveSense` 0.5

### Light-Footed

![icon](assets/classes/Light-Footed.webp)
**Лёгкий на ногу** · перк, общий

> +5% move speed.
> *«With a shovel, at a run. Without, faster still.»*

**Механика:** `StatType.MoveSpeed` 15

Расхождение: в тексте +5%, в коде `StatModifier(StatType.MoveSpeed, 15)` — вероятно, очки скорости, а не проценты (неизвестно).

### Nimble Fingers

![icon](assets/classes/NimbleFingers.webp)
**Ловкие пальцы** · перк, общий

> +3 Dexterity.
> *«Take the ring without waking the widow.»*

**Механика:** `StatType.Dexterity` 3

### Graveyard Feet

![icon](assets/classes/GraveyardFeet.webp)
**Русское имя: не задано** · перк, общий

> Traps hurt you 30% less.
> *«Every churchyard has a spring-gun.»*

**Механика:** `PerkEffect.TrapSense` 0.3

### Gallows Luck

![icon](assets/classes/GallowsLuck.webp)
**Русское имя: не задано** · перк, общий

> +3 Vitality.
> *«The rope broke. Twice.»*

**Механика:** `StatType.Vitality` 3

## Assassin

![icon](assets/classes/Subclass_Assassin.webp)
**Убийца** · подкласс Knave · `Subclass = 0`

> One target: open it fast, finish it fast. Cut churchyard watchmen at night.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; навыки, перки подкласса открываются вместе с ним.

#### Навыки · 2

### Open Up

![icon](assets/classes/OpenUp.webp)
**Вскрыть** · навык, подкласс Assassin

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 30 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.Expose` |
| Перезарядка | 40 с |
| Каст | 0.15 с |

> Your next weapon hit within 10s ignores armor and deals 30% more damage.
> *«Between the plates. Like a coffin lid.»*

### Finish Him

![icon](assets/classes/FinishHim.webp)
**Добить** · навык, подкласс Assassin

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 2 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.Execute` |
| Перезарядка | 30 с |
| Каст | 0.15 с |

> Within 10s your next weapon hit on a foe below 40% health deals double damage.
> *«Don't torment. Finish.»*

#### Перки · 4

### First Blood

![icon](assets/classes/FirstBlood.webp)
**Первая кровь** · перк, подкласс Assassin

> +40% damage of the first hit on a foe at full health.
> *«The first is the one that matters. The second is to be sure.»*

**Механика:** `PerkEffect.FirstBlood` 0.4

### Short Blade

![icon](assets/classes/ShortBlade.webp)
**Короткий клинок** · перк, подкласс Assassin

> +15% damage with daggers and throwing knives.
> *«Long ones are for duels. Short ones for work.»*

**Механика:** `PerkEffect.ShortBlade` 0.15

### For the Throat

![icon](assets/classes/FortheThroat.webp)
**В горло** · перк, подкласс Assassin

> +20% damage of hits on the head.
> *«A watchman screams once. If he gets to.»*

**Механика:** `PerkEffect.Throat` 0.2

### Clean Work

![icon](assets/classes/CleanWork.webp)
**Чистая работа** · перк, подкласс Assassin

> A kill cuts the current cooldowns of your skills by 5s.
> *«One less. Next.»*

**Механика:** `PerkEffect.CleanWork` 5

## Poisoner

![icon](assets/classes/Subclass_Poisoner.webp)
**Отравитель** · подкласс Knave · `Subclass = 1`

> Lingering damage and weakness with poison. Poisoned rats in the crypts, then rival grave robbers.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; навыки, перки подкласса открываются вместе с ним.

#### Навыки · 2

### Venom Bubble

![icon](assets/classes/VenomBubble.webp)
**Ядовитый пузырь** · навык, подкласс Poisoner

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Throw` |
| Радиус зоны | 3 м |
| Время зоны | 5 с |
| Эффект на цели | `StatusEffectKind.Poison` 4 на 2 с |
| Зона | `ZoneKind.PoisonCloud` |
| Флаги | `AbilityFlags.Poison` |
| Перезарядка | 40 с |
| Каст | 0.2 с |

> Throw a flask that breaks on impact: a poison cloud 3m wide for 5s poisons everyone in it, allies too.
> *«Don't breathe. Free advice.»*

### Dead Root

![icon](assets/classes/DeadRoot.webp)
**Мёртвый корень** · навык, подкласс Poisoner

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 18 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.DeadRoot` |
| Флаги | `AbilityFlags.Poison` |
| Перезарядка | 30 с |
| Каст | 0.2 с |

> Your next weapon hit within 10s poisons hard: 18 damage over 6s and a 20% slow.
> *«Grows on graves. Guess what it feeds on.»*

#### Перки · 4

### Thick Venom

![icon](assets/classes/ThickVenom.webp)
**Густой яд** · перк, подкласс Poisoner

> Your poison lasts 2s longer.
> *«Brew slowly. Kill slowly too.»*

**Механика:** `PerkEffect.ThickVenom` 2

### Caustic Venom

![icon](assets/classes/CausticVenom.webp)
**Едкий яд** · перк, подкласс Poisoner

> +25% damage of your poison.
> *«Rats die at once. People slower. Fixed that.»*

**Механика:** `PerkEffect.CausticVenom` 0.25

### Weakness

![icon](assets/classes/Weakness.webp)
**Слабость** · перк, подкласс Poisoner

> Foes you poison deal 10% less damage.
> *«The hand still holds the knife. Not firmly.»*

**Механика:** `PerkEffect.Weakness` 10

### Rotten Blood

![icon](assets/classes/RottenBlood.webp)
**Гнилая кровь** · перк, подкласс Poisoner

> Foes you poison heal half as well.
> *«Bandage it. Won't help.»*

**Механика:** `PerkEffect.RotBlood` 50

## Thrower

![icon](assets/classes/Subclass_Thrower.webp)
**Метатель** · подкласс Knave · `Subclass = 2`

> Damage with belt knives and axes. Hit the watchdogs with knives over the churchyard fence.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; навыки, перки подкласса открываются вместе с ним.

#### Навыки · 2

### Spare Knife

![icon](assets/classes/SpareKnife.webp)
**Запасной нож** · навык, подкласс Thrower

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.GiveItem` |
| Величина | 2 |
| Перезарядка | 60 с |
| Каст | 0.3 с |

> +2 Throwing Knives into your belt (not over the stack).
> *«There's always another. In the boot.»*

### Knife Fan

![icon](assets/classes/KnifeFan.webp)
**Веер** · навык, подкласс Thrower

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 3 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.KnifeFan` |
| Перезарядка | 30 с |
| Каст | 0.15 с |

> Your next knife throw within 10s flies as a fan of 3 knives (one is spent).
> *«One of them will find it.»*

#### Перки · 4

### Bundle of Knives

![icon](assets/classes/BundleofKnives.webp)
**Связка ножей** · перк, подкласс Thrower

> +2 throwing weapons in every belt stack.
> *«One for the dog. The rest for the master.»*

**Механика:** `PerkEffect.KnifeBundle` 2

### True Throw

![icon](assets/classes/TrueThrow.webp)
**Верный бросок** · перк, подкласс Thrower

> +15% damage of throwing weapons.
> *«Over the fence, in the dark, in the eye.»*

**Механика:** `PerkEffect.TrueThrow` 0.15

### Quick Hand

![icon](assets/classes/QuickHand.webp)
**Быстрая рука** · перк, подкласс Thrower

> Throwing weapons are thrown 25% faster.
> *«While you aim, I've already thrown.»*

**Механика:** `PerkEffect.QuickThrow` 0.25

### Oiled Blades

![icon](assets/classes/OiledBlades.webp)
**Смазанные лезвия** · перк, подкласс Thrower

> Blade Venom poisons with throwing weapons too.
> *«A scratch is enough.»*

**Механика:** `PerkEffect.OiledBlades` 1
