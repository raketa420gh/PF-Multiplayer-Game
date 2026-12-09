# Confessor

**Духовник** · класс (`Id = 3`) · молитвы, булава и щит

```hex
Сила 11
Живучесть 10
Дух 15
Знание 11
Ловкость 8
Проворство 9
```

Погребальщик Собора Упокоения: отпевал мёртвых жилы, чтобы не вставали, и собирал десятину. Спустился сам — замаливать «плату мёртвых» Морнхейма. Оссарит для него — только плата Собору; сам он его не касается.

> A burier of the Cathedral of Repose: sang the dead of the vein to rest so they would not rise, and gathered the tithe. Came down himself to atone for Mornheim's "payment of the dead". One wheel of prayers.

| Параметр | Значение |
|---|---|
| Роль | Healer / Frontline |
| Играбелен | да (`IsPlayable = true`) |
| Подклассы | Infirmarian (Лазаретник), Smiter (Каратель), Apostate (Безбожник) |
| Разрешённое оружие (`WeaponClass`) | Mace, Staff, Spellbook, Shield, Torch — булавы, посохи, книга заклинаний, щиты, факел |
| Стартовый набор | Morning Star, Round Shield, Spellbook, Campfire Kit, Bandage ×2, Torch; одежда всех классов: Pauper's Shirt, Pauper's Breeches, Bast Shoes |
| Любимое оружие | Morning Star |
| Фокус каста | `CastFocus.Magic` |
| Навыков / заклинаний / перков | 4 / 15 / 18 |

Погребальщик Собора Упокоения: булава, щит и одно колесо молитв.

Round Shield в стартовом наборе Духовника оставлен решением пользователя (2026-11-16). Плоский Bonus Healing (`StatType.BonusHealing`) прибавляется к каждой магической лечащей молитве до множителя Magical Healing; лечение во времени (HoT, Healing Touch, Circle) получает его раз в 5 с покрытого времени. Зелья алхимика и физическое лечение его не получают.

