# Классы, перки и скиллы

Каталог шести классов Marrowdeep по данным кода `Assets/Game/Scripts/Editor/Dungeon/DungeonClassLibrary.cs` (ассеты собираются в `Configs/Dungeon/Classes` через `Tools/Game/Dungeon/Build Content`) и дизайн-документам [Классы (дизайн)](#/gameplay/classes), `Progression.md`, `Attributes.md`, лору [Лор](#/world/lore) (русские имена) и памяти проекта `class-system.md`.

- **Билд:** 4 перка + 2 навыка (слоты Q и E). Навык-память (Spell Memory / Prayer Memory) в слоте открывает колесо из 5 заклинаний; все 5 слотов колеса открыты всегда.
- **Открытие по уровню** (`Progression.md`): перки — слоты на 1/5/15/20 ур.; навык Q — 1 ур., навык E (у кастера — второе колесо) — 10 ур.; подклассы — по одному на 30/40/50 ур. в порядке выбора игрока. До подкласса доступны только общие навыки, перки и заклинания (`Subclass = -1`). Заклинания по уровню не открываются.
- **Атрибуты** (`Attributes.md`): Сила / Живучесть / Дух / Знание / Ловкость / Проворство; сумма у класса 64, нейтраль 10.
- **Заклинания на зарядах** не запускают откат после каста (в коде `Cooldown = 1`); у Librarian заряды возвращаются только у костра или навыком Reread.
- Билды хранят навыки и заклинания **по индексу**, перки — **битовой маской по индексу**: новое добавляется в конец списка, заменяется на месте.
- Межклассовых общих перков нет: «общие» перки в каталоге — общие для подклассов одного класса. Стек-ресурсы подклассов выключены (`ResourceMax = 0`), стамины нет.
- Числа «Величина/Длительность» — поля `AbilityDef` как есть; текст эффекта — строка из игры (англ.). Русские имена — из `Lore.md` / `Classes.md` / памяти; где их нет — «не задано».

## Mercenary
**Наёмник** · класс (`Id = 0`)

| Параметр | Значение |
|---|---|
| Атрибуты (Сила / Живучесть / Дух / Знание / Ловкость / Проворство) | 12 / 15 / 10 / 5 / 10 / 12 |
| Сумма атрибутов | 64 |
| Роль | Weapon generalist / Tank / Support |
| Играбелен | да (`IsPlayable = true`) |
| Подклассы | Shieldbearer (Щитоносец), Hewer (Рубака), Captain (Командир) |
| Разрешённое оружие (`WeaponClass`) | Sword, Axe, Mace, Spear, Dagger, Shield, Torch |
| Стартовый набор | Arming Sword, Round Shield, Battle Axe, Bandage ×3, Torch |
| Любимое оружие | Arming Sword + Écu |
| Фокус каста | нет |
| Навыков / заклинаний / перков | 10 / 0 / 17 |

Солдат распущенной армии, пошёл в жилу за деньги; простая сталь, без магии.

Атрибуты 12/15/10/5/10/12 задал пользователь 2026-11-14. Расхождение: в `Classes.md` стартовый щит — Écu, в коде набора — Round Shield.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary(), `Classes.md` «Mercenary», `Lore.md` «Наёмник»

### Shieldbearer
**Щитоносец** · подкласс Mercenary

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 0` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Hardest to kill, deals less. Shield only. Held the passes for the guild convoys. |
| Навыки | Shield Bash, Brace |
| Перки | Steady Stance, Ready Again, Counterblow, Heavy Bones |

Подкласс класса Mercenary.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Subclasses; `Lore.md`

### Hewer
**Рубака** · подкласс Mercenary

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 1` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Fast and less sturdy; fights with any weapon. Takes a share of the loot, not a wage. |
| Навыки | Shoulder Blow, Fury |
| Перки | Anything Sharp, Light Step, Onslaught, Quick Hands |

Подкласс класса Mercenary.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Subclasses; `Lore.md`

### Captain
**Командир** · подкласс Mercenary

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 2` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Holds the squad together; middling at everything himself. Led a free company that is no more. |
| Навыки | Hold the Line!, Charge!, Banner |
| Перки | Under the Banner, Set the Example, Battle Order, Voice |

Подкласс класса Mercenary.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Subclasses; `Lore.md`

### Second Wind
**Второе дыхание** · навык, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Heal` |
| Эффект (текст в игре) | Restore 40% of your health over 12s. One use: rest by a campfire for 15s to get it back. |
| Величина | 40 % здоровья |
| Длительность | 12 с |
| Флаги | `AbilityFlags.Campfire` |
| Перезарядка | 15 с у костра (один заряд) |
| Каст | 0.3 с |
| Открытие | с ур. 1 (слот Q; слот E — с ур. 10) |

Общий навык утверждён пользователем 2026-11-13: как в DaD — один заряд, возвращается только отдыхом у костра 15 с (флаг `AbilityFlags.Campfire`, `Cooldown` = время у костра).

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Skills; `Classes.md`

### Grit Your Teeth
**Стиснуть зубы** · навык, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | +15 physical damage reduction for 6s. |
| Величина | 15 |
| Длительность | 6 с |
| Эффект на себя/союзника | `StatusEffectKind.PhysicalReduction` |
| Перезарядка | 60 с |
| Каст | 0.2 с |
| Открытие | с ур. 1 (слот Q; слот E — с ур. 10) |

Утверждён 2026-11-13: +15 п. к Physical Reduction (`StatusEffectKind.PhysicalReduction`); с Hold the Line! не складывается.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Skills; `Classes.md`

### Shield Bash
**Удар щитом** · навык, подкласс Shieldbearer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Shieldbearer |
| Вид | `AbilityKind.AreaDamage` |
| Эффект (текст в игре) | Strike with your shield where you stand: 8 physical damage to everyone in front and a short knockback. Needs a shield. |
| Величина | 8 |
| Радиус | 2.2 м |
| Конус | 40° |
| Стаггер | 0.3 с |
| Отброс | 3 |
| Флаги | `AbilityFlags.RequiresShield` |
| Перезарядка | 16 с |
| Каст | 0.15 с |
| Открытие | с открытием подкласса Shieldbearer (ур. 30/40/50) |

Навык класса Mercenary. Только для подкласса Shieldbearer.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Skills; `Classes.md`

### Brace
**Русское имя: не задано** · навык, подкласс Shieldbearer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Shieldbearer |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | For 6s no blow breaks your block and blocking does not slow you; every melee hit you block throws the attacker back. Needs a shield. |
| Величина | 4 |
| Длительность | 6 с |
| Эффект на себя/союзника | `StatusEffectKind.Brace` |
| Флаги | `AbilityFlags.RequiresShield` |
| Перезарядка | 30 с |
| Каст | 0.15 с |
| Открытие | с открытием подкласса Shieldbearer (ур. 30/40/50) |

Заменил The Wall (2026-11-14): Impact не ломает блок, блок не замедляет, отброс силой 4. Русского имени нет (в Lore.md осталась «Стена»).

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Skills; `Classes.md`

### Shoulder Blow
**Удар с плеча** · навык, подкласс Hewer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Hewer |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | Your next weapon hit within 10s gets +40% physical damage bonus. |
| Величина | 40 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.HeavyBlow` |
| Перезарядка | 20 с |
| Каст | 0.15 с |
| Открытие | с открытием подкласса Hewer (ур. 30/40/50) |

Изменён 2026-11-14: +40 п. п. к бонусу физ. урона (складывается с Physical Power, а не ×1,5 к итогу).

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Skills; `Classes.md`

### Fury
**Ярость** · навык, подкласс Hewer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Hewer |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | For 8s attack 20% faster and move 5% faster. |
| Величина | 20 |
| Длительность | 8 с |
| Эффект на себя/союзника | `StatusEffectKind.ActionSpeed` |
| Второй эффект | `StatusEffectKind.Haste` 5 на 8 с |
| Перезарядка | 45 с |
| Каст | 0.2 с |
| Открытие | с открытием подкласса Hewer (ур. 30/40/50) |

Изменён 2026-11-14: скорость передвижения +5% (было +15%).

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Skills; `Classes.md`

### Hold the Line!
**«Держать строй!»** · навык, подкласс Captain

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Captain |
| Вид | `AbilityKind.AreaBuff` |
| Эффект (текст в игре) | You and your allies within 8m get +15 physical and +15 magical damage reduction for 8s. |
| Величина | 15 |
| Длительность | 8 с |
| Радиус | 8 м |
| Эффект на себя/союзника | `StatusEffectKind.PhysicalReduction` |
| Второй эффект | `StatusEffectKind.MagicalReduction` 15 на 8 с |
| Флаги | `AbilityFlags.Shout` |
| Перезарядка | 40 с |
| Каст | 0.3 с |
| Открытие | с открытием подкласса Captain (ур. 30/40/50) |

Изменён 2026-11-14: +15 п. PDR и +15 п. MDR (было −15% любого урона).

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Skills; `Classes.md`

### Charge!
**«В атаку!»** · навык, подкласс Captain

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Captain |
| Вид | `AbilityKind.AreaBuff` |
| Эффект (текст в игре) | You and your allies within 8m attack 15% faster for 8s. |
| Величина | 15 |
| Длительность | 8 с |
| Радиус | 8 м |
| Эффект на себя/союзника | `StatusEffectKind.ActionSpeed` |
| Флаги | `AbilityFlags.Shout` |
| Перезарядка | 40 с |
| Каст | 0.3 с |
| Открытие | с открытием подкласса Captain (ур. 30/40/50) |

Навык класса Mercenary. Только для подкласса Captain.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Skills; `Classes.md`

### Banner
**Знамя** · навык, подкласс Captain

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Captain |
| Вид | `AbilityKind.Zone` |
| Эффект (текст в игре) | Plant your banner for 20s: allies within 5m of it get +3 to every attribute. |
| Величина | 3 |
| Радиус зоны | 5 м |
| Время зоны | 20 с |
| Эффект на себя/союзника | `StatusEffectKind.AllAttributes` |
| Зона | `ZoneKind.Banner` |
| Перезарядка | 60 с |
| Каст | 0.6 с |
| Открытие | с открытием подкласса Captain (ур. 30/40/50) |

Навык класса Mercenary. Только для подкласса Captain.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Skills; `Classes.md`

### Over Here!
**Русское имя: не задано** · навык, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Taunt` |
| Эффект (текст в игре) | Monsters within 8m go for you for 4s; every enemy within 8m deals 10% less physical damage for 6s. |
| Величина | 1 |
| Длительность | 4 с |
| Радиус | 8 м |
| Эффект на цели | `StatusEffectKind.PhysicalWeakness` 10 на 6 с |
| Флаги | `AbilityFlags.Shout` |
| Перезарядка | 30 с |
| Каст | 0.3 с |
| Открытие | с ур. 1 (слот Q; слот E — с ур. 10) |

Решение пользователя 2026-11-16: вместо замедления 20% — враги в 8 м наносят на 10% меньше физ. урона (`StatusEffectKind.PhysicalWeakness`, −10 п. п. бонуса физ. урона; аддитивное чтение — выбор агента). Стоит последним в списке: билды хранят навыки по индексу.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Skills; `Classes.md`

### Hardened
**Закалённый** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +10% max health. |
| Механика | `StatType.MaxHealth` 10 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Mercenary.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Plate Habit
**Привычка к латам** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | Heavy armor slows you half as much. |
| Механика | `PerkEffect.HeavyArmorTraining` 0.5 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Mercenary.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Used to Wounds
**Привычка к ранам** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | Bandages heal 30% more. |
| Механика | `PerkEffect.BandageHealing` 0.3 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Mercenary.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Head Down
**Русское имя: не задано** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +20% projectile damage reduction: arrows, bolts and thrown weapons. |
| Механика | `StatType.ProjectileReduction` 0.2 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

2026-11-16, вместо Drill Arms: пользователь заменил перк, имя и +20% — выбор агента.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Long Breath
**Русское имя: не задано** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +25% buff duration: the buffs and war cries of your skills last longer. |
| Механика | `StatType.BuffDuration` 0.25 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

2026-11-16, вместо Field Rations: не удлиняет Second Wind, зоны и эффекты на врагах. Чтение «от кастера» и число — выбор агента.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Steady Stance
**Твёрдая стойка** · перк, подкласс Shieldbearer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Shieldbearer |
| Эффект (текст в игре) | Your block slows you half as much and goes up 20% faster. |
| Механика | `PerkEffect.SteadyBlock` 0.5 + `PerkEffect.ShieldTraining` 0.2 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Shieldbearer (ур. 30/40/50) |

2026-11-16: влит Shield Drill (решение пользователя); множитель скорости в блоке 0,55 → 0,775. Доля 0.5 — выбор агента.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Ready Again
**Русское имя: не задано** · перк, подкласс Shieldbearer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Shieldbearer |
| Эффект (текст в игре) | +15% cooldown recovery: your skills come back sooner. |
| Механика | `StatType.CooldownRecovery` 15 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Shieldbearer (ур. 30/40/50) |

2026-11-16, на месте Shield Drill: идея перка — пользователя, имя и +15% — выбор агента. Shield Bash 16 → 13,9 с, Brace 30 → 26,1 с.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Counterblow
**Ответный удар** · перк, подкласс Shieldbearer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Shieldbearer |
| Эффект (текст в игре) | After a blocked hit your attacks are 25% faster for 2s. |
| Механика | `PerkEffect.Retaliation` 25 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Shieldbearer (ур. 30/40/50) |

Перк подкласса Shieldbearer.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Heavy Bones
**Тяжёлая кость** · перк, подкласс Shieldbearer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Shieldbearer |
| Эффект (текст в игре) | Nothing can knock you back. |
| Механика | `PerkEffect.KnockbackImmune` 1 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Shieldbearer (ур. 30/40/50) |

Пользователь оставил как есть (2026-11-16).

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Anything Sharp
**Чем попало** · перк, подкласс Hewer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Hewer |
| Эффект (текст в игре) | You can wield any weapon. |
| Механика | `PerkEffect.AnyWeapon` 1 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Hewer (ур. 30/40/50) |

Перк подкласса Hewer.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Light Step
**Лёгкий шаг** · перк, подкласс Hewer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Hewer |
| Эффект (текст в игре) | +15 move speed while you wear no plate. |
| Механика | `PerkEffect.LightStep` 15 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Hewer (ур. 30/40/50) |

Перк подкласса Hewer.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Onslaught
**Натиск** · перк, подкласс Hewer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Hewer |
| Эффект (текст в игре) | Each hit in a row on the same foe makes your attacks 5% faster, up to 25%. |
| Механика | `PerkEffect.Onslaught` 5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Hewer (ур. 30/40/50) |

Перк подкласса Hewer.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Quick Hands
**Быстрые руки** · перк, подкласс Hewer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Hewer |
| Эффект (текст в игре) | +5% action speed. |
| Механика | `StatType.ActionSpeed` 5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Hewer (ур. 30/40/50) |

Перк подкласса Hewer.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Under the Banner
**Под знаменем** · перк, подкласс Captain

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Captain |
| Эффект (текст в игре) | Allies within 6m get +15 armor. |
| Механика | `PerkEffect.BannerAura` 15 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Captain (ур. 30/40/50) |

Перк подкласса Captain.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Set the Example
**Пример для отряда** · перк, подкласс Captain

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Captain |
| Эффект (текст в игре) | Allies within 6m move 5% faster. |
| Механика | `PerkEffect.ExampleAura` 5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Captain (ур. 30/40/50) |

Перк подкласса Captain.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Battle Order
**Боевой порядок** · перк, подкласс Captain

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Captain |
| Эффект (текст в игре) | Allies within 6m deal 5% more damage. |
| Механика | `PerkEffect.FormationAura` 5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Captain (ур. 30/40/50) |

Перк подкласса Captain.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

### Voice
**Голос** · перк, подкласс Captain

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Captain |
| Эффект (текст в игре) | Your war cries reach 50% farther. |
| Механика | `PerkEffect.Voice` 0.5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Captain (ур. 30/40/50) |

Перк подкласса Captain.

**Источник:** `DungeonClassLibrary.cs` CreateMercenary() → Perks; `Classes.md`

## Librarian
**Библиотекарь** · класс (`Id = 1`)

| Параметр | Значение |
|---|---|
| Атрибуты (Сила / Живучесть / Дух / Знание / Ловкость / Проворство) | 6 / 7 / 16 / 15 / 11 / 9 |
| Сумма атрибутов | 64 |
| Роль | Caster |
| Играбелен | да (`IsPlayable = true`) |
| Подклассы | Flamer (Пламенник), Frostbinder (Стужник), Stormcaller (Громовник) |
| Разрешённое оружие (`WeaponClass`) | Staff, Spellbook, Torch |
| Стартовый набор | Spellbook, Magic Staff, Veinworker Hood, Campfire Kit, Bandage ×2, Torch |
| Любимое оружие | Magic Staff |
| Фокус каста | `CastFocus.Magic` |
| Навыков / заклинаний / перков | 3 / 11 / 17 |

Изгнанный библиотекарь Коллегии: одно колесо из пяти заклинаний, заряды возвращаются у костра. Хрупок в ближнем бою.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian(), `Classes.md` «Librarian», `Lore.md` «Библиотекарь»

### Flamer
**Пламенник** · подкласс Librarian

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 0` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Area damage and burning. Copied the funeral books of Mornheim: whom the vein would not take, the empire burned. |
| Навыки | нет |
| Заклинания | Fireball, Wall of Fire, Funeral Pyre |
| Перки | Hot Flame, Long Smoulder, Burnt Hands, Funeral Heat |

Подкласс класса Librarian.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Subclasses; `Lore.md`

### Frostbinder
**Стужник** · подкласс Librarian

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 1` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Control: slows and binds. Found the ice formulas the bone-scholars froze the dead with. |
| Навыки | нет |
| Заклинания | Ice Shard, Rime, Frozen Shackles |
| Перки | Piercing Cold, Brittleness, Rime on the Skin, Winter Memory |

Подкласс класса Librarian.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Subclasses; `Lore.md`

### Stormcaller
**Громовник** · подкласс Librarian

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 2` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Single targets and armor. Learned to call the sparks that crackle in the deep shafts before a Crumble. |
| Навыки | нет |
| Заклинания | Lightning, Chain Lightning, Thunderstorm |
| Перки | Dry Air, Iron Calls, Long Chain, Quick Word |

Подкласс класса Librarian.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Subclasses; `Lore.md`

### Spell Memory
**Русское имя: не задано** · навык-память (колесо заклинаний), общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.SpellMemory` |
| Эффект (текст в игре) | Hold to open the spell wheel and ready a spell; hold RMB with a staff or a spellbook in hand and release to cast. The centre of the wheel returns RMB to the weapon. |
| Перезарядка | нет |
| Открытие | с ур. 1 (слот Q; слот E — с ур. 10) |

Навык-память класса Librarian.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Skills; `Classes.md`

### Reread
**Перечитать** · навык, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.RestoreCharges` |
| Эффект (текст в игре) | Stand still leafing through the book for 5s, then every spell gets one charge back. |
| Величина | 1 |
| Канал | 5 с |
| Перезарядка | 120 с |
| Открытие | с ур. 1 (слот Q; слот E — с ур. 10) |

Навык класса Librarian.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Skills; `Classes.md`

### Concentration
**Сосредоточение** · навык, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | Cast spells 20% faster for 10s. |
| Величина | 20 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.CastSpeed` |
| Перезарядка | 60 с |
| Каст | 0.2 с |
| Открытие | с ур. 1 (слот Q; слот E — с ур. 10) |

Навык класса Librarian.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Skills; `Classes.md`

### Lantern
**Светоч** · заклинание, общее

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | A small light floats over your head for 60s and lights the way like a torch; both hands stay free. |
| Величина | 1 |
| Длительность | 60 с |
| Эффект на себя/союзника | `StatusEffectKind.Lightbearer` |
| Заряды | 3 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.6 с |
| Открытие | с ур. 1, через навык-память (колесо) |

Заклинание класса Librarian.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Spells; `Classes.md`

### Prickly Word
**Колючее слово** · заклинание, общее

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Projectile` |
| Эффект (текст в игре) | A bolt of raw force: 18 magical damage. |
| Величина | 18 |
| Стаггер | 0.1 с |
| Заряды | 6 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.6 с |
| Открытие | с ур. 1, через навык-память (колесо) |

Заклинание класса Librarian.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Spells; `Classes.md`

### Fireball
**Огненный шар** · заклинание, подкласс Flamer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Flamer |
| Вид | `AbilityKind.Projectile` |
| Эффект (текст в игре) | Explodes within 2m: 26 magical damage and burning for 3s. |
| Величина | 26 |
| Радиус | 2 м |
| Стаггер | 0.3 с |
| Эффект на цели | `StatusEffectKind.Burn` 9 на 3 с |
| Флаги | `AbilityFlags.Fire` |
| Заряды | 4 |
| Перезарядка | нет (на зарядах) |
| Каст | 1 с |
| Открытие | с открытием подкласса Flamer (ур. 30/40/50) |

Заклинание класса Librarian. Только для подкласса Flamer.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Spells; `Classes.md`

### Wall of Fire
**Огненная стена** · заклинание, подкласс Flamer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Flamer |
| Вид | `AbilityKind.Zone` |
| Эффект (текст в игре) | A 4m strip of fire on the marked spot for 6s: 10 magical damage a second and burning to whoever crosses it. |
| Радиус зоны | 4 м |
| Время зоны | 6 с |
| Тик зоны | 10 /с |
| Эффект на цели | `StatusEffectKind.Burn` 6 на 2 с |
| Зона | `ZoneKind.FireWall` |
| Флаги | `AbilityFlags.Fire` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 1.2 с |
| Открытие | с открытием подкласса Flamer (ур. 30/40/50) |

Заклинание класса Librarian. Только для подкласса Flamer.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Spells; `Classes.md`

### Funeral Pyre
**Погребальный костёр** · заклинание, подкласс Flamer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Flamer |
| Вид | `AbilityKind.Zone` |
| Эффект (текст в игре) | Marks 3m under the crosshair; after 1.5s a pillar of fire strikes it for 50 magical damage. |
| Величина | 50 |
| Радиус зоны | 3 м |
| Время зоны | 2.2 с |
| Задержка зоны | 1.5 с |
| Стаггер | 0.6 с |
| Эффект на цели | `StatusEffectKind.Burn` 10 на 3 с |
| Зона | `ZoneKind.Pyre` |
| Флаги | `AbilityFlags.Fire` |
| Заряды | 1 |
| Перезарядка | нет (на зарядах) |
| Каст | 1.4 с |
| Открытие | с открытием подкласса Flamer (ур. 30/40/50) |

Заклинание класса Librarian. Только для подкласса Flamer.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Spells; `Classes.md`

### Ice Shard
**Ледяной осколок** · заклинание, подкласс Frostbinder

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Frostbinder |
| Вид | `AbilityKind.Projectile` |
| Эффект (текст в игре) | A shard of ice: 18 magical damage and a 30% slow for 2s. |
| Величина | 18 |
| Эффект на цели | `StatusEffectKind.Slow` 30 на 2 с |
| Флаги | `AbilityFlags.Frost` |
| Заряды | 6 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.6 с |
| Открытие | с открытием подкласса Frostbinder (ур. 30/40/50) |

Заклинание класса Librarian. Только для подкласса Frostbinder.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Spells; `Classes.md`

### Rime
**Изморозь** · заклинание, подкласс Frostbinder

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Frostbinder |
| Вид | `AbilityKind.Zone` |
| Эффект (текст в игре) | 3m of frost under the crosshair for 6s: everyone in it is slowed by 40%. |
| Радиус зоны | 3 м |
| Время зоны | 6 с |
| Эффект на цели | `StatusEffectKind.Slow` 40 на 0.6 с |
| Зона | `ZoneKind.Frost` |
| Флаги | `AbilityFlags.Frost` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 1 с |
| Открытие | с открытием подкласса Frostbinder (ур. 30/40/50) |

Заклинание класса Librarian. Только для подкласса Frostbinder.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Spells; `Classes.md`

### Frozen Shackles
**Стылые оковы** · заклинание, подкласс Frostbinder

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Frostbinder |
| Вид | `AbilityKind.TargetEffect` |
| Эффект (текст в игре) | The one under the crosshair cannot move for 1.5s. |
| Эффект на цели | `StatusEffectKind.Root` 1 на 1.5 с |
| Флаги | `AbilityFlags.Frost` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |
| Открытие | с открытием подкласса Frostbinder (ур. 30/40/50) |

Заклинание класса Librarian. Только для подкласса Frostbinder.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Spells; `Classes.md`

### Lightning
**Молния** · заклинание, подкласс Stormcaller

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Stormcaller |
| Вид | `AbilityKind.ChainLightning` |
| Эффект (текст в игре) | An instant bolt up to 15m: 24 magical damage. |
| Величина | 24 |
| Дальность | 15 м |
| Стаггер | 0.15 с |
| Флаги | `AbilityFlags.Lightning` |
| Заряды | 5 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |
| Открытие | с открытием подкласса Stormcaller (ур. 30/40/50) |

Заклинание класса Librarian. Только для подкласса Stormcaller.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Spells; `Classes.md`

### Chain Lightning
**Цепная молния** · заклинание, подкласс Stormcaller

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Stormcaller |
| Вид | `AbilityKind.ChainLightning` |
| Эффект (текст в игре) | Strikes the target and leaps to the 2 nearest bodies within 5m, allies too: 20 magical damage, weaker each leap. |
| Величина | 20 |
| Радиус | 5 м |
| Дальность | 15 м |
| Число целей/ударов | 2 |
| Стаггер | 0.15 с |
| Флаги | `AbilityFlags.Lightning` |
| Заряды | 3 |
| Перезарядка | нет (на зарядах) |
| Каст | 1 с |
| Открытие | с открытием подкласса Stormcaller (ур. 30/40/50) |

Заклинание класса Librarian. Только для подкласса Stormcaller.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Spells; `Classes.md`

### Thunderstorm
**Гроза** · заклинание, подкласс Stormcaller

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Stormcaller |
| Вид | `AbilityKind.Zone` |
| Эффект (текст в игре) | 4m under the crosshair: for 4s four bolts strike random spots, 22 magical damage each. |
| Величина | 22 |
| Радиус зоны | 4 м |
| Время зоны | 4.2 с |
| Число целей/ударов | 4 |
| Стаггер | 0.4 с |
| Зона | `ZoneKind.Storm` |
| Флаги | `AbilityFlags.Lightning` |
| Заряды | 1 |
| Перезарядка | нет (на зарядах) |
| Каст | 1.5 с |
| Открытие | с открытием подкласса Stormcaller (ур. 30/40/50) |

Заклинание класса Librarian. Только для подкласса Stormcaller.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Spells; `Classes.md`

### Well-Read
**Начитанный** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +3 Knowledge. |
| Механика | `StatType.Knowledge` 3 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Librarian.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Firm Word
**Твёрдое слово** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +3 Spirit. |
| Механика | `StatType.Spirit` 3 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Librarian.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Frugal Word
**Скупое слово** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | 15% chance a spell does not spend its charge. |
| Механика | `PerkEffect.FrugalWord` 0.15 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Librarian.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Night Copyist
**Русское имя: не задано** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | Your torch lights 30% farther. |
| Механика | `PerkEffect.CatEye` 0.3 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Librarian.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Long Hours
**Русское имя: не задано** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +3 Vitality. |
| Механика | `StatType.Vitality` 3 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Librarian.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Hot Flame
**Жаркое пламя** · перк, подкласс Flamer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Flamer |
| Эффект (текст в игре) | +15% fire damage. |
| Механика | `PerkEffect.FireMastery` 0.15 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Flamer (ур. 30/40/50) |

Перк подкласса Flamer.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Long Smoulder
**Долгое тление** · перк, подкласс Flamer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Flamer |
| Эффект (текст в игре) | Your burning lasts 2s longer. |
| Механика | `PerkEffect.LongSmoulder` 2 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Flamer (ур. 30/40/50) |

Перк подкласса Flamer.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Burnt Hands
**Обожжённые руки** · перк, подкласс Flamer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Flamer |
| Эффект (текст в игре) | Your own fire hurts you 50% less. |
| Механика | `PerkEffect.BlastHabit` 0.5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Flamer (ур. 30/40/50) |

Перк подкласса Flamer.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Funeral Heat
**Погребальный жар** · перк, подкласс Flamer

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Flamer |
| Эффект (текст в игре) | A foe killed by your fire bursts into flame: 8 magical damage to everyone within 2m. |
| Механика | `PerkEffect.FuneralHeat` 8 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Flamer (ур. 30/40/50) |

Перк подкласса Flamer.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Piercing Cold
**Пробирающий холод** · перк, подкласс Frostbinder

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Frostbinder |
| Эффект (текст в игре) | Your slows are 15% stronger. |
| Механика | `PerkEffect.DeepCold` 0.15 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Frostbinder (ур. 30/40/50) |

Перк подкласса Frostbinder.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Brittleness
**Хрупкость** · перк, подкласс Frostbinder

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Frostbinder |
| Эффект (текст в игре) | Foes you slow take 10% more damage from everyone. |
| Механика | `PerkEffect.Brittle` 10 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Frostbinder (ур. 30/40/50) |

Перк подкласса Frostbinder.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Rime on the Skin
**Иней на коже** · перк, подкласс Frostbinder

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Frostbinder |
| Эффект (текст в игре) | +10% armor rating. |
| Механика | `PerkEffect.FrostSkin` 0.1 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Frostbinder (ур. 30/40/50) |

Перк подкласса Frostbinder.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Winter Memory
**Зимняя память** · перк, подкласс Frostbinder

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Frostbinder |
| Эффект (текст в игре) | +1 charge to every frost spell. |
| Механика | `PerkEffect.WinterMemory` 1 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Frostbinder (ур. 30/40/50) |

Перк подкласса Frostbinder.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Dry Air
**Сухой воздух** · перк, подкласс Stormcaller

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Stormcaller |
| Эффект (текст в игре) | +15% lightning damage. |
| Механика | `PerkEffect.DryAir` 0.15 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Stormcaller (ур. 30/40/50) |

Перк подкласса Stormcaller.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Iron Calls
**Железо зовёт** · перк, подкласс Stormcaller

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Stormcaller |
| Эффект (текст в игре) | +20% lightning damage to foes in plate. |
| Механика | `PerkEffect.IronCalls` 0.2 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Stormcaller (ур. 30/40/50) |

Перк подкласса Stormcaller.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Long Chain
**Длинная цепь** · перк, подкласс Stormcaller

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Stormcaller |
| Эффект (текст в игре) | Chain lightning leaps to one more body. |
| Механика | `PerkEffect.LongChain` 1 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Stormcaller (ур. 30/40/50) |

Перк подкласса Stormcaller.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

### Quick Word
**Быстрое слово** · перк, подкласс Stormcaller

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Stormcaller |
| Эффект (текст в игре) | Lightning spells are cast 15% faster. |
| Механика | `PerkEffect.QuickWord` 0.15 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Stormcaller (ур. 30/40/50) |

Перк подкласса Stormcaller.

**Источник:** `DungeonClassLibrary.cs` CreateLibrarian() → Perks; `Classes.md`

## Alchemist
**Алхимик** · класс (`Id = 2`)

| Параметр | Значение |
|---|---|
| Атрибуты (Сила / Живучесть / Дух / Знание / Ловкость / Проворство) | 10 / 11 / 9 / 13 / 10 / 11 |
| Сумма атрибутов | 64 |
| Роль | Support / Thrower |
| Играбелен | нет: `IsPlayable` не выставлен, в выборе персонажа помечен «class unavailable» |
| Подклассы | Physician (Лекарь), Bombardier (Подрывник), Mutagenist (Испытатель) |
| Разрешённое оружие (`WeaponClass`) | Sword, Mace, Dagger, Staff, Spear, Torch |
| Стартовый набор | Arming Sword, Potion of Healing ×2, Bandage ×2, Torch |
| Любимое оружие | не решено |
| Фокус каста | нет |
| Навыков / заклинаний / перков | 8 / 0 / 17 |

Выгнанный подмастерье гильдии алхимиков: варева из своей фляги и бросаемые колбы.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist(), `Classes.md` «Alchemist», `Lore.md` «Алхимик»

### Physician
**Лекарь** · подкласс Alchemist

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 0` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Support: heals the squad. Thrown out for treating convicts for free. |
| Навыки | Splash of Life, Fortifying Mix |
| Перки | Healthy Spirit, Generous Flask, Calm Hands, Pure Blood |

Подкласс класса Alchemist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Subclasses; `Lore.md`

### Bombardier
**Подрывник** · подкласс Alchemist

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 1` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Area damage with thrown flasks. Thrown out after he blew up his master's workshop. |
| Навыки | Blasting Flask, Fire Flask |
| Перки | Caustic Mix, Strong Charge, Wide Spread, Used to the Roar |

Подкласс класса Alchemist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Subclasses; `Lore.md`

### Mutagenist
**Испытатель** · подкласс Alchemist

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 2` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Fights himself, hardened by mixtures with side effects. Thrown out for experiments on himself. |
| Навыки | Bull's Blood, Quicksilver Mix |
| Перки | Accustomed, Double Dose, Sinewy, Buzz |

Подкласс класса Alchemist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Subclasses; `Lore.md`

### Healing Brew
**Целебный отвар** · навык, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Heal` |
| Эффект (текст в игре) | From your own flask: restore 20% of your health over 4s, walking slower while you drink. Not a potion. |
| Величина | 20 % здоровья |
| Длительность | 4 с |
| Второй эффект | `StatusEffectKind.Slow` 30 на 4 с |
| Перезарядка | 60 с |
| Каст | 0.3 с |
| Открытие | с ур. 1 (слот Q; слот E — с ур. 10) |

Навык класса Alchemist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Skills; `Classes.md`

### Invigorating Brew
**Бодрящий отвар** · навык, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | +3 Agility and +3 Dexterity for 20s; drunk on the move. |
| Величина | 3 |
| Длительность | 20 с |
| Эффект на себя/союзника | `StatusEffectKind.Agility` |
| Второй эффект | `StatusEffectKind.Dexterity` 3 на 20 с |
| Перезарядка | 75 с |
| Каст | 0.2 с |
| Открытие | с ур. 1 (слот Q; слот E — с ур. 10) |

Навык класса Alchemist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Skills; `Classes.md`

### Splash of Life
**Брызги жизни** · навык, подкласс Physician

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Physician |
| Вид | `AbilityKind.Throw` |
| Эффект (текст в игре) | Throw a flask in an arc: a healing pool 3m wide for 5s where you and your allies heal 4% of health a second; foes do not. |
| Радиус зоны | 3 м |
| Время зоны | 5 с |
| Тик зоны | 4 /с |
| Зона | `ZoneKind.HealPool` |
| Флаги | `AbilityFlags.Flask` |
| Перезарядка | 45 с |
| Каст | 0.2 с |
| Открытие | с открытием подкласса Physician (ур. 30/40/50) |

Навык класса Alchemist. Только для подкласса Physician.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Skills; `Classes.md`

### Fortifying Mix
**Укрепляющая смесь** · навык, подкласс Physician

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Physician |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | The ally under the crosshair within 2m (you when there is none): +3 Vitality and +15% armor for 20s. |
| Величина | 3 |
| Длительность | 20 с |
| Дальность | 2.5 м |
| Эффект на себя/союзника | `StatusEffectKind.Vitality` |
| Второй эффект | `StatusEffectKind.ArmorPercent` 15 на 20 с |
| Перезарядка | 60 с |
| Каст | 0.4 с |
| Открытие | с открытием подкласса Physician (ур. 30/40/50) |

Навык класса Alchemist. Только для подкласса Physician.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Skills; `Classes.md`

### Blasting Flask
**Гремучая склянка** · навык, подкласс Bombardier

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Bombardier |
| Вид | `AbilityKind.Throw` |
| Эффект (текст в игре) | Throw a flask that bursts on impact: 30 damage within 2.5m and everyone thrown away from the centre. Hits you and allies too. |
| Величина | 30 |
| Радиус | 2.5 м |
| Стаггер | 0.4 с |
| Отброс | 7 |
| Флаги | `AbilityFlags.Flask` |
| Перезарядка | 30 с |
| Каст | 0.2 с |
| Открытие | с открытием подкласса Bombardier (ур. 30/40/50) |

Навык класса Alchemist. Только для подкласса Bombardier.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Skills; `Classes.md`

### Fire Flask
**Огненная склянка** · навык, подкласс Bombardier

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Bombardier |
| Вид | `AbilityKind.Throw` |
| Эффект (текст в игре) | Throw a flask: a burning pool 2.5m wide for 5s that sets everyone in it ablaze and lights the place like a torch. |
| Радиус зоны | 2.5 м |
| Время зоны | 5 с |
| Тик зоны | 8 /с |
| Эффект на цели | `StatusEffectKind.Burn` 4 на 2 с |
| Зона | `ZoneKind.FirePool` |
| Флаги | `AbilityFlags.Flask`, `AbilityFlags.Fire` |
| Перезарядка | 40 с |
| Каст | 0.2 с |
| Открытие | с открытием подкласса Bombardier (ур. 30/40/50) |

Навык класса Alchemist. Только для подкласса Bombardier.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Skills; `Classes.md`

### Bull's Blood
**Бычья кровь** · навык, подкласс Mutagenist

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Mutagenist |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | +7 Strength for 15s, then -5 Agility for 10s. |
| Величина | 7 |
| Длительность | 15 с |
| Эффект на себя/союзника | `StatusEffectKind.BullBlood` |
| Второй эффект | `StatusEffectKind.Sluggish` 5 на 10 с |
| Флаги | `AbilityFlags.Mixture` |
| Перезарядка | 60 с |
| Каст | 0.2 с |
| Открытие | с открытием подкласса Mutagenist (ур. 30/40/50) |

Навык класса Alchemist. Только для подкласса Mutagenist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Skills; `Classes.md`

### Quicksilver Mix
**Ртутная смесь** · навык, подкласс Mutagenist

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Mutagenist |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | +15% action speed for 10s; you lose 1 health a second meanwhile (never below 1). |
| Величина | 15 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.Mercury` |
| Второй эффект | `StatusEffectKind.Drain` 1 на 10 с |
| Флаги | `AbilityFlags.Mixture` |
| Перезарядка | 45 с |
| Каст | 0.2 с |
| Открытие | с открытием подкласса Mutagenist (ур. 30/40/50) |

Навык класса Alchemist. Только для подкласса Mutagenist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Skills; `Classes.md`

### Potion Lore
**Знаток зелий** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | Potions last 30% longer. |
| Механика | `PerkEffect.PotionDuration` 0.3 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Alchemist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Provident
**Запасливый** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +1 potion in every stack. |
| Механика | `PerkEffect.PotionStack` 1 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Alchemist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Iron Stomach
**Крепкий желудок** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | Poison hurts you 50% less. |
| Механика | `PerkEffect.PoisonResistance` 0.5 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Alchemist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Reagent Sense
**Русское имя: не задано** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | Search chests and bodies 25% faster. |
| Механика | `PerkEffect.VeinExpert` 0.25 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Alchemist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Steady Pour
**Русское имя: не задано** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +3 Dexterity. |
| Механика | `StatType.Dexterity` 3 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Alchemist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Healthy Spirit
**Здоровый дух** · перк, подкласс Physician

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Physician |
| Эффект (текст в игре) | Allies within 6m get +3 Vitality. |
| Механика | `PerkEffect.VitalityAura` 3 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Physician (ур. 30/40/50) |

Перк подкласса Physician.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Generous Flask
**Щедрая склянка** · перк, подкласс Physician

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Physician |
| Эффект (текст в игре) | A healing potion you drink heals allies within 4m for half its effect. |
| Механика | `PerkEffect.GenerousFlask` 0.5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Physician (ур. 30/40/50) |

Перк подкласса Physician.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Calm Hands
**Спокойные руки** · перк, подкласс Physician

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Physician |
| Эффект (текст в игре) | Allies within 6m drink and bandage 20% faster. |
| Механика | `PerkEffect.CalmHandsAura` 20 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Physician (ур. 30/40/50) |

Перк подкласса Physician.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Pure Blood
**Чистая кровь** · перк, подкласс Physician

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Physician |
| Эффект (текст в игре) | Every heal of yours, on you or allies, cures poison. |
| Механика | `PerkEffect.PureBlood` 1 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Physician (ур. 30/40/50) |

Перк подкласса Physician.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Caustic Mix
**Едкая смесь** · перк, подкласс Bombardier

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Bombardier |
| Эффект (текст в игре) | Foes caught in your blast take 10% more damage from everyone for 4s. |
| Механика | `PerkEffect.CausticMix` 10 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Bombardier (ур. 30/40/50) |

Перк подкласса Bombardier.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Strong Charge
**Крепкий заряд** · перк, подкласс Bombardier

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Bombardier |
| Эффект (текст в игре) | +20% damage of your flasks, blast and fire. |
| Механика | `PerkEffect.StrongCharge` 0.2 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Bombardier (ур. 30/40/50) |

Перк подкласса Bombardier.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Wide Spread
**Широкий разлёт** · перк, подкласс Bombardier

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Bombardier |
| Эффект (текст в игре) | Your blasts and pools are 25% wider. |
| Механика | `PerkEffect.WideSpread` 0.25 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Bombardier (ур. 30/40/50) |

Перк подкласса Bombardier.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Used to the Roar
**Привычка к грохоту** · перк, подкласс Bombardier

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Bombardier |
| Эффект (текст в игре) | Your own blasts and fire hurt you 50% less (allies get no discount). |
| Механика | `PerkEffect.BlastHabit` 0.5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Bombardier (ур. 30/40/50) |

Перк подкласса Bombardier.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Accustomed
**Привыкший организм** · перк, подкласс Mutagenist

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Mutagenist |
| Эффект (текст в игре) | Side effects of your mixtures last half as long. |
| Механика | `PerkEffect.Accustomed` 0.5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Mutagenist (ур. 30/40/50) |

Перк подкласса Mutagenist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Double Dose
**Двойная доза** · перк, подкласс Mutagenist

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Mutagenist |
| Эффект (текст в игре) | Buffs of your mixtures last 50% longer. |
| Механика | `PerkEffect.DoubleDose` 0.5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Mutagenist (ур. 30/40/50) |

Перк подкласса Mutagenist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Sinewy
**Жилистый** · перк, подкласс Mutagenist

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Mutagenist |
| Эффект (текст в игре) | +3 Strength. |
| Механика | `StatType.Strength` 3 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Mutagenist (ур. 30/40/50) |

Перк подкласса Mutagenist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

### Buzz
**Раскачка** · перк, подкласс Mutagenist

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Mutagenist |
| Эффект (текст в игре) | While any of your mixtures works you take 15% less damage. |
| Механика | `PerkEffect.Buzz` 0.15 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Mutagenist (ур. 30/40/50) |

Перк подкласса Mutagenist.

**Источник:** `DungeonClassLibrary.cs` CreateAlchemist() → Perks; `Classes.md`

## Confessor
**Духовник** · класс (`Id = 3`)

| Параметр | Значение |
|---|---|
| Атрибуты (Сила / Живучесть / Дух / Знание / Ловкость / Проворство) | 11 / 10 / 15 / 11 / 8 / 9 |
| Сумма атрибутов | 64 |
| Роль | Healer / Frontline |
| Играбелен | да (`IsPlayable = true`) |
| Подклассы | Infirmarian (Лазаретник), Smiter (Каратель), Apostate (Безбожник) |
| Разрешённое оружие (`WeaponClass`) | Mace, Staff, Spellbook, Shield, Torch |
| Стартовый набор | Morning Star, Round Shield, Spellbook, Campfire Kit, Bandage ×2, Torch |
| Любимое оружие | Morning Star |
| Фокус каста | `CastFocus.Magic` |
| Навыков / заклинаний / перков | 4 / 15 / 18 |

Погребальщик Собора Упокоения: булава, щит и одно колесо молитв.

Round Shield в стартовом наборе Духовника оставлен решением пользователя (2026-11-16). Плоский Bonus Healing (`StatType.BonusHealing`) прибавляется к каждой магической лечащей молитве; лечение во времени получает его раз в 5 с.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor(), `Classes.md` «Confessor», `Lore.md` «Духовник»

### Infirmarian
**Лазаретник** · подкласс Confessor

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 0` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Heals and shelters the squad. Served the Cathedral's infirmary at the entrance; came down to bury fewer. |
| Навыки | нет |
| Заклинания | Healing Touch, Circle of Intercession, Blessing, Transfusion, Splint |
| Перки | Warm Hands, Shared Light, Patience, Last Rites |

До 2026-11-17 — Healer; имя Infirmarian / Лазаретник выбрал пользователь из списка.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Subclasses; `Lore.md`

### Smiter
**Каратель** · подкласс Confessor

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 1` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | A mace against the undead. A temple brother of the graveyard guard, sent down first when the seal broke. |
| Навыки | Hallowed Weapon |
| Заклинания | Sentence, Light of the Cathedral |
| Перки | Heavy Hand, Strength of Faith, Righteous Wrath, Bone Breaker |

Подкласс класса Confessor.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Subclasses; `Lore.md`

### Apostate
**Безбожник** · подкласс Confessor

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 2` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Curses, power paid with his own health. Heard the vein breathe and went to the Sleepers; his prayers are answered, but not by the Cathedral. |
| Навыки | нет |
| Заклинания | Wither, Curse, Dark Bolt |
| Перки | Lingering Curse, Louder in the Dark, Rot, Contagion |

Подкласс класса Confessor.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Subclasses; `Lore.md`

### Prayer Memory
**Русское имя: не задано** · навык-память (колесо молитв), общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.SpellMemory` |
| Эффект (текст в игре) | Hold to open the prayer wheel and ready a prayer; hold RMB with a spellbook or a staff in hand and release to cast. The centre of the wheel returns RMB to the weapon. |
| Перезарядка | нет |
| Открытие | с ур. 1 (слот Q; слот E — с ур. 10) |

Навык-память класса Confessor.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Skills; `Classes.md`

### Psalm by Heart
**Псалом наизусть** · навык, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.QuickCast` |
| Эффект (текст в игре) | Your next prayer within 10s is read at once. |
| Длительность | 10 с |
| Перезарядка | 45 с |
| Каст | 0.2 с |
| Открытие | с ур. 1 (слот Q; слот E — с ур. 10) |

2026-11-16, вместо Rosary: выбор пользователя из списка; числа — выбор агента.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Skills; `Classes.md`

### Absolution
**Отпущение** · навык, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Cleanse` |
| Эффект (текст в игре) | Lift slow, burn, poison and curse off yourself and allies within 3m. |
| Радиус | 3 м |
| Перезарядка | 45 с |
| Каст | 0.4 с |
| Открытие | с ур. 1 (слот Q; слот E — с ур. 10) |

2026-11-16, вместо Holy Water (`AbilityKind.Cleanse`): Root, Silence, Vulnerable, Weakened и побочки микстур не снимает. Числа и список эффектов — выбор агента.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Skills; `Classes.md`

### Hallowed Weapon
**Освящённое оружие** · навык, подкласс Smiter

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Smiter |
| Вид | `AbilityKind.WeaponEnchant` |
| Эффект (текст в игре) | For 7s your weapon hits deal 6 more magical damage of light, twice that to the undead. |
| Величина | 6 |
| Длительность | 7 с |
| Эффект на себя/союзника | `StatusEffectKind.HolyWeapon` |
| Флаги | `AbilityFlags.Holy` |
| Перезарядка | 28 с |
| Каст | 0.3 с |
| Открытие | с открытием подкласса Smiter (ур. 30/40/50) |

Только Smiter, аналог Smite из DaD (`AbilityKind.WeaponEnchant`).

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Skills; `Classes.md`

### Minor Healing
**Малое исцеление** · молитва, общая

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Heal` |
| Эффект (текст в игре) | The ally under the crosshair within 10m (or you): 15 health at once. |
| Величина | 15 |
| Дальность | 10 м |
| Флаги | `AbilityFlags.Healing` |
| Заряды | 4 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.5 с |
| Открытие | с ур. 1, через навык-память (колесо) |

Молитва класса Confessor.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Spells; `Classes.md`

### Rest
**Упокой** · молитва, общая

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.TargetEffect` |
| Эффект (текст в игре) | A strike of light at the one under the crosshair within 15m: 11 magical damage, double to the undead. |
| Величина | 22 |
| Дальность | 15 м |
| Стаггер | 0.2 с |
| Флаги | `AbilityFlags.Holy`, `AbilityFlags.HalfVsLiving` |
| Заряды | 5 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |
| Открытие | с ур. 1, через навык-память (колесо) |

2026-11-17: механика прежняя (Magnitude 22 + `HalfVsLiving` = 11 по живым, 22 по нежити), только новое описание.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Spells; `Classes.md`

### Healing Touch
**Целебное касание** · молитва, подкласс Infirmarian

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Infirmarian |
| Вид | `AbilityKind.HealingTouch` |
| Эффект (текст в игре) | Hold: lay hands on the ally under the crosshair within 1.5m and heal him 2% of health a second for as long as you hold, standing still. Breaks if he steps away. |
| Величина | 2 % здоровья |
| Дальность | 1.5 м |
| Флаги | `AbilityFlags.Healing` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 1 с |
| Открытие | с открытием подкласса Infirmarian (ур. 30/40/50) |

2026-11-17, спецификация пользователя (1,5 м, удержание без лимита, 2%/с, 2 заряда); каст 1 с, пульс 0,5 с, допуск 0,5 м, только союзник — выбор агента. `AbilityKind.HealingTouch`.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Spells; `Classes.md`

### Circle of Intercession
**Круг заступничества** · молитва, подкласс Infirmarian

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Infirmarian |
| Вид | `AbilityKind.Zone` |
| Эффект (текст в игре) | A 3m circle around you for 6s: allies in it heal 4 health a second. |
| Радиус зоны | 3 м |
| Время зоны | 6 с |
| Тик зоны | 4 /с |
| Зона | `ZoneKind.Sanctuary` |
| Флаги | `AbilityFlags.Healing` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 1.2 с |
| Открытие | с открытием подкласса Infirmarian (ур. 30/40/50) |

Молитва класса Confessor. Только для подкласса Infirmarian.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Spells; `Classes.md`

### Blessing
**Благословение** · молитва, подкласс Infirmarian

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Infirmarian |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | The ally under the crosshair (or you): +2 to every attribute for 30s. |
| Величина | 2 |
| Длительность | 30 с |
| Дальность | 15 м |
| Эффект на себя/союзника | `StatusEffectKind.AllAttributes` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |
| Открытие | с открытием подкласса Infirmarian (ур. 30/40/50) |

Молитва класса Confessor. Только для подкласса Infirmarian.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Spells; `Classes.md`

### Sentence
**Приговор** · молитва, подкласс Smiter

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Smiter |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | Your next weapon hit within 10s stuns for 1s. |
| Величина | 1 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.Judgement` |
| Заряды | 3 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.5 с |
| Открытие | с открытием подкласса Smiter (ур. 30/40/50) |

Молитва класса Confessor. Только для подкласса Smiter.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Spells; `Classes.md`

### Light of the Cathedral
**Свет Собора** · молитва, подкласс Smiter

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Smiter |
| Вид | `AbilityKind.AreaDamage` |
| Эффект (текст в игре) | A flash 3m around you: everyone in it takes 18 magical damage of light; the undead take double and are slowed by 20% for 2s. |
| Величина | 36 |
| Радиус | 3 м |
| Стаггер | 0.3 с |
| Эффект на цели | `StatusEffectKind.Slow` 20 на 2 с |
| Флаги | `AbilityFlags.Holy`, `AbilityFlags.HalfVsLiving`, `AbilityFlags.UndeadHitEffect` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |
| Открытие | с открытием подкласса Smiter (ур. 30/40/50) |

Молитва класса Confessor. Только для подкласса Smiter.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Spells; `Classes.md`

### Wither
**Иссушение** · молитва, подкласс Apostate

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Apostate |
| Вид | `AbilityKind.TargetEffect` |
| Эффект (текст в игре) | The one under the crosshair within 15m loses 24 health over 6s; you heal for half of it. |
| Величина | 24 |
| Длительность | 6 с |
| Дальность | 15 м |
| Вампиризм | 0.5 |
| Флаги | `AbilityFlags.Dark` |
| Заряды | 3 |
| Перезарядка | нет (на зарядах) |
| Каст | 1.2 с |
| Открытие | с открытием подкласса Apostate (ур. 30/40/50) |

Молитва класса Confessor. Только для подкласса Apostate.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Spells; `Classes.md`

### Curse
**Проклятие** · молитва, подкласс Apostate

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Apostate |
| Вид | `AbilityKind.TargetEffect` |
| Эффект (текст в игре) | The one under the crosshair: -3 to every attribute for 10s, and cursed. |
| Дальность | 20 м |
| Эффект на цели | `StatusEffectKind.Cursed` 3 на 10 с |
| Флаги | `AbilityFlags.Dark`, `AbilityFlags.Curse` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |
| Открытие | с открытием подкласса Apostate (ур. 30/40/50) |

Молитва класса Confessor. Только для подкласса Apostate.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Spells; `Classes.md`

### Dark Bolt
**Русское имя: не задано** · молитва, подкласс Apostate

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Apostate |
| Вид | `AbilityKind.Projectile` |
| Эффект (текст в игре) | A bolt of darkness: 18 magical damage, half as much again to the cursed. |
| Величина | 18 |
| Стаггер | 0.1 с |
| Флаги | `AbilityFlags.Dark`, `AbilityFlags.CursedBonus` |
| Заряды | 3 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |
| Открытие | с открытием подкласса Apostate (ур. 30/40/50) |

2026-11-17, вместо Whisper of the Sleeper (выбор пользователя), бонус по проклятым через `AbilityFlags.CursedBonus`; числа — выбор агента.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Spells; `Classes.md`

### Holy Light
**Русское имя: не задано** · молитва, общая

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Zone` |
| Эффект (текст в игре) | A warm orb of light hangs over the spot under the crosshair within 15m for 60s. |
| Дальность | 15 м |
| Радиус зоны | 1 м |
| Время зоны | 60 с |
| Зона | `ZoneKind.HolyLight` |
| Флаги | `AbilityFlags.Holy` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.6 с |
| Открытие | с ур. 1, через навык-память (колесо) |

2026-11-17, общая молитва (`ZoneKind.HolyLight`); числа — выбор агента; звук — временная копия, нарисованной иконки нет.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Spells; `Classes.md`

### Bind
**Русское имя: не задано** · молитва, общая

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.TargetEffect` |
| Эффект (текст в игре) | The one under the crosshair within 15m cannot take a step for 1.5s. |
| Дальность | 15 м |
| Эффект на цели | `StatusEffectKind.Root` 1 на 1.5 с |
| Флаги | `AbilityFlags.Holy` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |
| Открытие | с ур. 1, через навык-память (колесо) |

2026-11-17, общая молитва (Root); числа — выбор агента.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Spells; `Classes.md`

### Holy Bolt
**Русское имя: не задано** · молитва, общая

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Projectile` |
| Эффект (текст в игре) | A bolt of light: 15 magical damage; it throws the undead back. |
| Величина | 15 |
| Стаггер | 0.1 с |
| Отброс | 4 |
| Флаги | `AbilityFlags.Holy` |
| Заряды | 4 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.6 с |
| Открытие | с ур. 1, через навык-память (колесо) |

2026-11-17, общая молитва; снаряды света отбрасывают только нежить. Числа — выбор агента.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Spells; `Classes.md`

### Transfusion
**Переливание** · молитва, подкласс Infirmarian

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Infirmarian |
| Вид | `AbilityKind.Transfusion` |
| Эффект (текст в игре) | The ally under the crosshair within 10m gets 30 health; you give 15 of your own. Nothing happens without an ally. |
| Величина | 30 |
| Дальность | 10 м |
| Флаги | `AbilityFlags.Healing` |
| Заряды | 3 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |
| Открытие | с открытием подкласса Infirmarian (ур. 30/40/50) |

2026-11-17, выбор пользователя; без союзника заряд не тратится (`AbilityKind.Transfusion`). Заряды — выбор агента.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Spells; `Classes.md`

### Splint
**Шина** · молитва, подкласс Infirmarian

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Infirmarian |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | The ally under the crosshair within 15m (or you): slows and roots fall off and cannot hold him for 8s. |
| Величина | 1 |
| Длительность | 8 с |
| Дальность | 15 м |
| Эффект на себя/союзника | `StatusEffectKind.Splint` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.6 с |
| Открытие | с открытием подкласса Infirmarian (ур. 30/40/50) |

2026-11-17, выбор пользователя (`StatusEffectKind.Splint`). Заряды и длительность — выбор агента.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Spells; `Classes.md`

### Firm Faith
**Твёрдая вера** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +5 Spirit, -2 Strength. |
| Механика | `StatType.Spirit` 5, `StatType.Strength` -2 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

2026-11-17, числа пользователя (было +3 Spirit).

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Requiem
**Отпевание** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | The undead deal you 25% less damage. |
| Механика | `PerkEffect.Requiem` 0.25 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

2026-11-17, числа пользователя: режет входящий урон от нежити (было +15% урона по нежити).

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Pilgrim
**Паломник** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | A spellbook or a staff in hand slows your walk half as much. |
| Механика | `PerkEffect.Pilgrim` 0.5 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

2026-11-17, идея пользователя (вместо Altar Boy), `PerkEffect.Pilgrim` 0.5.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Scourge
**Бичевание** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | You take 3 less damage from any source, but never less than 1; a burn or a poison loses 3 of its whole damage. |
| Механика | `StatType.FlatReduction` 3 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

2026-11-16 как Hair Shirt, переименован 2026-11-17 (имя выбрал пользователь). Механика DaD-like Perseverance выбрана пользователем; 3, нижний порог 1 и правило для горения/яда — выбор агента. С 2026-12-02 параметр Flat Reduction не показывается в листе персонажа, перк оставлен.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Clean Conscience
**Русское имя: не задано** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +20% debuff reduction: slows, burns, poisons, curses and other harmful effects on you end sooner. |
| Механика | `StatType.DebuffReduction` 0.2 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

2026-11-16, вместо Night Vigil: тип перка выбрал пользователь, имя и +20% — выбор агента (`StatType.DebuffReduction`).

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Warm Hands
**Тёплые руки** · перк, подкласс Infirmarian

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Infirmarian |
| Эффект (текст в игре) | +5 bonus healing. |
| Механика | `StatType.BonusHealing` 5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Infirmarian (ур. 30/40/50) |

2026-11-17: +5 Bonus Healing (пользователь: «5 магического лечения»; было +20% лечения).

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Shared Light
**Русское имя: не задано** · перк, подкласс Infirmarian

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Infirmarian |
| Эффект (текст в игре) | Healing an ally heals you for your bonus healing too. |
| Механика | `PerkEffect.SharedLight` 1 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Infirmarian (ур. 30/40/50) |

2026-11-17, вместо Shroud.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Patience
**Терпение** · перк, подкласс Infirmarian

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Infirmarian |
| Эффект (текст в игре) | +1 charge to healing prayers. |
| Механика | `PerkEffect.Patience` 1 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Infirmarian (ур. 30/40/50) |

Перк подкласса Infirmarian.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Last Rites
**Последний обряд** · перк, подкласс Infirmarian

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Infirmarian |
| Эффект (текст в игре) | +5 bonus healing on targets below 25% health. |
| Механика | `PerkEffect.LastRites` 5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Infirmarian (ур. 30/40/50) |

В Classes.md: +5 ниже 25% (было +10 ниже 30%, до того +30%).

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Heavy Hand
**Тяжёлая рука** · перк, подкласс Smiter

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Smiter |
| Эффект (текст в игре) | +10% damage with blunt weapons. |
| Механика | `PerkEffect.HeavyHand` 0.1 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Smiter (ур. 30/40/50) |

Перк подкласса Smiter.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Strength of Faith
**Крепость веры** · перк, подкласс Smiter

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Smiter |
| Эффект (текст в игре) | +5 Strength, -2 Knowledge. |
| Механика | `StatType.Strength` 5, `StatType.Knowledge` -2 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Smiter (ур. 30/40/50) |

Перк подкласса Smiter.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Righteous Wrath
**Праведный гнев** · перк, подкласс Smiter

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Smiter |
| Эффект (текст в игре) | After you take physical damage your next weapon attack deals 15% more physical damage (at most once in 12s). |
| Механика | `PerkEffect.RighteousWrath` 15 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Smiter (ур. 30/40/50) |

Перк подкласса Smiter.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Bone Breaker
**Русское имя: не задано** · перк, подкласс Smiter

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Smiter |
| Эффект (текст в игре) | Your weapon hits deal 15% more physical damage to the undead. |
| Механика | `PerkEffect.BoneBreaker` 0.15 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Smiter (ур. 30/40/50) |

Перк подкласса Smiter.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Lingering Curse
**Русское имя: не задано** · перк, подкласс Apostate

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Apostate |
| Эффект (текст в игре) | Your curses last 50% longer. |
| Механика | `PerkEffect.LingeringCurse` 0.5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Apostate (ур. 30/40/50) |

2026-11-17, вместо Blood Prayer (выбор пользователя); +50% — выбор агента.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Louder in the Dark
**Громче во тьме** · перк, подкласс Apostate

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Apostate |
| Эффект (текст в игре) | While below half health your prayers deal 15% more damage. |
| Механика | `PerkEffect.DarkVoice` 0.15 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Apostate (ур. 30/40/50) |

Перк подкласса Apostate.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Rot
**Порча** · перк, подкласс Apostate

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Apostate |
| Эффект (текст в игре) | Foes you curse lose 10% physical and 10% magical damage reduction. |
| Механика | `PerkEffect.Rot` 10 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Apostate (ур. 30/40/50) |

2026-11-17, спецификация пользователя: −10 PDR / −10 MDR (`StatusEffectKind.Rotting`, снимается очищением, действует и на монстров).

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Contagion
**Русское имя: не задано** · перк, подкласс Apostate

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Apostate |
| Эффект (текст в игре) | When you kill a cursed foe, the curse jumps with the time it had left to the nearest foe within 6m. |
| Механика | `PerkEffect.Contagion` 6 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Apostate (ур. 30/40/50) |

2026-11-17, вместо Take Back: срабатывает только на убийство кастером — упрощение агента.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

### Iron Vestments
**Русское имя: не задано** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | You can wear plate armor. |
| Механика | `PerkEffect.PlateWear` 1 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Добавлен 2026-11-17 в конец списка (перки хранятся битовой маской по индексу). Без него Духовник лат не носит.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor() → Perks; `Classes.md`

## Huntsman
**Ловчий** · класс (`Id = 4`)

| Параметр | Значение |
|---|---|
| Атрибуты (Сила / Живучесть / Дух / Знание / Ловкость / Проворство) | 8 / 9 / 6 / 11 / 15 / 15 |
| Сумма атрибутов | 64 |
| Роль | Ranged / Trapper |
| Играбелен | нет: `IsPlayable` не выставлен, в выборе персонажа помечен «class unavailable» |
| Подклассы | Marksman (Стрелок), Tracker (Следопыт), Trapper (Капканщик) |
| Разрешённое оружие (`WeaponClass`) | Bow, Crossbow, Sword, Spear, Torch |
| Стартовый набор | Crossbow, Arming Sword, Veinworker Hood, Throwing Knife ×2, Bandage ×2, Torch, Crossbow Bolts ×20 (в сумке) |
| Любимое оружие | луки и арбалеты |
| Фокус каста | нет |
| Навыков / заклинаний / перков | 8 / 0 / 17 |

Охотник из мёртвых лесов: арбалет и лук, меч на крайний случай. Без магии.

Из луков в игре есть Recurve Bow.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman(), `Classes.md` «Huntsman», `Lore.md` «Ловчий»

### Marksman
**Стрелок** · подкласс Huntsman

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 0` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Damage from afar. The last hunter of his village. |
| Навыки | Armor-Piercing, Pin Down |
| Перки | Taut String, Long Shot, Finishing Shot, Steady Hand |

Подкласс класса Huntsman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Subclasses; `Lore.md`

### Tracker
**Следопыт** · подкласс Huntsman

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 1` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Scouting and support, walks first. Led hunts for the lords while there was anything to hunt. |
| Навыки | Flare Arrow, Tracking |
| Перки | Cat's Eye, Trap Sense, Vein Expert, Hunter's Mark |

Подкласс класса Huntsman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Subclasses; `Lore.md`

### Trapper
**Капканщик** · подкласс Huntsman

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 2` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Control. Set snares for wolves; now traps for the dead. |
| Навыки | Hunting Trap, Hunting Net |
| Перки | Heavy Jaws, Poisoned Teeth, Iron Stock, Prey in the Snare |

Подкласс класса Huntsman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Subclasses; `Lore.md`

### Exhale
**Выдох** · навык, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | Your next shot within 10s deals 50% more damage. |
| Величина | 50 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.Exhale` |
| Перезарядка | 30 с |
| Каст | 0.15 с |
| Открытие | с ур. 1 (слот Q; слот E — с ур. 10) |

Навык класса Huntsman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Skills; `Classes.md`

### Full Quiver
**Полный колчан** · навык, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | Draw bows and reload crossbows 30% faster for 8s. |
| Величина | 30 |
| Длительность | 8 с |
| Эффект на себя/союзника | `StatusEffectKind.QuickReload` |
| Перезарядка | 60 с |
| Каст | 0.15 с |
| Открытие | с ур. 1 (слот Q; слот E — с ур. 10) |

Навык класса Huntsman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Skills; `Classes.md`

### Armor-Piercing
**Бронебойный** · навык, подкласс Marksman

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Marksman |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | Your next shot within 10s ignores armor. |
| Величина | 1 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.PiercingShot` |
| Перезарядка | 40 с |
| Каст | 0.15 с |
| Открытие | с открытием подкласса Marksman (ур. 30/40/50) |

Навык класса Huntsman. Только для подкласса Marksman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Skills; `Classes.md`

### Pin Down
**Пригвоздить** · навык, подкласс Marksman

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Marksman |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | Your next shot within 10s slows the target by 40% for 3s. |
| Величина | 40 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.PinningShot` |
| Перезарядка | 30 с |
| Каст | 0.15 с |
| Открытие | с открытием подкласса Marksman (ур. 30/40/50) |

Навык класса Huntsman. Только для подкласса Marksman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Skills; `Classes.md`

### Flare Arrow
**Осветительная стрела** · навык, подкласс Tracker

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Tracker |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | Your next shot within 10s burns where it lands and lights the place like a torch for 15s. |
| Величина | 1 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.FlareShot` |
| Перезарядка | 30 с |
| Каст | 0.15 с |
| Открытие | с открытием подкласса Tracker (ур. 30/40/50) |

Навык класса Huntsman. Только для подкласса Tracker.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Skills; `Classes.md`

### Tracking
**Выслеживание** · навык, подкласс Tracker

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Tracker |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | For 8s you see the silhouettes of foes through walls within 15m. |
| Величина | 15 |
| Длительность | 8 с |
| Эффект на себя/союзника | `StatusEffectKind.Tracking` |
| Перезарядка | 60 с |
| Каст | 0.3 с |
| Открытие | с открытием подкласса Tracker (ур. 30/40/50) |

Навык класса Huntsman. Только для подкласса Tracker.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Skills; `Classes.md`

### Hunting Trap
**Капкан** · навык, подкласс Trapper

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Trapper |
| Вид | `AbilityKind.Spawn` |
| Эффект (текст в игре) | Set a trap at your feet: the first to step in (not you; allies too) takes 15 damage and cannot move for 2s. Up to 2 at once. |
| Радиус | 0.9 м |
| Перезарядка | 20 с |
| Каст | 0.8 с |
| Открытие | с открытием подкласса Trapper (ур. 30/40/50) |

Ставит префаб `HuntingTrap` (собирается `DungeonContentBuilder`).

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Skills; `Classes.md`

### Hunting Net
**Ловчая сеть** · навык, подкласс Trapper

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Trapper |
| Вид | `AbilityKind.Throw` |
| Эффект (текст в игре) | Throw a weighted net: the one it hits is slowed by 50% for 3s. |
| Величина | 2 |
| Эффект на цели | `StatusEffectKind.Slow` 50 на 3 с |
| Перезарядка | 40 с |
| Каст | 0.2 с |
| Открытие | с открытием подкласса Trapper (ур. 30/40/50) |

Навык класса Huntsman. Только для подкласса Trapper.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Skills; `Classes.md`

### Beast Habit
**Звериная повадка** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +10% damage to monsters (not to players). |
| Механика | `PerkEffect.BeastHabit` 0.1 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Huntsman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Knack
**Сноровка** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | Draw bows and reload crossbows 15% faster. |
| Механика | `StatType.ReloadSpeed` 15 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Huntsman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Forest Hardened
**Лесная закалка** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +3 Agility. |
| Механика | `StatType.Agility` 3 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Huntsman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Lean Winters
**Русское имя: не задано** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +3 Vitality. |
| Механика | `StatType.Vitality` 3 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Huntsman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Clean Kill
**Русское имя: не задано** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +10% damage of ranged hits on the head. |
| Механика | `StatType.HeadshotDamage` 0.1 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Huntsman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Taut String
**Тугая тетива** · перк, подкласс Marksman

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Marksman |
| Эффект (текст в игре) | +15% damage of ranged weapons. |
| Механика | `StatType.RangedDamageBonus` 0.15 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Marksman (ур. 30/40/50) |

Перк подкласса Marksman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Long Shot
**Дальний бой** · перк, подкласс Marksman

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Marksman |
| Эффект (текст в игре) | Shots hit harder with distance, up to +20% at 20m and beyond. |
| Механика | `PerkEffect.LongShot` 0.2 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Marksman (ур. 30/40/50) |

Перк подкласса Marksman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Finishing Shot
**Добор** · перк, подкласс Marksman

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Marksman |
| Эффект (текст в игре) | +20% damage to targets below 30% health. |
| Механика | `PerkEffect.FinishOff` 0.2 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Marksman (ур. 30/40/50) |

Перк подкласса Marksman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Steady Hand
**Твёрдая рука** · перк, подкласс Marksman

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Marksman |
| Эффект (текст в игре) | +3 Dexterity. |
| Механика | `StatType.Dexterity` 3 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Marksman (ур. 30/40/50) |

Перк подкласса Marksman.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Cat's Eye
**Кошачий глаз** · перк, подкласс Tracker

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Tracker |
| Эффект (текст в игре) | Your torch lights 50% farther. |
| Механика | `PerkEffect.CatEye` 0.5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Tracker (ур. 30/40/50) |

Перк подкласса Tracker.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Trap Sense
**Глаз на ловушки** · перк, подкласс Tracker

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Tracker |
| Эффект (текст в игре) | Traps hurt you 50% less. |
| Механика | `PerkEffect.TrapSense` 0.5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Tracker (ур. 30/40/50) |

Перк подкласса Tracker.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Vein Expert
**Знаток жилы** · перк, подкласс Tracker

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Tracker |
| Эффект (текст в игре) | Search chests and bodies 30% faster. |
| Механика | `PerkEffect.VeinExpert` 0.3 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Tracker (ур. 30/40/50) |

Перк подкласса Tracker.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Hunter's Mark
**Метка** · перк, подкласс Tracker

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Tracker |
| Эффект (текст в игре) | Your hits mark the target for 5s: everyone deals 10% more damage to it. |
| Механика | `PerkEffect.HuntersMark` 10 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Tracker (ур. 30/40/50) |

Перк подкласса Tracker.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Heavy Jaws
**Тяжёлые челюсти** · перк, подкласс Trapper

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Trapper |
| Эффект (текст в игре) | Your trap holds 1s longer. |
| Механика | `PerkEffect.HeavyJaws` 1 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Trapper (ур. 30/40/50) |

Перк подкласса Trapper.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Poisoned Teeth
**Отравленные зубья** · перк, подкласс Trapper

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Trapper |
| Эффект (текст в игре) | Whoever steps into your trap is poisoned for 4s. |
| Механика | `PerkEffect.PoisonTeeth` 4 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Trapper (ур. 30/40/50) |

Перк подкласса Trapper.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Iron Stock
**Запас железа** · перк, подкласс Trapper

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Trapper |
| Эффект (текст в игре) | +1 trap on the ground at once. |
| Механика | `PerkEffect.IronStock` 1 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Trapper (ур. 30/40/50) |

Перк подкласса Trapper.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

### Prey in the Snare
**Добыча в силке** · перк, подкласс Trapper

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Trapper |
| Эффект (текст в игре) | +15% damage to rooted and slowed targets. |
| Механика | `PerkEffect.SnaredPrey` 0.15 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Trapper (ур. 30/40/50) |

Перк подкласса Trapper.

**Источник:** `DungeonClassLibrary.cs` CreateHuntsman() → Perks; `Classes.md`

## Knave
**Плут** · класс (`Id = 5`)

| Параметр | Значение |
|---|---|
| Атрибуты (Сила / Живучесть / Дух / Знание / Ловкость / Проворство) | 8 / 8 / 6 / 10 / 16 / 16 |
| Сумма атрибутов | 64 |
| Роль | Assassin / Poisoner |
| Играбелен | да (`IsPlayable = true`) |
| Подклассы | Assassin (Убийца), Poisoner (Отравитель), Thrower (Метатель) |
| Разрешённое оружие (`WeaponClass`) | Sword, Dagger, Crossbow, Bow, Spear, Torch |
| Стартовый набор | Arming Sword, Veinworker Hood, Throwing Knife ×2, Lockpick, Bandage ×2, Torch |
| Любимое оружие | кинжал (на 2026-11-03 «ещё не сделан»; сейчас в игре есть Misericorde и Poniard) |
| Фокус каста | нет |
| Навыков / заклинаний / перков | 8 / 0 / 17 |

Расхититель могил: яды, ножи, удар в спину. Стелса в игре нет.

**Источник:** `DungeonClassLibrary.cs` CreateKnave(), `Classes.md` «Knave», `Lore.md` «Плут»

### Assassin
**Убийца** · подкласс Knave

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 0` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | One target: open it fast, finish it fast. Cut churchyard watchmen at night. |
| Навыки | Open Up, Finish Him |
| Перки | First Blood, Short Blade, For the Throat, Clean Work |

Подкласс класса Knave.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Subclasses; `Lore.md`

### Poisoner
**Отравитель** · подкласс Knave

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 1` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Lingering damage and weakness with poison. Poisoned rats in the crypts, then rival grave robbers. |
| Навыки | Venom Bubble, Dead Root |
| Перки | Thick Venom, Caustic Venom, Weakness, Rotten Blood |

Подкласс класса Knave.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Subclasses; `Lore.md`

### Thrower
**Метатель** · подкласс Knave

| Параметр | Значение |
|---|---|
| Индекс | `Subclass = 2` |
| Открытие | ур. 30 / 40 / 50 — по одному, порядок выбирает игрок |
| Описание в игре | Damage with belt knives and axes. Hit the watchdogs with knives over the churchyard fence. |
| Навыки | Spare Knife, Knife Fan |
| Перки | Bundle of Knives, True Throw, Quick Hand, Oiled Blades |

Подкласс класса Knave.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Subclasses; `Lore.md`

### Blade Venom
**Яд на клинок** · навык, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | For 20s your weapon hits poison the target for 3s. |
| Величина | 3 |
| Длительность | 20 с |
| Эффект на себя/союзника | `StatusEffectKind.VenomBlade` |
| Перезарядка | 50 с |
| Каст | 0.3 с |
| Открытие | с ур. 1 (слот Q; слот E — с ур. 10) |

Навык класса Knave.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Skills; `Classes.md`

### Take to Your Heels
**Ноги в руки** · навык, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | +20% move speed for 6s. |
| Величина | 20 |
| Длительность | 6 с |
| Эффект на себя/союзника | `StatusEffectKind.Haste` |
| Перезарядка | 45 с |
| Каст | 0.1 с |
| Открытие | с ур. 1 (слот Q; слот E — с ур. 10) |

Навык класса Knave.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Skills; `Classes.md`

### Open Up
**Вскрыть** · навык, подкласс Assassin

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Assassin |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | Your next weapon hit within 10s ignores armor and deals 30% more damage. |
| Величина | 30 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.Expose` |
| Перезарядка | 40 с |
| Каст | 0.15 с |
| Открытие | с открытием подкласса Assassin (ур. 30/40/50) |

Навык класса Knave. Только для подкласса Assassin.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Skills; `Classes.md`

### Finish Him
**Добить** · навык, подкласс Assassin

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Assassin |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | Within 10s your next weapon hit on a foe below 40% health deals double damage. |
| Величина | 2 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.Execute` |
| Перезарядка | 30 с |
| Каст | 0.15 с |
| Открытие | с открытием подкласса Assassin (ур. 30/40/50) |

Навык класса Knave. Только для подкласса Assassin.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Skills; `Classes.md`

### Venom Bubble
**Ядовитый пузырь** · навык, подкласс Poisoner

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Poisoner |
| Вид | `AbilityKind.Throw` |
| Эффект (текст в игре) | Throw a flask that breaks on impact: a poison cloud 3m wide for 5s poisons everyone in it, allies too. |
| Радиус зоны | 3 м |
| Время зоны | 5 с |
| Эффект на цели | `StatusEffectKind.Poison` 4 на 2 с |
| Зона | `ZoneKind.PoisonCloud` |
| Флаги | `AbilityFlags.Poison` |
| Перезарядка | 40 с |
| Каст | 0.2 с |
| Открытие | с открытием подкласса Poisoner (ур. 30/40/50) |

Навык класса Knave. Только для подкласса Poisoner.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Skills; `Classes.md`

### Dead Root
**Мёртвый корень** · навык, подкласс Poisoner

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Poisoner |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | Your next weapon hit within 10s poisons hard: 18 damage over 6s and a 20% slow. |
| Величина | 18 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.DeadRoot` |
| Флаги | `AbilityFlags.Poison` |
| Перезарядка | 30 с |
| Каст | 0.2 с |
| Открытие | с открытием подкласса Poisoner (ур. 30/40/50) |

Навык класса Knave. Только для подкласса Poisoner.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Skills; `Classes.md`

### Spare Knife
**Запасной нож** · навык, подкласс Thrower

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Thrower |
| Вид | `AbilityKind.GiveItem` |
| Эффект (текст в игре) | +2 Throwing Knives into your belt (not over the stack). |
| Величина | 2 |
| Перезарядка | 60 с |
| Каст | 0.3 с |
| Открытие | с открытием подкласса Thrower (ур. 30/40/50) |

Навык класса Knave. Только для подкласса Thrower.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Skills; `Classes.md`

### Knife Fan
**Веер** · навык, подкласс Thrower

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Thrower |
| Вид | `AbilityKind.Buff` |
| Эффект (текст в игре) | Your next knife throw within 10s flies as a fan of 3 knives (one is spent). |
| Величина | 3 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.KnifeFan` |
| Перезарядка | 30 с |
| Каст | 0.15 с |
| Открытие | с открытием подкласса Thrower (ур. 30/40/50) |

Навык класса Knave. Только для подкласса Thrower.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Skills; `Classes.md`

### Knows Where to Look
**Знает, где искать** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | Search bodies 50% faster (not chests). |
| Механика | `PerkEffect.GraveSense` 0.5 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Knave.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### Light-Footed
**Лёгкий на ногу** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +5% move speed. |
| Механика | `StatType.MoveSpeed` 15 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Расхождение: в тексте +5%, в коде `StatModifier(StatType.MoveSpeed, 15)` — вероятно, очки скорости, а не проценты (неизвестно).

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### Nimble Fingers
**Ловкие пальцы** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +3 Dexterity. |
| Механика | `StatType.Dexterity` 3 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Knave.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### Graveyard Feet
**Русское имя: не задано** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | Traps hurt you 30% less. |
| Механика | `PerkEffect.TrapSense` 0.3 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Knave.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### Gallows Luck
**Русское имя: не задано** · перк, общий

| Параметр | Значение |
|---|---|
| Принадлежность | общий |
| Эффект (текст в игре) | +3 Vitality. |
| Механика | `StatType.Vitality` 3 |
| Перезарядка | нет (пассивный) |
| Открытие | с ур. 1 (слоты перков 1/5/15/20) |

Общий перк класса Knave.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### First Blood
**Первая кровь** · перк, подкласс Assassin

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Assassin |
| Эффект (текст в игре) | +40% damage of the first hit on a foe at full health. |
| Механика | `PerkEffect.FirstBlood` 0.4 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Assassin (ур. 30/40/50) |

Перк подкласса Assassin.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### Short Blade
**Короткий клинок** · перк, подкласс Assassin

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Assassin |
| Эффект (текст в игре) | +15% damage with daggers and throwing knives. |
| Механика | `PerkEffect.ShortBlade` 0.15 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Assassin (ур. 30/40/50) |

Перк подкласса Assassin.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### For the Throat
**В горло** · перк, подкласс Assassin

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Assassin |
| Эффект (текст в игре) | +20% damage of hits on the head. |
| Механика | `PerkEffect.Throat` 0.2 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Assassin (ур. 30/40/50) |

Перк подкласса Assassin.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### Clean Work
**Чистая работа** · перк, подкласс Assassin

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Assassin |
| Эффект (текст в игре) | A kill cuts the current cooldowns of your skills by 5s. |
| Механика | `PerkEffect.CleanWork` 5 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Assassin (ур. 30/40/50) |

Перк подкласса Assassin.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### Thick Venom
**Густой яд** · перк, подкласс Poisoner

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Poisoner |
| Эффект (текст в игре) | Your poison lasts 2s longer. |
| Механика | `PerkEffect.ThickVenom` 2 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Poisoner (ур. 30/40/50) |

Перк подкласса Poisoner.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### Caustic Venom
**Едкий яд** · перк, подкласс Poisoner

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Poisoner |
| Эффект (текст в игре) | +25% damage of your poison. |
| Механика | `PerkEffect.CausticVenom` 0.25 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Poisoner (ур. 30/40/50) |

Перк подкласса Poisoner.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### Weakness
**Слабость** · перк, подкласс Poisoner

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Poisoner |
| Эффект (текст в игре) | Foes you poison deal 10% less damage. |
| Механика | `PerkEffect.Weakness` 10 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Poisoner (ур. 30/40/50) |

Перк подкласса Poisoner.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### Rotten Blood
**Гнилая кровь** · перк, подкласс Poisoner

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Poisoner |
| Эффект (текст в игре) | Foes you poison heal half as well. |
| Механика | `PerkEffect.RotBlood` 50 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Poisoner (ур. 30/40/50) |

Перк подкласса Poisoner.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### Bundle of Knives
**Связка ножей** · перк, подкласс Thrower

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Thrower |
| Эффект (текст в игре) | +2 throwing weapons in every belt stack. |
| Механика | `PerkEffect.KnifeBundle` 2 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Thrower (ур. 30/40/50) |

Перк подкласса Thrower.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### True Throw
**Верный бросок** · перк, подкласс Thrower

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Thrower |
| Эффект (текст в игре) | +15% damage of throwing weapons. |
| Механика | `PerkEffect.TrueThrow` 0.15 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Thrower (ур. 30/40/50) |

Перк подкласса Thrower.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### Quick Hand
**Быстрая рука** · перк, подкласс Thrower

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Thrower |
| Эффект (текст в игре) | Throwing weapons are thrown 25% faster. |
| Механика | `PerkEffect.QuickThrow` 0.25 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Thrower (ур. 30/40/50) |

Перк подкласса Thrower.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

### Oiled Blades
**Смазанные лезвия** · перк, подкласс Thrower

| Параметр | Значение |
|---|---|
| Принадлежность | подкласс Thrower |
| Эффект (текст в игре) | Blade Venom poisons with throwing weapons too. |
| Механика | `PerkEffect.OiledBlades` 1 |
| Перезарядка | нет (пассивный) |
| Открытие | с открытием подкласса Thrower (ур. 30/40/50) |

Перк подкласса Thrower.

**Источник:** `DungeonClassLibrary.cs` CreateKnave() → Perks; `Classes.md`

