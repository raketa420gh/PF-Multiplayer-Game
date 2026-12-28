# Archivist

**Архивариус** · класс (`Id = 1`) · колесо заклинаний, посох и книга

```hex
Сила 5
Живучесть 5
Дух 10
Знание 12
Ловкость 10
Проворство 8
```

Архивариус-изгой: Коллегия (имя-заглушка) наверху учит магии по выверенным канонам, а он, хранитель её архива, читал запретные книги Морнхейма из её же хранилища — выгнали. Последние книги империи — в архивах костеведов внизу. Оссарит ему нужен только на свечи, чернила и молчание Дома Весов.

> An outcast archivist: he kept the College archive above, read the forbidden books of Mornheim from its own vault and was thrown out. Wheels of spells that come back only by a campfire. Fragile in melee.

| Параметр | Значение |
|---|---|
| Роль | Caster |
| Играбелен | да (`IsPlayable = true`) |
| Подклассы | Flamer (Пламенник), Frostbinder (Стужник), Stormcaller (Громовник) |
| Разрешённое оружие (`WeaponClass`) | Torch с начала; Spellbook и Magic Staff — узел Magic Implements; Quarterstaff — узел Battle Staff |
| Стартовый набор | Spellbook, Magic Staff, Veinworker Hood, Campfire Kit, Torch; одежда всех классов: Pauper's Shirt, Pauper's Breeches, Bast Shoes |
| Фокус каста | `CastFocus.Magic` |
| Навыков / заклинаний / перков | 4 / 14 / 16 |

Изгнанный архивариус Коллегии, хранил её архив: колёса по пять заклинаний, заряды возвращает отдых. Хрупок в ближнем бою.