**Источник:** `DungeonClassLibrary.cs` CreateConfessor(), [Лор](#/world/lore) «Духовник». Блоки ниже — из списков `CreateConfessor()`: `Subclasses`, `Skills`, `Spells`, `Perks`; описания подклассов — ещё и из лора. Иконки — те же, что в игре: `Assets/Game/Textures/Icons/Abilities` (рисованные исходники — `Icons/Painted`), копии для сайта лежат в `Docs/Site/assets/classes`.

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

В бою одновременно работают два навыка и четыре перка. Молитвы читаются только из колеса, а колесо открывает навык Prayer Memory в одном из слотов. Все 5 слотов колеса открыты сразу; до 30 уровня в колесо идут только общие молитвы, каждый подкласс добавляет свои три. Молитвы на зарядах: отката после чтения нет, заряды возвращает отдых сидя (у зажжённого костра в 4 раза быстрее). Сила, здоровье и урон от уровня не растут.

## Общие

Доступны любому духовнику с первого уровня и остаются в выборе при любом подклассе. Перки пассивные, перезарядки у них нет.

**Открытие:** навыки — с ур. 1 (слот Q; слот E — с ур. 10); молитвы — с ур. 1, через навык-память (колесо); перки — с ур. 1 (слоты перков 1/5/15/20).

#### Навыки · 3

### Prayer Memory

![icon](assets/classes/PrayerMemory.webp)
**Русское имя: не задано** · навык-память (колесо молитв), общий · Колесо молитв

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.SpellMemory` |
| Перезарядка | нет |

Удерживай клавишу, чтобы открыть колесо и выбрать молитву; потом держи ПКМ с книгой или посохом в руке и отпусти, чтобы прочесть. Центр колеса возвращает ПКМ оружию.

> Hold to open the prayer wheel and ready a prayer; hold RMB with a spellbook or a staff in hand and release to cast. The centre of the wheel returns RMB to the weapon.

Без этого навыка в слоте молитвы не читаются. В колесе 5 слотов.

### Psalm by Heart

![icon](assets/classes/PsalmbyHeart.webp)
**Псалом наизусть** · навык, общий · Усиление

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.QuickCast` |
| Длительность | 10 с |
| Перезарядка | 45 с |
| Каст | 0.2 с |

Следующая молитва в течение 10 с читается мгновенно.

> Your next prayer within 10s is read at once.
> *«This one I know without the book.»*

2026-11-16, вместо Rosary: выбор пользователя из списка; числа — выбор агента.

### Absolution

![icon](assets/classes/Absolution.webp)
**Отпущение** · навык, общий · Очищение

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Cleanse` |
| Радиус | 3 м |
| Перезарядка | 45 с |
| Каст | 0.4 с |

Снимает замедление, горение, яд и проклятие с тебя и союзников в 3 м.

> Lift slow, burn, poison and curse off yourself and allies within 3m.
> *«Whatever it was, it is forgiven.»*

Обездвиживание, немоту, уязвимость, ослабление и побочки микстур не снимает.

2026-11-16, вместо Holy Water (`AbilityKind.Cleanse`): Root, Silence, Vulnerable, Weakened и побочки микстур не снимает. Числа и список эффектов — выбор агента.

#### Молитвы · 5

### Minor Healing

![icon](assets/classes/MinorHealing.webp)
**Малое исцеление** · молитва, общая · Лечение

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Heal` |
| Величина | 15 |
| Дальность | 10 м |
| Флаги | `AbilityFlags.Healing` |
| Заряды | 4 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.5 с |

Союзник под прицелом до 10 м (или ты): мгновенно 15 здоровья (растёт от Magical Healing).

> The ally under the crosshair within 10m (or you): 15 health at once.
> *«Hold on.»*

### Rest

![icon](assets/classes/Rest.webp)
**Упокой** · молитва, общая · Урон, Свет

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.TargetEffect` |
| Величина | 22 |
| Дальность | 15 м |
| Стаггер | 0.2 с |
| Флаги | `AbilityFlags.Holy`, `AbilityFlags.HalfVsLiving` |
| Заряды | 5 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |

Удар светом по цели под прицелом до 15 м: 11 магического урона, по нежити вдвое больше.

> A strike of light at the one under the crosshair within 15m: 11 magical damage, double to the undead.
> *«Lie where you lay.»*

Стаггер 0,2 с.

2026-11-17: механика прежняя (Magnitude 22 + `HalfVsLiving` = 11 по живым, 22 по нежити), только новое описание.

### Holy Light

![icon](assets/classes/HolyLight.webp)
**Русское имя: не задано** · молитва, общая · Свет

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Zone` |
| Дальность | 15 м |
| Радиус зоны | 1 м |
| Время зоны | 60 с |
| Зона | `ZoneKind.HolyLight` |
| Флаги | `AbilityFlags.Holy` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.6 с |

Тёплый шар света висит над точкой под прицелом до 15 м 60 с.

> A warm orb of light hangs over the spot under the crosshair within 15m for 60s.
> *«Let them see where they lie.»*

2026-11-17, общая молитва (`ZoneKind.HolyLight`); числа — выбор агента; звук — временная копия, нарисованной иконки нет.

### Bind

![icon](assets/classes/Bind.webp)
**Русское имя: не задано** · молитва, общая · Контроль, Свет

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.TargetEffect` |
| Дальность | 15 м |
| Эффект на цели | `StatusEffectKind.Root` 1 на 1.5 с |
| Флаги | `AbilityFlags.Holy` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |

Цель под прицелом до 15 м не может сделать шаг 1,5 с.

> The one under the crosshair within 15m cannot take a step for 1.5s.
> *«Stay. The ground has a claim on you.»*

2026-11-17, общая молитва (Root); числа — выбор агента.

### Holy Bolt

![icon](assets/classes/HolyBolt.webp)
**Русское имя: не задано** · молитва, общая · Урон, Свет

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Projectile` |
| Величина | 15 |
| Стаггер | 0.1 с |
| Отброс | 4 |
| Флаги | `AbilityFlags.Holy` |
| Заряды | 4 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.6 с |

Снаряд света: 15 магического урона, нежить отбрасывает.

> A bolt of light: 15 magical damage; it throws the undead back.
> *«Back where you came from.»*

Стаггер 0,1 с.

2026-11-17, общая молитва; снаряды света отбрасывают только нежить. Числа — выбор агента.

#### Перки · 6

### Firm Faith

![icon](assets/classes/FirmFaith.webp)
**Твёрдая вера** · перк, общий

+5 Духа, −2 Силы.

> +5 Spirit, -2 Strength.
> *«The words are the same. The voice is mine.»*

**Механика:** `StatType.Spirit` 5, `StatType.Strength` -2

2026-11-17, числа пользователя (было +3 Spirit).

### Requiem

![icon](assets/classes/Requiem.webp)
**Отпевание** · перк, общий

Нежить наносит тебе на 25% меньше урона.

> The undead deal you 25% less damage.
> *«Sleep. You've been sung to rest.»*

**Механика:** `PerkEffect.Requiem` 0.25

2026-11-17, числа пользователя: режет входящий урон от нежити (было +15% урона по нежити).

### Pilgrim

![icon](assets/classes/Pilgrim.webp)
**Паломник** · перк, общий

Книга или посох в руках замедляют ходьбу вдвое меньше.

> A spellbook or a staff in hand slows your walk half as much.
> *«From the Cathedral to the vein on foot. The book never got heavier.»*

**Механика:** `PerkEffect.Pilgrim` 0.5

2026-11-17, идея пользователя (вместо Altar Boy), `PerkEffect.Pilgrim` 0.5.

### Scourge

![icon](assets/classes/Scourge.webp)
**Бичевание** · перк, общий

Ты получаешь на 3 урона меньше от любого источника, но не меньше 1. Горение и яд теряют 3 урона с каждого наложения.

> You take 3 less damage from any source, but never less than 1; a burn or a poison loses 3 of its whole damage.
> *«After the scourge a blade is almost a mercy.»*

**Механика:** `StatType.FlatReduction` 3

2026-11-16 как Hair Shirt (вместо Gravedigger's Back), переименован 2026-11-17 (имя выбрал пользователь). Механика DaD-like Perseverance выбрана пользователем; 3, нижний порог 1 и правило для горения/яда — выбор агента. С 2026-12-02 параметр Flat Reduction не показывается в листе персонажа, перк оставлен.

### Clean Conscience

![icon](assets/classes/CleanConscience.webp)
**Русское имя: не задано** · перк, общий

+20% к сопротивлению дебаффам: замедления, горение, яды, проклятия и другие вредные эффекты на тебе кончаются раньше.

> +20% debuff reduction: slows, burns, poisons, curses and other harmful effects on you end sooner.
> *«Nothing sticks to a clean conscience.»*

**Механика:** `StatType.DebuffReduction` 0.2

2026-11-16, вместо Night Vigil: тип перка выбрал пользователь, имя и +20% — выбор агента (`StatType.DebuffReduction`).

### Iron Vestments

![icon](assets/classes/IronVestments.webp)
**Русское имя: не задано** · перк, общий

Вы можете носить латы.

> You can wear plate armor.
> *«The Cathedral armed its brothers before it taught them to read.»*

**Механика:** `PerkEffect.PlateWear` 1

Добавлен 2026-11-17 в конец списка (перки хранятся битовой маской по индексу). Без него Духовник лат не носит.

## Infirmarian

![icon](assets/classes/Subclass_Infirmarian.webp)
**Лазаретник** · подкласс Confessor · `Subclass = 0`

Лечит и бережёт отряд. Служил при лазарете Собора у входа; спустился, чтобы отпевать меньше.

> Heals and shelters the squad. Served the Cathedral's infirmary at the entrance; came down to bury fewer.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; молитвы, перки подкласса открываются вместе с ним.

До 2026-11-17 — Healer; имя Infirmarian / Лазаретник выбрал пользователь из списка.

#### Молитвы · 5

### Healing Touch

![icon](assets/classes/HealingTouch.webp)
**Целебное касание** · молитва, подкласс Infirmarian · Лечение

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.HealingTouch` |
| Величина | 2 % здоровья |
| Дальность | 1.5 м |
| Флаги | `AbilityFlags.Healing` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 1 с |

Целебное касание. Держи ПКМ: кладёшь руки на союзника под прицелом в 1,5 м и лечишь его на 2% здоровья в секунду, пока держишь, стоя на месте. Без лимита времени; прерывается, если союзник отошёл, ты отпустил кнопку или тебя сбили. Заряд тратится в момент касания.

> Hold: lay hands on the ally under the crosshair within 1.5m and heal him 2% of health a second for as long as you hold, standing still. Breaks if he steps away.
> *«Stand up. It's not time yet.»*

2026-11-17, спецификация пользователя (1,5 м, удержание без лимита, 2%/с, 2 заряда); каст 1 с, пульс 0,5 с, допуск 0,5 м, только союзник — выбор агента. `AbilityKind.HealingTouch`.

### Circle of Intercession

![icon](assets/classes/CircleofIntercession.webp)
**Круг заступничества** · молитва, подкласс Infirmarian · Лечение, Зона

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Zone` |
| Радиус зоны | 3 м |
| Время зоны | 6 с |
| Тик зоны | 4 /с |
| Зона | `ZoneKind.Sanctuary` |
| Флаги | `AbilityFlags.Healing` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 1.2 с |

Круг 3 м вокруг тебя на 6 с: союзники в нём лечат 4 здоровья в секунду.

> A 3m circle around you for 6s: allies in it heal 4 health a second.
> *«Closer. Everyone closer.»*

### Blessing

![icon](assets/classes/Blessing.webp)
**Благословение** · молитва, подкласс Infirmarian · Усиление

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 2 |
| Длительность | 30 с |
| Дальность | 15 м |
| Эффект на себя/союзника | `StatusEffectKind.AllAttributes` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |

Союзник под прицелом (или ты): +2 ко всем атрибутам на 30 с.

> The ally under the crosshair (or you): +2 to every attribute for 30s.
> *«Go. He is watching.»*

### Transfusion

![icon](assets/classes/Transfusion.webp)
**Переливание** · молитва, подкласс Infirmarian · Лечение

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Transfusion` |
| Величина | 30 |
| Дальность | 10 м |
| Флаги | `AbilityFlags.Healing` |
| Заряды | 3 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |

Переливание: союзник под прицелом в 10 м получает 30 здоровья, ты отдаёшь 15 своего. Без союзника под прицелом ничего не происходит и заряд не тратится.

> The ally under the crosshair within 10m gets 30 health; you give 15 of your own. Nothing happens without an ally.
> *«Take mine. I have enough.»*

2026-11-17, выбор пользователя; без союзника заряд не тратится (`AbilityKind.Transfusion`). Заряды — выбор агента.

### Splint

![icon](assets/classes/Splint.webp)
**Шина** · молитва, подкласс Infirmarian · Усиление

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 1 |
| Длительность | 8 с |
| Дальность | 15 м |
| Эффект на себя/союзника | `StatusEffectKind.Splint` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.6 с |

Шина: с союзника под прицелом в 15 м (или с тебя) спадают замедления и обездвиживание, 8 с новые не действуют.

> The ally under the crosshair within 15m (or you): slows and roots fall off and cannot hold him for 8s.
> *«Walk. The bone will hold.»*

2026-11-17, выбор пользователя (`StatusEffectKind.Splint`). Заряды и длительность — выбор агента.

#### Перки · 4

### Warm Hands

![icon](assets/classes/WarmHands.webp)
**Тёплые руки** · перк, подкласс Infirmarian

+5 к бонусному лечению (Bonus Healing): прибавляется к каждой твоей лечащей молитве до множителя Magical Healing, лечение во времени получает его раз в 5 с.

> +5 bonus healing.
> *«Everything is cold down here. Except the hands.»*

**Механика:** `StatType.BonusHealing` 5

2026-11-17: +5 Bonus Healing (пользователь: «5 магического лечения»; было +20% лечения).

### Shared Light

![icon](assets/classes/SharedLight.webp)
**Русское имя: не задано** · перк, подкласс Infirmarian

Когда лечишь союзника, лечишь и себя на своё бонусное лечение.

> Healing an ally heals you for your bonus healing too.
> *«What I give comes back to me.»*

**Механика:** `PerkEffect.SharedLight` 1

2026-11-17, вместо Shroud.

### Patience

![icon](assets/classes/Patience.webp)
**Терпение** · перк, подкласс Infirmarian

+1 заряд лечащим молитвам.

> +1 charge to healing prayers.
> *«Pray longer than it hurts.»*

**Механика:** `PerkEffect.Patience` 1

Minor Healing 4 → 5, Healing 2 → 3, Circle of Intercession 2 → 3.

### Last Rites

![icon](assets/classes/LastRites.webp)
**Последний обряд** · перк, подкласс Infirmarian

+5 к бонусному лечению по целям ниже 25% здоровья.

> +5 bonus healing on targets below 25% health.
> *«Not today. I'm not ready to bury you.»*

**Механика:** `PerkEffect.LastRites` 5

История: +5 ниже 25% (было +10 ниже 30%, до того +30%).

## Smiter

![icon](assets/classes/Subclass_Smiter.webp)
**Каратель** · подкласс Confessor · `Subclass = 1`

Булава против нежити. Храмовый брат кладбищенской стражи; когда печать вскрыли, его послали первым.

> A mace against the undead. A temple brother of the graveyard guard, sent down first when the seal broke.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; навыки, молитвы, перки подкласса открываются вместе с ним.

#### Навыки · 1

### Hallowed Weapon

![icon](assets/classes/HallowedWeapon.webp)
**Освящённое оружие** · навык, подкласс Smiter · Усиление, Свет

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.WeaponEnchant` |
| Величина | 6 |
| Длительность | 7 с |
| Эффект на себя/союзника | `StatusEffectKind.HolyWeapon` |
| Флаги | `AbilityFlags.Holy` |
| Перезарядка | 28 с |
| Каст | 0.3 с |

7 с удары оружием наносят ещё 6 магического урона светом, по нежити вдвое больше.

> For 7s your weapon hits deal 6 more magical damage of light, twice that to the undead.
> *«Bless the steel. I'll do the rest.»*

Только Smiter, аналог Smite из DaD (`AbilityKind.WeaponEnchant`).

#### Молитвы · 2

### Sentence

![icon](assets/classes/Sentence.webp)
**Приговор** · молитва, подкласс Smiter · Усиление, Контроль

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Buff` |
| Величина | 1 |
| Длительность | 10 с |
| Эффект на себя/союзника | `StatusEffectKind.Judgement` |
| Заряды | 3 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.5 с |

Следующий удар оружием в течение 10 с оглушает на 1 с.

> Your next weapon hit within 10s stuns for 1s.
> *«In the name of the Cathedral.»*

### Light of the Cathedral

![icon](assets/classes/LightoftheCathedral.webp)
**Свет Собора** · молитва, подкласс Smiter · Урон по области, Свет

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.AreaDamage` |
| Величина | 36 |
| Радиус | 3 м |
| Стаггер | 0.3 с |
| Эффект на цели | `StatusEffectKind.Slow` 20 на 2 с |
| Флаги | `AbilityFlags.Holy`, `AbilityFlags.HalfVsLiving`, `AbilityFlags.UndeadHitEffect` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |

Вспышка 3 м вокруг тебя: все вокруг в радиусе 3 м получают 18 магического урона светом. Нежить получает двойной урон и замедляется на 20% на 2 с.

> A flash 3m around you: everyone in it takes 18 magical damage of light; the undead take double and are slowed by 20% for 2s.
> *«Look. It's the last thing you'll see.»*

Стаггер 0,3 с.

#### Перки · 4

### Heavy Hand

![icon](assets/classes/HeavyHand.webp)
**Тяжёлая рука** · перк, подкласс Smiter

+10% урона дробящим оружием.

> +10% damage with blunt weapons.
> *«Bone is not cut. Bone is crushed.»*

**Механика:** `PerkEffect.HeavyHand` 0.1

### Strength of Faith

![icon](assets/classes/StrengthofFaith.webp)
**Крепость веры** · перк, подкласс Smiter

+5 Силы, −2 Знания.

> +5 Strength, -2 Knowledge.
> *«Prayed with a mace in hand. Holds better.»*

**Механика:** `StatType.Strength` 5, `StatType.Knowledge` -2

### Righteous Wrath

![icon](assets/classes/RighteousWrath.webp)
**Праведный гнев** · перк, подкласс Smiter

После полученного физического урона следующая атака оружием получает +15% физического урона.

> After you take physical damage your next weapon attack deals 15% more physical damage (at most once in 12s).
> *«You struck. Here's my answer.»*

**Механика:** `PerkEffect.RighteousWrath` 15

Не чаще раза в 12 с: после срабатывания вешается дебафф-запрет Wrath Spent.

### Bone Breaker

![icon](assets/classes/BoneBreaker.webp)
**Русское имя: не задано** · перк, подкласс Smiter

Удары оружием по нежити наносят на 15% больше физического урона.

> Your weapon hits deal 15% more physical damage to the undead.
> *«They've had their rest. Now they get the mace.»*

**Механика:** `PerkEffect.BoneBreaker` 0.15

## Apostate

![icon](assets/classes/Subclass_Apostate.webp)
**Безбожник** · подкласс Confessor · `Subclass = 2`

Проклятия, сила за своё здоровье. Услышал, как дышит жила, и ушёл к Спящим; молитвы отвечают, но не Собор.

> Curses, power paid with his own health. Heard the vein breathe and went to the Sleepers; his prayers are answered, but not by the Cathedral.

**Открытие:** ур. 30 / 40 / 50 — по одному, порядок выбирает игрок; молитвы, перки подкласса открываются вместе с ним.

#### Молитвы · 3

### Wither

![icon](assets/classes/Wither.webp)
**Иссушение** · молитва, подкласс Apostate · Урон, Тьма

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.TargetEffect` |
| Величина | 24 |
| Длительность | 6 с |
| Дальность | 15 м |
| Вампиризм | 0.5 |
| Флаги | `AbilityFlags.Dark` |
| Заряды | 3 |
| Перезарядка | нет (на зарядах) |
| Каст | 1.2 с |

Цель под прицелом до 15 м теряет 24 здоровья за 6 с; ты лечишься наполовину от нанесённого урона.

> The one under the crosshair within 15m loses 24 health over 6s; you heal for half of it.
> *«Yours is mine now.»*

### Curse

![icon](assets/classes/Curse.webp)
**Проклятие** · молитва, подкласс Apostate · Проклятие, Тьма

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.TargetEffect` |
| Дальность | 20 м |
| Эффект на цели | `StatusEffectKind.Cursed` 3 на 10 с |
| Флаги | `AbilityFlags.Dark`, `AbilityFlags.Curse` |
| Заряды | 2 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |

Цель под прицелом: −3 ко всем атрибутам на 10 с, и она проклята.

> The one under the crosshair: -3 to every attribute for 10s, and cursed.
> *«May the Sleeper remember your name.»*

Проклятие нужно Dark Bolt и перкам Lingering Curse, Rot, Contagion. Снимается Absolution.

### Dark Bolt

![icon](assets/classes/DarkBolt.webp)
**Русское имя: не задано** · молитва, подкласс Apostate · Урон, Тьма

| Параметр | Значение |
|---|---|
| Вид | `AbilityKind.Projectile` |
| Величина | 18 |
| Стаггер | 0.1 с |
| Флаги | `AbilityFlags.Dark`, `AbilityFlags.CursedBonus` |
| Заряды | 3 |
| Перезарядка | нет (на зарядах) |
| Каст | 0.8 с |

Снаряд тьмы: 18 магического урона, по проклятым в полтора раза больше.

> A bolt of darkness: 18 magical damage, half as much again to the cursed.
> *«He doesn't sleep. He reaches.»*

2026-11-17, вместо Whisper of the Sleeper (выбор пользователя), бонус по проклятым через `AbilityFlags.CursedBonus`; числа — выбор агента.

#### Перки · 4

### Lingering Curse

![icon](assets/classes/LingeringCurse.webp)
**Русское имя: не задано** · перк, подкласс Apostate

Твои проклятия длятся на 50% дольше.

> Your curses last 50% longer.
> *«He forgets nothing.»*

**Механика:** `PerkEffect.LingeringCurse` 0.5

2026-11-17, вместо Blood Prayer (выбор пользователя); +50% — выбор агента.

### Louder in the Dark

![icon](assets/classes/LouderintheDark.webp)
**Громче во тьме** · перк, подкласс Apostate

Пока здоровья меньше половины, молитвы наносят на 15% больше урона.

> While below half health your prayers deal 15% more damage.
> *«The less life in me, the louder He is.»*

**Механика:** `PerkEffect.DarkVoice` 0.15

### Rot

![icon](assets/classes/Rot.webp)
**Порча** · перк, подкласс Apostate

Проклятые тобой враги теряют 10% физического и 10% магического снижения урона.

> Foes you curse lose 10% physical and 10% magical damage reduction.
> *«Rot does not choose.»*

**Механика:** `PerkEffect.Rot` 10

2026-11-17, спецификация пользователя: −10 PDR / −10 MDR (`StatusEffectKind.Rotting`, снимается очищением, действует и на монстров).

### Contagion

![icon](assets/classes/Contagion.webp)
**Русское имя: не задано** · перк, подкласс Apostate

Когда ты убиваешь проклятого врага, проклятие с оставшимся временем перескакивает на ближайшего врага в 6 м.

> When you kill a cursed foe, the curse jumps with the time it had left to the nearest foe within 6m.
> *«It does not end with you.»*

**Механика:** `PerkEffect.Contagion` 6

2026-11-17, вместо Take Back: срабатывает только на убийство кастером — упрощение агента.
