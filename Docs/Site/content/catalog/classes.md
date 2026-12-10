# Классы, перки и скиллы

Каталог шести классов Marrowdeep по данным кода `Assets/Game/Scripts/Editor/Dungeon/DungeonClassLibrary.cs`. Правила системы (билд, подклассы, оружие, заклинания) — [Классы: правила системы](#/gameplay/classes); уровни и опыт — [Прогрессия](#/gameplay/progression); формулы атрибутов — [Атрибуты (Гексаграмма)](#/gameplay/attributes).

Каждый класс — на своей странице: лор, факты, гексаграмма атрибутов, открытие по уровням и все навыки, заклинания и перки с иконками из игры, сгруппированные «общие / подкласс 1 / 2 / 3» («общие» — общие для подклассов одного класса). В рамке под описанием — текст тултипа в игре (эффект и фраза). Числа «Величина / Длительность» — поля `AbilityDef` как есть; русские имена — из [Лора](#/world/lore), где их нет — «не задано».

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
Живучесть 12
Дух 5
Знание 3
Ловкость 10
Проворство 8
```

![Mercenary](assets/classes/Class_Mercenary.webp) **Наёмник** · класс (`Id = 0`) · Weapon generalist / Tank / Support · **[страница класса →](#/catalog/class-mercenary)**

Вольный клинок: солдат распущенной армии, спустившийся вниз за монетой. Никому не верен и оссариту не доверяет — простая сталь, а оссарит годится только как плата.

![Shieldbearer](assets/classes/Subclass_Shieldbearer.webp) [Shieldbearer](#/catalog/class-mercenary#shieldbearer) (Щитоносец) · ![Hewer](assets/classes/Subclass_Hewer.webp) [Hewer](#/catalog/class-mercenary#hewer) (Рубака) · ![Captain](assets/classes/Subclass_Captain.webp) [Captain](#/catalog/class-mercenary#captain) (Командир)

| Параметр | Значение |
|---|---|
| Играбелен | да (`IsPlayable = true`) |
| Навыков / заклинаний / перков | 10 / 0 / 16 |

## Archivist

```hex
Сила 5
Живучесть 5
Дух 10
Знание 12
Ловкость 10
Проворство 8
```

![Archivist](assets/classes/Class_Archivist.webp) **Архивариус** · класс (`Id = 1`) · Caster · **[страница класса →](#/catalog/class-archivist)**

Архивариус-изгой: Коллегия (имя-заглушка) наверху учит магии по выверенным канонам, а он, хранитель её архива, читал запретные книги Морнхейма из её же хранилища — выгнали. Последние книги империи — в архивах костеведов внизу. Оссарит ему нужен только на свечи, чернила и молчание Дома Весов.

![Flamer](assets/classes/Subclass_Flamer.webp) [Flamer](#/catalog/class-archivist#flamer) (Пламенник) · ![Frostbinder](assets/classes/Subclass_Frostbinder.webp) [Frostbinder](#/catalog/class-archivist#frostbinder) (Стужник) · ![Stormcaller](assets/classes/Subclass_Stormcaller.webp) [Stormcaller](#/catalog/class-archivist#stormcaller) (Громовник)

| Параметр | Значение |
|---|---|
| Играбелен | да (`IsPlayable = true`) |
| Навыков / заклинаний / перков | 4 / 11 / 16 |

## Alchemist

```hex
Сила 8
Живучесть 9
Дух 7
Знание 10
Ловкость 8
Проворство 8
```

![Alchemist](assets/classes/Class_Alchemist.webp) **Алхимик** · класс (`Id = 2`) · Support / Thrower · **[страница класса →](#/catalog/class-alchemist)**

Выгнанный ученик цехового алхимика: денег на дорогие реагенты нет, вот и полез в жилу за оссаритом — на него наверху покупается всё остальное.

![Physician](assets/classes/Subclass_Physician.webp) [Physician](#/catalog/class-alchemist#physician) (Лекарь) · ![Bombardier](assets/classes/Subclass_Bombardier.webp) [Bombardier](#/catalog/class-alchemist#bombardier) (Подрывник) · ![Mutagenist](assets/classes/Subclass_Mutagenist.webp) [Mutagenist](#/catalog/class-alchemist#mutagenist) (Испытатель)

| Параметр | Значение |
|---|---|
| Играбелен | нет: `IsPlayable` не выставлен, в выборе персонажа помечен «class unavailable» |
| Навыков / заклинаний / перков | 8 / 0 / 17 |

## Confessor

```hex
Сила 8
Живучесть 10
Дух 10
Знание 7
Ловкость 7
Проворство 8
```

![Confessor](assets/classes/Class_Confessor.webp) **Духовник** · класс (`Id = 3`) · Healer / Frontline · **[страница класса →](#/catalog/class-confessor)**

Погребальщик Собора Упокоения: отпевал мёртвых жилы, чтобы не вставали, и собирал десятину. Спустился сам — замаливать «плату мёртвых» Морнхейма. Оссарит для него — только плата Собору; сам он его не касается.

![Infirmarian](assets/classes/Subclass_Infirmarian.webp) [Infirmarian](#/catalog/class-confessor#infirmarian) (Лазаретник) · ![Smiter](assets/classes/Subclass_Smiter.webp) [Smiter](#/catalog/class-confessor#smiter) (Каратель) · ![Apostate](assets/classes/Subclass_Apostate.webp) [Apostate](#/catalog/class-confessor#apostate) (Безбожник)

| Параметр | Значение |
|---|---|
| Играбелен | да (`IsPlayable = true`) |
| Навыков / заклинаний / перков | 4 / 15 / 18 |

## Huntsman

```hex
Сила 7
Живучесть 7
Дух 4
Знание 8
Ловкость 12
Проворство 12
```

![Huntsman](assets/classes/Class_Huntsman.webp) **Ловчий** · класс (`Id = 4`) · Ranged / Trapper · **[страница класса →](#/catalog/class-huntsman)**

Охотник с мёртвых лесов: пыль из отвалов вытравила леса наверху, дичь ушла. Теперь его дичь — твари жилы, трофеи скупает Дом Весов.

![Marksman](assets/classes/Subclass_Marksman.webp) [Marksman](#/catalog/class-huntsman#marksman) (Стрелок) · ![Tracker](assets/classes/Subclass_Tracker.webp) [Tracker](#/catalog/class-huntsman#tracker) (Следопыт) · ![Trapper](assets/classes/Subclass_Trapper.webp) [Trapper](#/catalog/class-huntsman#trapper) (Капканщик)

| Параметр | Значение |
|---|---|
| Играбелен | нет: `IsPlayable` не выставлен, в выборе персонажа помечен «class unavailable» |
| Навыков / заклинаний / перков | 8 / 0 / 17 |

## Knave

```hex
Сила 6
Живучесть 6
Дух 4
Знание 8
Ловкость 13
Проворство 13
```

![Knave](assets/classes/Class_Knave.webp) **Плут** · класс (`Id = 5`) · Assassin / Poisoner · **[страница класса →](#/catalog/class-knave)**

Гробокопатель: грабил кладбища наверху, Собор гнал его с каждого погоста и грозил костром. Жила — самое большое кладбище в мире, и здесь за то же самое платят. Оссарит для него — только плата; брать он привык то, что на мертвецах.

![Assassin](assets/classes/Subclass_Assassin.webp) [Assassin](#/catalog/class-knave#assassin) (Убийца) · ![Poisoner](assets/classes/Subclass_Poisoner.webp) [Poisoner](#/catalog/class-knave#poisoner) (Отравитель) · ![Thrower](assets/classes/Subclass_Thrower.webp) [Thrower](#/catalog/class-knave#thrower) (Метатель)

| Параметр | Значение |
|---|---|
| Играбелен | да (`IsPlayable = true`) |
| Навыков / заклинаний / перков | 8 / 0 / 17 |
