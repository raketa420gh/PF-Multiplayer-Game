# Классы: правила системы

Шесть классов: **Mercenary** (`Id = 0`), **Archivist** (1), **Alchemist** (2), **Confessor** (3), **Huntsman** (4), **Knave** (5). Здесь только правила, общие для всех классов. Остальное лежит в одном месте каждое:

- роли, навыки, заклинания, перки, числа, стартовые наборы, история правок — [каталог классов](#/catalog/classes) и страницы [Mercenary](#/catalog/class-mercenary), [Archivist](#/catalog/class-archivist), [Alchemist](#/catalog/class-alchemist), [Confessor](#/catalog/class-confessor), [Huntsman](#/catalog/class-huntsman), [Knave](#/catalog/class-knave);
- уровни, слоты, опыт — [Прогрессия](#/gameplay/progression);
- атрибуты, формулы и базовые статы классов — [Атрибуты (Гексаграмма)](#/gameplay/attributes);
- устройство в коде — [Код → Классы, скиллы, эффекты](#/code/abilities); лор, цитаты и описания подклассов — [Лор](#/world/lore).

Данные классов — `Editor/Dungeon/DungeonClassLibrary.cs`, ассеты `Configs/Dungeon/Classes` собирает `Tools/Game/Dungeon/Build Content`.

## Билд
- **4 перка + 2 навыка** (слоты Q и E). Когда открывается каждый слот — в [Прогрессии](#/gameplay/progression).
- Навык-память в слоте открывает колесо из 5 заклинаний. У Archivist колесо привязано к навыку, а не к слоту: Spell Memory I открывает колесо I, Spell Memory II — колесо II; чтобы играть в два колеса, один ставят в один слот, второй — в другой (2026-12-10). У Confessor один навык Prayer Memory ставится в оба слота: в слоте Q — колесо I, в слоте E — колесо II. Все 5 слотов колеса открыты всегда.
- Каждый навык, заклинание и перк либо общий для класса (`Subclass = -1`), либо принадлежит одному подклассу. Межклассовых общих перков нет.
- Билд хранится индексами: навыки и заклинания — по индексу в списке класса, перки — битовой маской. Поэтому новое добавляется в конец списка, а замена делается на месте.
- Стамины нет.

## Подклассы
- У каждого класса три подкласса (`ClassConfig.Subclasses`), выбираются вкладками на странице Skills. Открываются по одному на 30 / 40 / 50 уровне, до этого доступно только общее.
- Активен один подкласс: доступны общие записи и записи активного подкласса. При смене подкласса билд обрезается до доступного (`PlayerSessionComponent.FitBuild`). Выбор хранится под ключом `subclass`.
- Ресурс-стеки подклассов (`AdventurerComponent.Resource`, `SubclassDefinition.ResourceMax`) в коде есть, но выключены: у всех подклассов `ResourceMax = 0`.

## Оружие и броня
- Доступ к оружию задаётся по `WeaponClass` (`ClassConfig.AllowedWeapons`); предмет может дополнительно ограничить список классов (`WeaponItemConfig.Classes`): Magic Staff — Archivist и Confessor, Viking Sword — только Mercenary.
- Метательное (Francisca Axe, Throwing Knife) и факел — утилиты, их доступ классом не ограничен.
- Перк Mercenary **Anything Sharp** (Hewer) снимает ограничение по оружию.
- Броня ограничивается списком классов предмета (`ArmorItemConfig.Classes`); перк Confessor **Iron Vestments** (`PerkEffect.PlateWear`) разрешает любые латы.

## Заклинания
- Читать заклинание можно только с фокусом в руках — посохом или книгой (`ClassConfig.Focus`, `AdventurerComponent.HasFocus`).
- Лечащие, защитные и усиливающие заклинания (Heal, Shield, Buff) любого класса действуют на искателя под прицелом, при промахе — на самого заклинателя.
- Заклинания на зарядах не запускают откат после каста: следующий каст доступен сразу, пока есть заряды (в коде `Cooldown = 1`).
- Заряды возвращает отдых сидя; у зажжённого костра — в 4 раза быстрее (`SimulateSpellRecovery`, `FireRestBoost`). Навыки с флагом `AbilityFlags.Campfire` (Second Wind) возвращаются только у костра, за время своего `Cooldown`. Расхождение: описание Archivist в игре говорит, что заряды возвращаются только у костра.
- Наземные заклинания показывают круг на земле под прицелом во время каста (`SpellMarkerView`), не дальше `Range`. Тип наведения — `AbilityConfig.Targeting`: Self / Hitscan / Ground / Projectile / Aura.
