# Alchemist

**Алхимик** · класс (`Id = 2`) · варева из фляги и бросаемые колбы

```hex
Сила 10
Живучесть 11
Дух 9
Знание 13
Ловкость 10
Проворство 11
```

Выгнанный ученик цехового алхимика: денег на дорогие реагенты нет, вот и полез в жилу за оссаритом — на него наверху покупается всё остальное.

> A guild alchemist's apprentice thrown out on the street. No money for dear reagents, so he went into the vein for ossarite: above, it buys everything else.

| Параметр | Значение |
|---|---|
| Роль | Support / Thrower |
| Играбелен | нет: `IsPlayable` не выставлен, в выборе персонажа помечен «class unavailable» |
| Подклассы | Physician (Лекарь), Bombardier (Подрывник), Mutagenist (Испытатель) |
| Разрешённое оружие (`WeaponClass`) | Sword, Mace, Dagger, Staff, Spear, Torch — мечи, булавы, кинжалы, посохи, копья, факел |
| Стартовый набор | Arming Sword, Potion of Healing ×2, Bandage ×2, Torch; одежда всех классов: Pauper's Shirt, Pauper's Breeches, Bast Shoes |
| Любимое оружие | не решено |
| Фокус каста | `CastFocus.Magic` по умолчанию; заклинаний у класса нет |
| Навыков / заклинаний / перков | 8 / 0 / 17 |

