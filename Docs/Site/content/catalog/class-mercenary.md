# Mercenary

**Наёмник** · класс (`Id = 0`) · простая сталь, без магии

```hex
Сила 12
Живучесть 12
Дух 5
Знание 3
Ловкость 10
Проворство 8
```

Вольный клинок: солдат распущенной армии, спустившийся вниз за монетой. Никому не верен и оссариту не доверяет — простая сталь, а оссарит годится только как плата.

> A free blade: a soldier of a disbanded army gone below for the coin. Loyal to no one, trusts no ossarite: plain steel, and ossarite is only pay.

| Параметр | Значение |
|---|---|
| Роль | Weapon generalist / Tank / Support |
| Играбелен | да (`IsPlayable = true`) |
| Подклассы | Shieldbearer (Щитоносец), Hewer (Рубака), Captain (Командир) |
| Разрешённое оружие (`WeaponClass`) | Sword, Axe, Mace, Shield, Torch, Crossbow — мечи, топоры, булавы, щиты, факел, арбалет |
| Стартовый набор | Arming Sword, Écu, Torch; одежда всех классов: Pauper's Shirt, Pauper's Breeches, Bast Shoes |
| Фокус каста | `CastFocus.Magic` по умолчанию; заклинаний у класса нет |
| Навыков / заклинаний / перков | 10 / 0 / 16 |

Солдат распущенной армии, пошёл в жилу за деньги; простая сталь, без магии.

