# Классы, перки и скиллы

Каталог шести классов Marrowdeep по данным кода `Assets/Game/Scripts/Editor/Dungeon/DungeonClassLibrary.cs` (ассеты собираются в `Configs/Dungeon/Classes` через `Tools/Game/Dungeon/Build Content`) и дизайн-документам [Классы (дизайн)](#/gameplay/classes), `Progression.md`, `Attributes.md`, лору [Лор](#/world/lore) (русские имена) и памяти проекта `class-system.md`.

- **Билд:** 4 перка + 2 навыка (слоты Q и E). Навык-память (Spell Memory / Prayer Memory) в слоте открывает колесо из 5 заклинаний; все 5 слотов колеса открыты всегда.
- **Открытие по уровню** (`Progression.md`): перки — слоты на 1/5/15/20 ур.; навык Q — 1 ур., навык E (у кастера — второе колесо) — 10 ур.; подклассы — по одному на 30/40/50 ур. в порядке выбора игрока. До подкласса доступны только общие навыки, перки и заклинания (`Subclass = -1`). Заклинания по уровню не открываются.
- **Атрибуты** (`Attributes.md`): Сила / Живучесть / Дух / Знание / Ловкость / Проворство; сумма у класса 64, нейтраль 10.
- **Заклинания на зарядах** не запускают откат после каста (в коде `Cooldown = 1`); у Librarian заряды возвращаются только у костра или навыком Reread.
- Билды хранят навыки и заклинания **по индексу**, перки — **битовой маской по индексу**: новое добавляется в конец списка, заменяется на месте.
- Межклассовых общих перков нет: «общие» перки в каталоге — общие для подклассов одного класса. Стек-ресурсы подклассов выключены (`ResourceMax = 0`), стамины нет.
- Числа «Величина/Длительность» — поля `AbilityDef` как есть; текст эффекта — строка из игры (англ.). Русские имена — из `Lore.md` / `Classes.md` / памяти; где их нет — «не задано».

Каждый класс — на своей странице: лор, факты, гексаграмма атрибутов, открытие по уровням и все навыки, заклинания и перки с иконками из игры, сгруппированные «общие / подкласс 1 / 2 / 3». В рамке под описанием — текст тултипа в игре (эффект и фраза).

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

## Mercenary

```hex
Сила 12
Живучесть 15
Дух 10
Знание 5
Ловкость 10
Проворство 12
```

**Наёмник** · класс (`Id = 0`) · Weapon generalist / Tank / Support · **[страница класса →](#/catalog/class-mercenary)**

Вольный клинок: солдат распущенной армии, спустившийся вниз за монетой. Никому не верен и оссариту не доверяет — простая сталь, а оссарит годится только как плата.

![Shieldbearer](assets/classes/Subclass_Shieldbearer.webp) [Shieldbearer](#/catalog/class-mercenary#shieldbearer) (Щитоносец) · ![Hewer](assets/classes/Subclass_Hewer.webp) [Hewer](#/catalog/class-mercenary#hewer) (Рубака) · ![Captain](assets/classes/Subclass_Captain.webp) [Captain](#/catalog/class-mercenary#captain) (Командир)

| Параметр | Значение |
|---|---|
| Играбелен | да (`IsPlayable = true`) |
| Любимое оружие | Arming Sword + Écu |
| Навыков / заклинаний / перков | 10 / 0 / 17 |

## Librarian

```hex
Сила 6
Живучесть 7
Дух 16
Знание 15
Ловкость 11
Проворство 9
```

**Библиотекарь** · класс (`Id = 1`) · Caster · **[страница класса →](#/catalog/class-librarian)**

Библиотекарь-изгой: Коллегия (имя-заглушка) наверху учит магии по выверенным канонам, а он, хранитель её библиотеки, читал запретные книги Морнхейма из её же хранилища — выгнали. Последние книги империи — в архивах костеведов внизу. Оссарит ему нужен только на свечи, чернила и молчание Дома Весов.

![Flamer](assets/classes/Subclass_Flamer.webp) [Flamer](#/catalog/class-librarian#flamer) (Пламенник) · ![Frostbinder](assets/classes/Subclass_Frostbinder.webp) [Frostbinder](#/catalog/class-librarian#frostbinder) (Стужник) · ![Stormcaller](assets/classes/Subclass_Stormcaller.webp) [Stormcaller](#/catalog/class-librarian#stormcaller) (Громовник)

| Параметр | Значение |
|---|---|
| Играбелен | да (`IsPlayable = true`) |
| Любимое оружие | Magic Staff |
| Навыков / заклинаний / перков | 3 / 11 / 17 |

## Alchemist

```hex
Сила 10
Живучесть 11
Дух 9
Знание 13
Ловкость 10
Проворство 11
```

**Алхимик** · класс (`Id = 2`) · Support / Thrower · **[страница класса →](#/catalog/class-alchemist)**

Выгнанный ученик цехового алхимика: денег на дорогие реагенты нет, вот и полез в жилу за оссаритом — на него наверху покупается всё остальное.

![Physician](assets/classes/Subclass_Physician.webp) [Physician](#/catalog/class-alchemist#physician) (Лекарь) · ![Bombardier](assets/classes/Subclass_Bombardier.webp) [Bombardier](#/catalog/class-alchemist#bombardier) (Подрывник) · ![Mutagenist](assets/classes/Subclass_Mutagenist.webp) [Mutagenist](#/catalog/class-alchemist#mutagenist) (Испытатель)

| Параметр | Значение |
|---|---|
| Играбелен | нет: `IsPlayable` не выставлен, в выборе персонажа помечен «class unavailable» |
| Любимое оружие | не решено |
| Навыков / заклинаний / перков | 8 / 0 / 17 |

## Confessor

```hex
Сила 11
Живучесть 10
Дух 15
Знание 11
Ловкость 8
Проворство 9
```

**Духовник** · класс (`Id = 3`) · Healer / Frontline · **[страница класса →](#/catalog/class-confessor)**

Погребальщик Собора Упокоения: отпевал мёртвых жилы, чтобы не вставали, и собирал десятину. Спустился сам — замаливать «плату мёртвых» Морнхейма. Оссарит для него — только плата Собору; сам он его не касается.

![Infirmarian](assets/classes/Subclass_Infirmarian.webp) [Infirmarian](#/catalog/class-confessor#infirmarian) (Лазаретник) · ![Smiter](assets/classes/Subclass_Smiter.webp) [Smiter](#/catalog/class-confessor#smiter) (Каратель) · ![Apostate](assets/classes/Subclass_Apostate.webp) [Apostate](#/catalog/class-confessor#apostate) (Безбожник)

| Параметр | Значение |
|---|---|
| Играбелен | да (`IsPlayable = true`) |
| Любимое оружие | Morning Star |
| Навыков / заклинаний / перков | 4 / 15 / 18 |

## Huntsman

```hex
Сила 8
Живучесть 9
Дух 6
Знание 11
Ловкость 15
Проворство 15
```

**Ловчий** · класс (`Id = 4`) · Ranged / Trapper · **[страница класса →](#/catalog/class-huntsman)**

Охотник с мёртвых лесов: пыль из отвалов вытравила леса наверху, дичь ушла. Теперь его дичь — твари жилы, трофеи скупает Дом Весов.

![Marksman](assets/classes/Subclass_Marksman.webp) [Marksman](#/catalog/class-huntsman#marksman) (Стрелок) · ![Tracker](assets/classes/Subclass_Tracker.webp) [Tracker](#/catalog/class-huntsman#tracker) (Следопыт) · ![Trapper](assets/classes/Subclass_Trapper.webp) [Trapper](#/catalog/class-huntsman#trapper) (Капканщик)

| Параметр | Значение |
|---|---|
| Играбелен | нет: `IsPlayable` не выставлен, в выборе персонажа помечен «class unavailable» |
| Любимое оружие | луки и арбалеты |
| Навыков / заклинаний / перков | 8 / 0 / 17 |

## Knave

```hex
Сила 8
Живучесть 8
Дух 6
Знание 10
Ловкость 16
Проворство 16
```

**Плут** · класс (`Id = 5`) · Assassin / Poisoner · **[страница класса →](#/catalog/class-knave)**

Гробокопатель: грабил кладбища наверху, Собор гнал его с каждого погоста и грозил костром. Жила — самое большое кладбище в мире, и здесь за то же самое платят. Оссарит для него — только плата; брать он привык то, что на мертвецах.

![Assassin](assets/classes/Subclass_Assassin.webp) [Assassin](#/catalog/class-knave#assassin) (Убийца) · ![Poisoner](assets/classes/Subclass_Poisoner.webp) [Poisoner](#/catalog/class-knave#poisoner) (Отравитель) · ![Thrower](assets/classes/Subclass_Thrower.webp) [Thrower](#/catalog/class-knave#thrower) (Метатель)

| Параметр | Значение |
|---|---|
| Играбелен | да (`IsPlayable = true`) |
| Любимое оружие | кинжал (на 2026-11-03 «ещё не сделан»; сейчас в игре есть Misericorde и Poniard) |
| Навыков / заклинаний / перков | 8 / 0 / 17 |