**Источник:** `DungeonClassLibrary.cs` CreateArchivist(), [Лор](#/world/lore) «Архивариус». Блоки ниже — из списков `CreateArchivist()`: `Subclasses`, `Skills`, `Spells`, `Perks`; описания подклассов — ещё и из лора. Иконки — те же, что в игре: `Assets/Game/Textures/Icons/Abilities` (рисованные исходники — `Icons/Painted`), копии для сайта лежат в `Docs/Site/assets/classes`.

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

В бою одновременно работают два навыка и четыре перка. Заклинания читаются только из колеса, а колёса открывают навыки-память: Spell Memory I — первое колесо, Spell Memory II — второе. Чтобы играть в два колеса, один навык ставят в один слот, второй — в другой; колесо привязано к навыку, а не к слоту (Q / E). Все 5 слотов колеса открыты сразу; до 30 уровня в колесо идут только общие заклинания, каждый подкласс добавляет свои три. Заклинания на зарядах: отката после чтения нет, заряды возвращает отдых сидя (у зажжённого костра в 4 раза быстрее) или навык Reread; описание класса в игре говорит «только у костра» — расхождение с кодом (`SimulateSpellRecovery`). Сила, здоровье и урон от уровня не растут.

## Общие

Доступны с первого уровня и остаются в выборе при любом подклассе. Перки пассивные, перезарядки у них нет.

**Открытие:** навыки — с ур. 1 (слот Q; слот E — с ур. 10); заклинания — с ур. 1, через навык-память (колесо); перки — с ур. 1 (слоты перков 1/5/15/20).

#### Навыки · 4

### Spell Memory I

![icon](assets/classes/SpellMemoryI.webp)
**Русское имя: не задано** · навык-память (первое колесо заклинаний), общий

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.SpellMemory` |
| Величина | 1 (номер колеса) |
| Перезарядка | нет |

> Hold to open the first spell wheel and ready a spell; hold RMB with a staff or a spellbook in hand and release to cast. The centre of the wheel returns RMB to the weapon.

Открывает первое колесо в любом слоте навыка. Второе колесо — отдельный навык Spell Memory II (2026-12-10; раньше один Spell Memory ставился в оба слота).

### Reread

![icon](assets/classes/Reread.webp)
**Перечитать** · навык, общий

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.RestoreCharges` |
| Величина | 1 |
| Канал | 5 с |
| Перезарядка | 120 с |

> Stand still leafing through the book for 5s, then every spell gets one charge back.
> *«Where was it... ah, here.»*

### Concentration

![icon](assets/classes/Concentration.webp)
**Сосредоточение** · навык, общий

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 20 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.CastSpeed` |
| Перезарядка | 60 с |
| Каст | 0.2 с |

> Cast spells 20% faster for 10s.
> *«Quiet. I am counting syllables.»*

### Spell Memory II

![icon](assets/classes/SpellMemoryII.webp)
**Русское имя: не задано** · навык-память (второе колесо заклинаний), общий

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.SpellMemory` |
| Величина | 2 (номер колеса) |
| Перезарядка | нет |

> Hold to open the second spell wheel and ready a spell; hold RMB with a staff or a spellbook in hand and release to cast. The centre of the wheel returns RMB to the weapon.

Открывает второе колесо в любом слоте навыка. Добавлен 2026-12-10 и стоит последним в списке навыков класса: билды хранят навыки по индексу.

#### Заклинания · 5

### Lantern

![icon](assets/classes/Lantern.webp)
**Светоч** · заклинание, общее

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 1 |
| Длительность | 60 с |
| Эффект на себя/союзника | `StatusEffectKind.Lightbearer` |
| Заряды | 3 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.6 с |

> A small light floats over your head for 60s and lights the way like a torch; both hands stay free.
> *«A torch is for those with nothing to hold a book with.»*

### Prickly Word

![icon](assets/classes/PricklyWord.webp)
**Колючее слово** · заклинание, общее

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Projectile` |
| Величина | 18 |
| Стаггер | 0.1 с |
| Заряды | 6 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.6 с |

> A bolt of raw force: 18 magical damage.
> *«The first line every outcast learns.»*

### Warding Word

![icon](assets/classes/WardingWord.webp)
**Ограждающее слово** · заклинание, общее

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Shield` |
| Величина | 25 (поглощаемый урон) |
| Длительность | 12 с |
| Эффект на себя/союзника | `StatusEffectKind.Protection` |
| Дальность | 20 м |
| Заряды | 3 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.6 с |

> A ward on the ally under the crosshair, or on you when the aim misses: it absorbs 25 damage for 12s.
> *«Written in the margin: do not touch.»*

Добавлено 2026-12-10. Числа не утверждены.

### Short Step

![icon](assets/classes/ShortStep.webp)
**Короткий шаг** · заклинание, общее

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Blink` |
| Величина | 6 м |
| Длительность | 0.15 с (время рывка) |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.4 с |

> An instant step of 6m along your view; it stops at the first obstacle.
> *«A page skipped. Nobody noticed.»*

Добавлено 2026-12-10. Числа не утверждены.

### Shoving Word

![icon](assets/classes/ShovingWord.webp)
**Толкающее слово** · заклинание, общее

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.AreaDamage` |
| Величина | 8 |
| Радиус | 3 м (вокруг себя) |
| Отбрасывание | 4 |
| Стаггер | 0.3 с |
| Заряды | 3 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.5 с |

> A burst of force around you: 8 magical damage to everyone within 3m, and it throws them back.
> *«Silence in the reading room.»*

Добавлено 2026-12-10. Числа не утверждены.

#### Перки · 4

Long Hours убран 2026-12-10, замена не выбрана (кандидаты: Book Under the Arm — книга/посох замедляют ходьбу вдвое меньше; Warded Margins — +10% снижения магического урона; Dog-Eared Pages — Reread восстанавливается на 30% быстрее и читается 4 с).

### Well-Read

![icon](assets/classes/Well-Read.webp)
**Начитанный** · перк, общий

> +3 Knowledge.
> *«Copied it by hand, so I remember it.»*

**Механика:** `StatType.Knowledge` 3

### Firm Word

![icon](assets/classes/FirmWord.webp)
**Твёрдое слово** · перк, общий

> +3 Spirit.
> *«A word weighs what you put in it.»*

**Механика:** `StatType.Spirit` 3

### Frugal Word

![icon](assets/classes/FrugalWord.webp)
**Скупое слово** · перк, общий

> 10% chance a spell does not spend its charge.
> *«Ink is dear. So is strength.»*

**Механика:** `PerkEffect.FrugalWord` 0.1

### Night Copyist

![icon](assets/classes/NightCopyist.webp)
**Русское имя: не задано** · перк, общий

> Your torch lights 30% farther.
> *«Copied by one candle. Saw by less.»*

**Механика:** `PerkEffect.CatEye` 0.3

## Flamer

![icon](assets/classes/Subclass_Flamer.webp)
**Пламенник** · подкласс Archivist · `Subclass = 0`

> Area damage and burning. Copied the funeral books of Mornheim: whom the vein would not take, the empire burned.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; заклинания, перки подкласса открываются вместе с ним.

#### Заклинания · 3

### Fireball

![icon](assets/classes/Fireball.webp)
**Огненный шар** · заклинание, подкласс Flamer

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Projectile` |
| Величина | 26 |
| Радиус | 2 м |
| Стаггер | 0.3 с |
| Эффект на цели | `StatusEffectKind.Burn` 9 на 3 с |
| Флаги | `AbilityFlags.Fire` |
| Заряды | 4 |
| Перезарядка | нет (на зарядах) |
| Каст | 1 с |

> Explodes within 2m: 26 magical damage and burning for 3s.
> *«A simple word. A loud one.»*

### Wall of Fire

![icon](assets/classes/WallofFire.webp)
**Огненная стена** · заклинание, подкласс Flamer

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Zone` |
| Радиус зоны | 4 м |
| Время зоны | 6 с |
| Тик зоны | 10 /с |
| Эффект на цели | `StatusEffectKind.Burn` 6 на 2 с |
| Зона | `ZoneKind.FireWall` |
| Флаги | `AbilityFlags.Fire` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 1.2 с |

> A 4m strip of fire on the marked spot for 6s: 10 magical damage a second and burning to whoever crosses it.
> *«No farther.»*

### Funeral Pyre

![icon](assets/classes/FuneralPyre.webp)
**Погребальный костёр** · заклинание, подкласс Flamer

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Zone` |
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

> Marks 3m under the crosshair; after 1.5s a pillar of fire strikes it for 50 magical damage.
> *«A short rite. The dead don't complain.»*

#### Перки · 4

### Hot Flame

![icon](assets/classes/HotFlame.webp)
**Жаркое пламя** · перк, подкласс Flamer

> +15% fire damage.
> *«Mornheim burned its dead to ash. I learned from the best.»*

**Механика:** `PerkEffect.FireMastery` 0.15

### Long Smoulder

![icon](assets/classes/LongSmoulder.webp)
**Долгое тление** · перк, подкласс Flamer

> Your burning lasts 2s longer.
> *«Embers remember longer than people.»*

**Механика:** `PerkEffect.LongSmoulder` 2

### Burnt Hands

![icon](assets/classes/BurntHands.webp)
**Обожжённые руки** · перк, подкласс Flamer

> Your own fire hurts you 50% less.
> *«I burned the first hundred pages with my fingers.»*

**Механика:** `PerkEffect.BlastHabit` 0.5

### Funeral Heat

![icon](assets/classes/FuneralHeat.webp)
**Погребальный жар** · перк, подкласс Flamer

> A foe killed by your fire bursts into flame: 8 magical damage to everyone within 2m.
> *«One pyre lights another.»*

**Механика:** `PerkEffect.FuneralHeat` 8

## Frostbinder

![icon](assets/classes/Subclass_Frostbinder.webp)
**Стужник** · подкласс Archivist · `Subclass = 1`

> Control: slows and binds. Found the ice formulas the bone-scholars froze the dead with.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; заклинания, перки подкласса открываются вместе с ним.

#### Заклинания · 3

### Ice Shard

![icon](assets/classes/IceShard.webp)
**Ледяной осколок** · заклинание, подкласс Frostbinder

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Projectile` |
| Величина | 18 |
| Эффект на цели | `StatusEffectKind.Slow` 30 на 2 с |
| Флаги | `AbilityFlags.Frost` |
| Заряды | 6 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.6 с |

> A shard of ice: 18 magical damage and a 30% slow for 2s.
> *«Sharp. Cold. Enough.»*

### Rime

![icon](assets/classes/Rime.webp)
**Изморозь** · заклинание, подкласс Frostbinder

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Zone` |
| Радиус зоны | 3 м |
| Время зоны | 6 с |
| Эффект на цели | `StatusEffectKind.Slow` 40 на 0.6 с |
| Зона | `ZoneKind.Frost` |
| Флаги | `AbilityFlags.Frost` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 1 с |

> 3m of frost under the crosshair for 6s: everyone in it is slowed by 40%.
> *«Someone will lie down here.»*

### Frozen Shackles

![icon](assets/classes/FrozenShackles.webp)
**Стылые оковы** · заклинание, подкласс Frostbinder

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.TargetEffect` |
| Эффект на цели | `StatusEffectKind.Root` 1 на 1.5 с |
| Флаги | `AbilityFlags.Frost` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |

> The one under the crosshair cannot move for 1.5s.
> *«That is how they were kept. For centuries.»*

#### Перки · 4

### Piercing Cold

![icon](assets/classes/PiercingCold.webp)
**Пробирающий холод** · перк, подкласс Frostbinder

> Your slows are 15% stronger.
> *«Cold does not strike. Cold waits.»*

**Механика:** `PerkEffect.DeepCold` 0.15

### Brittleness

![icon](assets/classes/Brittleness.webp)
**Хрупкость** · перк, подкласс Frostbinder

> Foes you slow take 10% more damage from everyone.
> *«Frozen bone breaks like glass.»*

**Механика:** `PerkEffect.Brittle` 10

### Rime on the Skin

![icon](assets/classes/RimeontheSkin.webp)
**Иней на коже** · перк, подкласс Frostbinder

> +10% armor rating.
> *«I am not cold. I have not been cold for a long time.»*

**Механика:** `PerkEffect.FrostSkin` 0.1

### Winter Memory

![icon](assets/classes/WinterMemory.webp)
**Зимняя память** · перк, подкласс Frostbinder

> +1 charge to every frost spell.
> *«The bone-scholars wrote small. There was room in the margins.»*

**Механика:** `PerkEffect.WinterMemory` 1

## Stormcaller

![icon](assets/classes/Subclass_Stormcaller.webp)
**Громовник** · подкласс Archivist · `Subclass = 2`

> Single targets and armor. Learned to call the sparks that crackle in the deep shafts before a Crumble.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; заклинания, перки подкласса открываются вместе с ним.

#### Заклинания · 3

### Lightning

![icon](assets/classes/Lightning.webp)
**Молния** · заклинание, подкласс Stormcaller

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.ChainLightning` |
| Величина | 24 |
| Дальность | 15 м |
| Стаггер | 0.15 с |
| Флаги | `AbilityFlags.Lightning` |
| Заряды | 5 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |

> An instant bolt up to 15m: 24 magical damage.
> *«Stone sparks before a fall. I spark before a blow.»*

### Chain Lightning

![icon](assets/classes/ChainLightning.webp)
**Цепная молния** · заклинание, подкласс Stormcaller

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.ChainLightning` |
| Величина | 20 |
| Радиус | 5 м |
| Дальность | 15 м |
| Число целей/ударов | 2 |
| Стаггер | 0.15 с |
| Флаги | `AbilityFlags.Lightning` |
| Заряды | 3 |
| Перезарядка | нет (на зарядах) |
| Каст | 1 с |

> Strikes the target and leaps to the 2 nearest bodies within 5m, allies too: 20 magical damage, weaker each leap.
> *«Step away from him. No, farther.»*

### Thunderstorm

![icon](assets/classes/Thunderstorm.webp)
**Гроза** · заклинание, подкласс Stormcaller

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Zone` |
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

> 4m under the crosshair: for 4s four bolts strike random spots, 22 magical damage each.
> *«That is how the vein sounds before a Crumble.»*

#### Перки · 4

### Dry Air

![icon](assets/classes/DryAir.webp)
**Сухой воздух** · перк, подкласс Stormcaller

> +15% lightning damage.
> *«No storms underground. So all of it is mine.»*

**Механика:** `PerkEffect.DryAir` 0.15

### Iron Calls

![icon](assets/classes/IronCalls.webp)
**Железо зовёт** · перк, подкласс Stormcaller

> +20% lightning damage to foes in plate.
> *«Plate is the best lightning rod.»*

**Механика:** `PerkEffect.IronCalls` 0.2

### Long Chain

![icon](assets/classes/LongChain.webp)
**Длинная цепь** · перк, подкласс Stormcaller

> Chain lightning leaps to one more body.
> *«Let it find them itself.»*

**Механика:** `PerkEffect.LongChain` 1

### Quick Word

![icon](assets/classes/QuickWord.webp)
**Быстрое слово** · перк, подкласс Stormcaller

> Lightning spells are cast 15% faster.
> *«Thunder does not wait. Nor do I.»*

**Механика:** `PerkEffect.QuickWord` 0.15