Выгнанный подмастерье гильдии алхимиков: варева из своей фляги и бросаемые колбы.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist(), [Лор](#/world/lore) «Алхимик». Блоки ниже — из списков `CreateAlchemist()`: `Subclasses`, `Skills`, `Perks`; описания подклассов — ещё и из лора. Иконки — те же, что в игре: `Assets/Game/Textures/Icons/Abilities` (рисованные исходники — `Icons/Painted`), копии для сайта лежат в `Docs/Site/assets/classes`.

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

### Healing Brew

![icon](assets/classes/HealingBrew.webp)
**Целебный отвар** · навык, общий

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Heal` |
| Величина | 20 % здоровья |
| Длительность | 4 с |
| Второй эффект | `StatusEffectKind.Slow` 30 на 4 с |
| Перезарядка | 60 с |
| Каст | 0.3 с |

> From your own flask: restore 20% of your health over 4s, walking slower while you drink. Not a potion.
> *«Bitter. So it works.»*

### Invigorating Brew

![icon](assets/classes/InvigoratingBrew.webp)
**Бодрящий отвар** · навык, общий

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 3 |
| Длительность | 20 с |
| Эффект на себя/союзника | `StatusEffectKind.Agility` |
| Второй эффект | `StatusEffectKind.Dexterity` 3 на 20 с |
| Перезарядка | 75 с |
| Каст | 0.2 с |

> +3 Agility and +3 Dexterity for 20s; drunk on the move.
> *«Sleep when you're up top.»*

#### Перки · 5

### Potion Lore

![icon](assets/classes/PotionLore.webp)
**Знаток зелий** · перк, общий

> Potions last 30% longer.
> *«The guild threw out the apprentice but kept the training.»*

**Механика:** `PerkEffect.PotionDuration` 0.3

### Provident

![icon](assets/classes/Provident.webp)
**Запасливый** · перк, общий

> +1 potion in every stack.
> *«Vials packed in straw do not break.»*

**Механика:** `PerkEffect.PotionStack` 1

### Iron Stomach

![icon](assets/classes/IronStomach.webp)
**Крепкий желудок** · перк, общий

> Poison hurts you 50% less.
> *«The master called it spoiled reagents. He called it breakfast.»*

**Механика:** `PerkEffect.PoisonResistance` 0.5

### Reagent Sense

![icon](assets/classes/ReagentSense.webp)
**Русское имя: не задано** · перк, общий

> Search chests and bodies 25% faster.
> *«Ossarite has a smell. So does gold.»*

**Механика:** `PerkEffect.VeinExpert` 0.25

### Steady Pour

![icon](assets/classes/SteadyPour.webp)
**Русское имя: не задано** · перк, общий

> +3 Dexterity.
> *«Not one drop past the mark.»*

**Механика:** `StatType.Dexterity` 3

## Physician

![icon](assets/classes/Subclass_Physician.webp)
**Лекарь** · подкласс Alchemist · `Subclass = 0`

> Support: heals the squad. Thrown out for treating convicts for free.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; навыки, перки подкласса открываются вместе с ним.

#### Навыки · 2

### Splash of Life

![icon](assets/classes/SplashofLife.webp)
**Брызги жизни** · навык, подкласс Physician

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Throw` |
| Радиус зоны | 3 м |
| Время зоны | 5 с |
| Тик зоны | 4 /с |
| Зона | `ZoneKind.HealPool` |
| Флаги | `AbilityFlags.Flask` |
| Перезарядка | 45 с |
| Каст | 0.2 с |

> Throw a flask in an arc: a healing pool 3m wide for 5s where you and your allies heal 4% of health a second; foes do not.
> *«Whoever gets it is lucky.»*

### Fortifying Mix

![icon](assets/classes/FortifyingMix.webp)
**Укрепляющая смесь** · навык, подкласс Physician

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 3 |
| Длительность | 20 с |
| Дальность | 2.5 м |
| Эффект на себя/союзника | `StatusEffectKind.Vitality` |
| Второй эффект | `StatusEffectKind.ArmorPercent` 15 на 20 с |
| Перезарядка | 60 с |
| Каст | 0.4 с |

> The ally under the crosshair within 2m (you when there is none): +3 Vitality and +15% armor for 20s.
> *«Drink. You'll need it below.»*

#### Перки · 4

### Healthy Spirit

![icon](assets/classes/HealthySpirit.webp)
**Здоровый дух** · перк, подкласс Physician

> Allies within 6m get +3 Vitality.
> *«Gave the convicts a strong infusion before every shift.»*

**Механика:** `PerkEffect.VitalityAura` 3

### Generous Flask

![icon](assets/classes/GenerousFlask.webp)
**Щедрая склянка** · перк, подкласс Physician

> A healing potion you drink heals allies within 4m for half its effect.
> *«One flask for everyone.»*

**Механика:** `PerkEffect.GenerousFlask` 0.5

### Calm Hands

![icon](assets/classes/CalmHands.webp)
**Спокойные руки** · перк, подкласс Physician

> Allies within 6m drink and bandage 20% faster.
> *«Don't hurry. You'll make it.»*

**Механика:** `PerkEffect.CalmHandsAura` 20

### Pure Blood

![icon](assets/classes/PureBlood.webp)
**Чистая кровь** · перк, подкласс Physician

> Every heal of yours, on you or allies, cures poison.
> *«Drive the poison out first, then patch.»*

**Механика:** `PerkEffect.PureBlood` 1

## Bombardier

![icon](assets/classes/Subclass_Bombardier.webp)
**Подрывник** · подкласс Alchemist · `Subclass = 1`

> Area damage with thrown flasks. Thrown out after he blew up his master's workshop.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; навыки, перки подкласса открываются вместе с ним.

#### Навыки · 2

### Blasting Flask

![icon](assets/classes/BlastingFlask.webp)
**Гремучая склянка** · навык, подкласс Bombardier

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Throw` |
| Величина | 30 |
| Радиус | 2.5 м |
| Стаггер | 0.4 с |
| Отброс | 7 |
| Флаги | `AbilityFlags.Flask` |
| Перезарядка | 30 с |
| Каст | 0.2 с |

> Throw a flask that bursts on impact: 30 damage within 2.5m and everyone thrown away from the centre. Hits you and allies too.
> *«The recipe is in the ruins of the workshop.»*

### Fire Flask

![icon](assets/classes/FireFlask.webp)
**Огненная склянка** · навык, подкласс Bombardier

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Throw` |
| Радиус зоны | 2.5 м |
| Время зоны | 5 с |
| Тик зоны | 8 /с |
| Эффект на цели | `StatusEffectKind.Burn` 4 на 2 с |
| Зона | `ZoneKind.FirePool` |
| Флаги | `AbilityFlags.Flask`, `AbilityFlags.Fire` |
| Перезарядка | 40 с |
| Каст | 0.2 с |

> Throw a flask: a burning pool 2.5m wide for 5s that sets everyone in it ablaze and lights the place like a torch.
> *«The dead burn better than the living.»*

#### Перки · 4

### Caustic Mix

![icon](assets/classes/CausticMix.webp)
**Едкая смесь** · перк, подкласс Bombardier

> Foes caught in your blast take 10% more damage from everyone for 4s.
> *«Steel takes a blow. Not acid.»*

**Механика:** `PerkEffect.CausticMix` 10

### Strong Charge

![icon](assets/classes/StrongCharge.webp)
**Крепкий заряд** · перк, подкласс Bombardier

> +20% damage of your flasks, blast and fire.
> *«A pinch is for cowards.»*

**Механика:** `PerkEffect.StrongCharge` 0.2

### Wide Spread

![icon](assets/classes/WideSpread.webp)
**Широкий разлёт** · перк, подкласс Bombardier

> Your blasts and pools are 25% wider.
> *«Ground glass in the flask: the splinters fly farther.»*

**Механика:** `PerkEffect.WideSpread` 0.25

### Used to the Roar

![icon](assets/classes/UsedtotheRoar.webp)
**Привычка к грохоту** · перк, подкласс Bombardier

> Your own blasts and fire hurt you 50% less (allies get no discount).
> *«What? Speak up.»*

**Механика:** `PerkEffect.BlastHabit` 0.5

## Mutagenist

![icon](assets/classes/Subclass_Mutagenist.webp)
**Испытатель** · подкласс Alchemist · `Subclass = 2`

> Fights himself, hardened by mixtures with side effects. Thrown out for experiments on himself.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; навыки, перки подкласса открываются вместе с ним.

#### Навыки · 2

### Bull's Blood

![icon](assets/classes/BullsBlood.webp)
**Бычья кровь** · навык, подкласс Mutagenist

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 7 |
| Длительность | 15 с |
| Эффект на себя/союзника | `StatusEffectKind.BullBlood` |
| Второй эффект | `StatusEffectKind.Sluggish` 5 на 10 с |
| Флаги | `AbilityFlags.Mixture` |
| Перезарядка | 60 с |
| Каст | 0.2 с |

> +7 Strength for 15s, then -5 Agility for 10s.
> *«Strength first. The bill later.»*

### Quicksilver Mix

![icon](assets/classes/QuicksilverMix.webp)
**Ртутная смесь** · навык, подкласс Mutagenist

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 15 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.Mercury` |
| Второй эффект | `StatusEffectKind.Drain` 1 на 10 с |
| Флаги | `AbilityFlags.Mixture` |
| Перезарядка | 45 с |
| Каст | 0.2 с |

> +15% action speed for 10s; you lose 1 health a second meanwhile (never below 1).
> *«Faster. Faster still. Until the heart stops.»*

#### Перки · 4

### Accustomed

![icon](assets/classes/Accustomed.webp)
**Привыкший организм** · перк, подкласс Mutagenist

> Side effects of your mixtures last half as long.
> *«Poison is a dose. A dose is a habit.»*

**Механика:** `PerkEffect.Accustomed` 0.5

### Double Dose

![icon](assets/classes/DoubleDose.webp)
**Двойная доза** · перк, подкласс Mutagenist

> Buffs of your mixtures last 50% longer.
> *«One to try. The second for real.»*

**Механика:** `PerkEffect.DoubleDose` 0.5

### Sinewy

![icon](assets/classes/Sinewy.webp)
**Жилистый** · перк, подкласс Mutagenist

> +3 Strength.
> *«Lean is not weak.»*

**Механика:** `StatType.Strength` 3

### Buzz

![icon](assets/classes/Buzz.webp)
**Раскачка** · перк, подкласс Mutagenist

> While any of your mixtures works you take 15% less damage.
> *«Pain is duller in a daze.»*

**Механика:** `PerkEffect.Buzz` 0.15