Атрибуты 12/12/5/3/10/8 (сумма 50) задал пользователь 2026-12-10; до этого — 12/15/10/5/10/12 (2026-11-14). Стартовый набор с 2026-12-10: Écu вместо Round Shield, без Battle Axe и бинтов; из разрешённого оружия убраны копья и кинжалы, добавлен арбалет.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary(), [Лор](#/world/lore) «Наёмник». Блоки ниже — из списков `CreateMercenary()`: `Subclasses`, `Skills`, `Perks`; описания подклассов — ещё и из лора. Иконки — те же, что в игре: `Assets/Game/Textures/Icons/Abilities` (рисованные исходники — `Icons/Painted`), копии для сайта лежат в `Docs/Site/assets/classes`.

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

В бою одновременно работают два навыка и четыре перка. До 30 уровня выбирать можно только из общих; каждый подкласс добавляет к выбору свои два-три навыка и четыре перка. Сила, здоровье и урон от уровня не растут.

## Общие

Доступны любому наёмнику с первого уровня и остаются в выборе при любом подклассе. Перки пассивные, перезарядки у них нет.

**Открытие:** навыки — с ур. 1 (слот Q; слот E — с ур. 10); перки — с ур. 1 (слоты перков 1/5/15/20).

#### Навыки · 3

### Second Wind

![icon](assets/classes/SecondWind.webp)
**Второе дыхание** · навык, общий · Лечение, Костёр

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Heal` |
| Величина | 40 % здоровья |
| Длительность | 12 с |
| Флаги | `AbilityFlags.Campfire` |
| Перезарядка | 15 с у костра (один заряд) |
| Каст | 0.3 с |

Восстанавливает 40% здоровья за 12 с. Заряд один: чтобы вернуть его, отдохни у костра 15 с.

> Restore 40% of your health over 12s. One use: rest by a campfire for 15s to get it back.
> *«Breathe. Again.»*

Long Breath растягивает это лечение: те же 40% здоровья за 15 с вместо 12 (2026-12-10; раньше не продлевал).

Общий навык утверждён пользователем 2026-11-13: как в DaD — один заряд, возвращается только отдыхом у костра 15 с (флаг `AbilityFlags.Campfire`, `Cooldown` = время у костра). Серый костёр горит 18 с, как junk Campfire Kit в DaD; 2 с уходит на то, чтобы сесть.

### Grit Your Teeth

![icon](assets/classes/GritYourTeeth.webp)
**Стиснуть зубы** · навык, общий · Усиление

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 15 |
| Длительность | 6 с |
| Эффект на себя/союзника | `StatusEffectKind.PhysicalReduction` |
| Перезарядка | 60 с |
| Каст | 0.2 с |

+15 п. к снижению физического урона на 6 с.

> +15 physical damage reduction for 6s.
> *«Hurts. Later.»*

Не складывается с физической частью Hold the Line! — это один и тот же эффект. С Long Breath длится 7,5 с.

Утверждён 2026-11-13: +15 п. к Physical Reduction (`StatusEffectKind.PhysicalReduction`); с Hold the Line! не складывается.

### Over Here!

![icon](assets/classes/OverHere.webp)
**Русское имя: не задано** · навык, общий · Провокация, Крик

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Taunt` |
| Величина | 1 |
| Длительность | 4 с |
| Радиус | 8 м |
| Эффект на цели | `StatusEffectKind.PhysicalWeakness` 10 на 6 с |
| Флаги | `AbilityFlags.Shout` |
| Перезарядка | 30 с |
| Каст | 0.3 с |

Монстры в 8 м выбирают тебя целью на 4 с. Все враги в 8 м, монстры и игроки, 6 с наносят на 10% меньше физического урона.

> Monsters within 8m go for you for 4s; every enemy within 8m deals 10% less physical damage for 6s.
> *«Me. Look at me.»*

Провокация — `StatusEffectKind.Taunt`: монстр видит тебя в 10 раз ближе. Штраф вычитается из бонуса физического урона (−10 п. п.). С Long Breath провокация длится 5 с, штраф врагам не продлевается.

Решение пользователя 2026-11-16: вместо замедления 20% — враги в 8 м наносят на 10% меньше физ. урона (`StatusEffectKind.PhysicalWeakness`, −10 п. п. бонуса физ. урона; аддитивное чтение — выбор агента). Стоит последним в списке: билды хранят навыки по индексу.

#### Перки · 4

Used to Wounds убран из игры 2026-12-10 (запись в коде сохранена ради индексов сохранённых билдов).

### Hardened

![icon](assets/classes/Hardened.webp)
**Закалённый** · перк, общий

+10% к максимальному здоровью.

> +10% max health.
> *«So many scars there is no room for new ones.»*

**Механика:** `StatType.MaxHealth` 10

### Plate Habit

![icon](assets/classes/PlateHabit.webp)
**Привычка к латам** · перк, общий

Тяжёлая броня замедляет вдвое меньше.

> Heavy armor slows you half as much.
> *«Twenty years in iron.»*

**Механика:** `PerkEffect.HeavyArmorTraining` 0.5

### Head Down

![icon](assets/classes/HeadDown.webp)
**Русское имя: не задано** · перк, общий

+20% к снижению урона от снарядов: стрел, болтов и метательного оружия.

> +20% projectile damage reduction: arrows, bolts and thrown weapons.
> *«The ones who looked up stayed in the field.»*

**Механика:** `StatType.ProjectileReduction` 0.2

2026-11-16, вместо Drill Arms: пользователь заменил перк, имя и +20% — выбор агента.

### Long Breath

![icon](assets/classes/LongBreath.webp)
**Русское имя: не задано** · перк, общий

+25% к длительности усилений: баффы и боевые кличи твоих навыков действуют дольше; Second Wind лечит столько же, но за большее время.

> +25% buff duration: the buffs and war cries of your skills last longer; Second Wind heals the same over a longer time.
> *«Shout once. Make it last.»*

**Механика:** `StatType.BuffDuration` 0.25

Grit Your Teeth 7,5 с, Fury 10 с, Hold the Line! 10 с на всех союзниках, провокация Over Here! 5 с; Second Wind — те же 40% здоровья за 15 с вместо 12. Не продлевает зоны (Banner) и эффекты на врагах.

2026-11-16, вместо Field Rations: не удлиняет Second Wind, зоны и эффекты на врагах. Чтение «от кастера» и число — выбор агента. 2026-12-10: растягивает и Second Wind — то же лечение за большее время (решение пользователя).

## Shieldbearer

![icon](assets/classes/Subclass_Shieldbearer.webp)
**Щитоносец** · подкласс Mercenary · `Subclass = 0`

Убить труднее всех, бьёт слабее. Только щит. Держал перевалы для гильдейских обозов.

> Hardest to kill, deals less. Shield only. Held the passes for the guild convoys.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; навыки, перки подкласса открываются вместе с ним.

#### Навыки · 2

### Shield Bash

![icon](assets/classes/ShieldBash.webp)
**Удар щитом** · навык, подкласс Shieldbearer · Удар по области

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.AreaDamage` |
| Величина | 8 |
| Радиус | 2.2 м |
| Конус | 40° |
| Стаггер | 0.3 с |
| Отброс | 3 |
| Флаги | `AbilityFlags.RequiresShield` |
| Перезарядка | 16 с |
| Каст | 0.15 с |

Удар щитом на месте, без рывка: 8 физического урона всем перед тобой и короткий отброс.

> Strike with your shield where you stand: 8 physical damage to everyone in front and a short knockback. Needs a shield.
> *«Down.»*

Конус 40° на 2,2 м, сила отброса 3, стаггер 0,3 с. С Ready Again перезарядка 13,9 с.

### Brace

![icon](assets/classes/Brace.webp)
**Русское имя: не задано** · навык, подкласс Shieldbearer · Усиление

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 4 |
| Длительность | 6 с |
| Эффект на себя/союзника | `StatusEffectKind.Brace` |
| Флаги | `AbilityFlags.RequiresShield` |
| Перезарядка | 30 с |
| Каст | 0.15 с |

6 с любой удар едва сдвигает твой блок, блок не замедляет, а каждый заблокированный удар ближнего боя отбрасывает атакующего.

> For 6s no blow breaks your block and blocking does not slow you; every melee hit you block throws the attacker back. Needs a shield.
> *«Not one step.»*

Сила отброса 4. Единственный способ полностью снять замедление в блоке. С Ready Again перезарядка 26,1 с.

Заменил The Wall (2026-11-14): любой удар в блок — реакция Weak, блок не замедляет, отброс силой 4. Русского имени нет (в Lore.md осталась «Стена»).

#### Перки · 4

### Steady Stance

![icon](assets/classes/SteadyStance.webp)
**Твёрдая стойка** · перк, подкласс Shieldbearer

Блок замедляет вдвое меньше и поднимается на 20% быстрее.

> Your block slows you half as much and goes up 20% faster.
> *«Feet first, then the shield.»*

**Механика:** `PerkEffect.SteadyBlock` 0.5 + `PerkEffect.ShieldTraining` 0.2

Множитель скорости в блоке 0,55 → 0,775.

2026-11-16: влит Shield Drill (решение пользователя); множитель скорости в блоке 0,55 → 0,775. Доля 0.5 — выбор агента.

### Ready Again

![icon](assets/classes/ReadyAgain.webp)
**Русское имя: не задано** · перк, подкласс Shieldbearer

+15% к восстановлению перезарядки: навыки возвращаются раньше.

> +15% cooldown recovery: your skills come back sooner.
> *«Breathe out. Shield up.»*

**Механика:** `StatType.CooldownRecovery` 15

Shield Bash 16 → 13,9 с, Brace 30 → 26,1 с.

2026-11-16, на месте Shield Drill: идея перка — пользователя, имя и +15% — выбор агента. Shield Bash 16 → 13,9 с, Brace 30 → 26,1 с.

### Counterblow

![icon](assets/classes/Counterblow.webp)
**Ответный удар** · перк, подкласс Shieldbearer

После заблокированного удара 2 с атакуешь на 25% быстрее.

> After a blocked hit your attacks are 25% faster for 2s.
> *«Your turn is over.»*

**Механика:** `PerkEffect.Retaliation` 25

### Heavy Bones

![icon](assets/classes/HeavyBones.webp)
**Тяжёлая кость** · перк, подкласс Shieldbearer

Тебя ничто не может отбросить.

> Nothing can knock you back.
> *«Push. I will wait.»*

**Механика:** `PerkEffect.KnockbackImmune` 1

Пользователь оставил как есть (2026-11-16).

## Hewer

![icon](assets/classes/Subclass_Hewer.webp)
**Рубака** · подкласс Mercenary · `Subclass = 1`

Быстрый и менее крепкий; дерётся любым оружием. Берёт долю добычи, а не жалованье.

> Fast and less sturdy; fights with any weapon. Takes a share of the loot, not a wage.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; навыки, перки подкласса открываются вместе с ним.

#### Навыки · 2

### Shoulder Blow

![icon](assets/classes/ShoulderBlow.webp)
**Удар с плеча** · навык, подкласс Hewer · Усиление

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 40 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.HeavyBlow` |
| Перезарядка | 20 с |
| Каст | 0.15 с |

Следующий удар оружием в течение 10 с получает +40% к бонусу физического урона.

> Your next weapon hit within 10s gets +40% physical damage bonus.
> *«All the weight. All of it.»*

Прибавляется к бонусу от Physical Power и аффиксов (+40 п. п.), а не умножает итоговый урон.

Изменён 2026-11-14: +40 п. п. к бонусу физ. урона (складывается с Physical Power, а не ×1,5 к итогу).

### Fury

![icon](assets/classes/Fury.webp)
**Ярость** · навык, подкласс Hewer · Усиление

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 20 |
| Длительность | 8 с |
| Эффект на себя/союзника | `StatusEffectKind.Fury` |
| Второй эффект | `StatusEffectKind.Haste` 5 на 8 с |
| Перезарядка | 45 с |
| Каст | 0.2 с |

8 с атакуешь на 20% быстрее и двигаешься на 5% быстрее, но теряешь 10 п. снижения физического урона.

> For 8s attack 20% faster and move 5% faster, but lose 10 physical damage reduction.
> *«Red. Everything red.»*

Штраф — 0,5 п. PDR за каждый % скорости действий (`AdventurerStats.FuryExposure`), вычитается после кривой брони и держится, пока действует эффект. С Long Breath длится 10 с, штраф — тоже.

Изменён 2026-11-14: скорость передвижения +5% (было +15%). 2026-12-10: −10 п. PDR на время действия (решение пользователя).

#### Перки · 4

### Anything Sharp

![icon](assets/classes/AnythingSharp.webp)
**Чем попало** · перк, подкласс Hewer

Можешь сражаться любым оружием: классовое ограничение снято.

> You can wield any weapon.
> *«A weapon is a weapon.»*

**Механика:** `PerkEffect.AnyWeapon` 1

### Light Step

![icon](assets/classes/LightStep.webp)
**Лёгкий шаг** · перк, подкласс Hewer

+15 к скорости передвижения, пока на тебе нет лат.

> +15 move speed while you wear no plate.
> *«Iron is for the dead.»*

**Механика:** `PerkEffect.LightStep` 15

### Onslaught

![icon](assets/classes/Onslaught.webp)
**Натиск** · перк, подкласс Hewer

Каждый удар подряд по одному и тому же врагу ускоряет атаки на 5%, до 25%.

> Each hit in a row on the same foe makes your attacks 5% faster, up to 25%.
> *«Don't let him breathe.»*

**Механика:** `PerkEffect.Onslaught` 5

### Quick Hands

![icon](assets/classes/QuickHands.webp)
**Быстрые руки** · перк, подкласс Hewer

+5% к скорости действий.

> +5% action speed.
> *«Faster than the other side.»*

**Механика:** `StatType.ActionSpeed` 5

## Captain

![icon](assets/classes/Subclass_Captain.webp)
**Командир** · подкласс Mercenary · `Subclass = 2`

Держит отряд вместе; сам во всём середняк. Вёл вольную роту, которой больше нет.

> Holds the squad together; middling at everything himself. Led a free company that is no more.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; навыки, перки подкласса открываются вместе с ним.

#### Навыки · 3

### Hold the Line!

![icon](assets/classes/HoldtheLine.webp)
**«Держать строй!»** · навык, подкласс Captain · Усиление отряда, Крик

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.AreaBuff` |
| Величина | 15 |
| Длительность | 8 с |
| Радиус | 8 м |
| Эффект на себя/союзника | `StatusEffectKind.PhysicalReduction` |
| Второй эффект | `StatusEffectKind.MagicalReduction` 15 на 8 с |
| Флаги | `AbilityFlags.Shout` |
| Перезарядка | 40 с |
| Каст | 0.3 с |

Ты и союзники в 8 м получаете +15 п. к снижению физического и +15 п. к снижению магического урона на 8 с.

> You and your allies within 8m get +15 physical and +15 magical damage reduction for 8s.
> *«Shields together!»*

Физическая часть не складывается с Grit Your Teeth. С Long Breath длится 10 с на всех союзниках.

Изменён 2026-11-14: +15 п. PDR и +15 п. MDR (было −15% любого урона через `Guard`).

### Charge!

![icon](assets/classes/Charge.webp)
**«В атаку!»** · навык, подкласс Captain · Усиление отряда, Крик

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.AreaBuff` |
| Величина | 10 |
| Длительность | 8 с |
| Радиус | 8 м |
| Эффект на себя/союзника | `StatusEffectKind.ActionSpeed` |
| Флаги | `AbilityFlags.Shout` |
| Перезарядка | 40 с |
| Каст | 0.3 с |

Ты и союзники в 8 м 8 с атакуете на 10% быстрее.

> You and your allies within 8m attack 10% faster for 8s.
> *«At them!»*

Изменён 2026-12-10: +10% к скорости действий (было +15%).

### Banner

![icon](assets/classes/Banner.webp)
**Знамя** · навык, подкласс Captain · Зона

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Zone` |
| Величина | 3 |
| Радиус зоны | 5 м |
| Время зоны | 20 с |
| Эффект на себя/союзника | `StatusEffectKind.AllAttributes` |
| Зона | `ZoneKind.Banner` |
| Перезарядка | 60 с |
| Каст | 0.6 с |

Втыкаешь знамя на 20 с: союзники в 5 м от него получают +3 ко всем атрибутам.

> Plant your banner for 20s: allies within 5m of it get +3 to every attribute.
> *«Here we stand.»*

Long Breath зоны не продлевает.

#### Перки · 4

### Under the Banner

![icon](assets/classes/UndertheBanner.webp)
**Под знаменем** · перк, подкласс Captain

Союзники в 6 м получают +15 брони.

> Allies within 6m get +15 armor.
> *«Stay in sight of the colours.»*

**Механика:** `PerkEffect.BannerAura` 15

### Set the Example

![icon](assets/classes/SettheExample.webp)
**Пример для отряда** · перк, подкласс Captain

Ты и союзники в 6 м двигаетесь на 2,5% быстрее.

> You and allies within 6m move 2.5% faster.
> *«Follow me.»*

**Механика:** `PerkEffect.ExampleAura` 2.5

Изменён 2026-12-10: 2,5% и самому командиру тоже (было 5%, только союзникам).

### Battle Order

![icon](assets/classes/BattleOrder.webp)
**Боевой порядок** · перк, подкласс Captain

Союзники в 6 м получают +5 физической силы и +5 магической силы (Physical Power, Magical Power).

> Allies within 6m get +5 physical power and +5 magical power.
> *«Each one to his place.»*

**Механика:** `PerkEffect.FormationAura` 5 → `StatusEffectKind.BattleOrder`

На самого командира не действует. Изменён 2026-12-10: плоская сила вместо +5% урона.

### Voice

![icon](assets/classes/Voice.webp)
**Голос** · перк, подкласс Captain

Боевые кличи достают на 50% дальше.

> Your war cries reach 50% farther.
> *«Heard over any steel.»*

**Механика:** `PerkEffect.Voice` 0.5

Кличи — навыки с пометкой «Крик»: Over Here!, Hold the Line!, Charge!.
