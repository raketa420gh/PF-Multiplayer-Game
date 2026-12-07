# Предметы

Каталог неоружейных предметов по `Assets/Game/Scripts/Editor/Dungeon/DungeonItemLibrary.cs` (`CreateItems`), плюс память проекта (equipment-rework-task, coin-purses, plate-harness-task, bow-animations-task). Оружие, щиты, метательное и факел как оружие — на странице [Оружие](#/catalog/weapons).

- **Id предмета = позиция в списке**, сохранённые тайники ссылаются на неё: новое добавляется только в конец, удалённое мигрирует `StashService` (`ItemsVersion`, сейчас 5).
- **Размер** — клетки сетки инвентаря (ширина×высота). **Цена** — поле `Value`; у ценностей описание «Sells for gold back in town». **Редкость** (`RollsRarity`) — выпадает ли предмет с разной редкостью и аффиксами.
- **Звуки** — набор материала из `ItemDef.Sounds` (`CombatSoundBuilder.LoadItemSet`); нет — «не задано».
- Русских имён предметов в коде нет — «не задано».

## Броня

С 2026-12-06 из одежды остались только головные уборы (решение пользователя, коммит 0edd4d8a, `ItemsVersion = 5`). Все три — жёсткие детали на кости головы.

### Veinworker Hood
**Русское имя: не задано** · броня, голова (`ArmorType.Cloth`)

| Параметр | Значение |
|---|---|
| Слот | `EquipSlot.Head` |
| Броня | 12 |
| Штраф скорости | 0 |
| Бонусы | нет (аффиксы по редкости) |
| Сет | Veinworker |
| Размер / цена | 2×2 / 8 |
| Классы | все |
| Вид | `ArmorVisual.PeasantHead`: скиннинговый мужской капюшон, запечённый в позе покоя в меш в пространстве кости головы |

Дом Весов выдаёт его каждому новому жильщику, любого класса. В стартовом наборе Librarian, Huntsman, Knave. Подгоняется в Equipment Fit как шлем. Последний предмет сета Veinworker: рубаха, обмотки, штаны и сапоги удалены 2026-12-06. Без игрового теста.

**Источник:** `DungeonItemLibrary.cs` Piece("Veinworker Hood"); коммит d0d89928; memory equipment-rework-task.md

### Cervelliere
**Русское имя: не задано** · броня, шлем (`ArmorType.Plate`)

| Параметр | Значение |
|---|---|
| Слот | `EquipSlot.Head` |
| Броня | 30 |
| Штраф скорости | 8 |
| Защита головы (`HeadshotReduction`) | 0.1 |
| Бонусы | +2 Agility |
| Размер / цена | 2×2 / 30 |
| Классы | Mercenary, Huntsman |
| Звуки | `treasure_l` |

Круглая стальная шапочка поверх стёганого чепца: макушка цела, лицо открыто. Самый лёгкий латный шлем в игре.

**Источник:** `DungeonItemLibrary.cs` Helmet("Cervelliere")

### Great Bascinet
**Русское имя: не задано** · броня, шлем (`ArmorType.Plate`)

| Параметр | Значение |
|---|---|
| Слот | `EquipSlot.Head` |
| Броня | 45 |
| Штраф скорости | 16 |
| Защита головы (`HeadshotReduction`) | 0.25 |
| Бонусы | +1 Vitality, +1 Strength |
| Размер / цена | 2×2 / 80 |
| Классы | Mercenary |
| Звуки | `treasure_l` |

Закрытый бацинет, пристёгнутый к плечам: внутрь ничего не пройдёт, голова не поворачивается. Самый тяжёлый шлем в игре.

**Источник:** `DungeonItemLibrary.cs` Helmet("Great Bascinet")

### Plate Harness
**Русское имя: не задано** · броня, грудь (`ArmorType.Plate`) — удалена

| Параметр | Значение |
|---|---|
| Броня | 95 |
| Штраф скорости | 22 |
| Бонусы | +2 Vitality, +1 Strength, −1 Dexterity |
| Классы | Mercenary, Confessor |
| Цена | 150 |
| Модель | одна Tripo-оболочка, натянутая на риг и скиннинговая (`BattleCharacterBuilder.PlateHarness.cs`) |

В игре с 2026-11-14; характеристики — предложение агента, пользователь их не подтвердил. Удалена из предметов 2026-12-06 вместе с одеждой Veinworker (`s_removedClothes`); код модели, `OutfitPart.PlateHarness` и `ArmorVisual.PlateHarness` оставлены неиспользуемыми. Спецификация — [Plate Harness](#/art/plate-harness).

**Источник:** memory plate-harness-task.md, equipment-rework-task.md

### Veinworker Shirt / Wraps / Trousers / Boots
**Русское имя: не задано** · броня, сет Veinworker (`ArmorType.Cloth`) — удалены

| Параметр | Значение |
|---|---|
| Состав | рубаха, обмотки, штаны, сапоги |
| Статы | старые статы сета Peasant (точные числа в текущем коде отсутствуют — неизвестно) |
| Удалены | 2026-12-06, `ItemsVersion 5`, id 36–39 в `s_removedClothes` |

Этап 1 переработки экипировки (2026-10-18) оставил один универсальный сет Veinworker и убрал украшения и 8 других сетов. 2026-12-06 по задаче пользователя удалена вся одежда, кроме головных уборов.

**Источник:** memory equipment-rework-task.md

## Расходники

Время питья (`DrinkTime`) = длина клипа питья, 129 кадров = 2.15 с при базовой скорости действий.

| Предмет | Эффект (`ConsumableEffect`) | Величина | Длительность | Время использования | Стак | Размер | Цена | Звуки |
|---|---|---|---|---|---|---|---|---|
| Bandage | `HealInstant` | 15 HP | — | 4 с | 3 | 1×1 | 5 | `bandage` |
| Potion of Healing | `HealOverTime` | 20 HP | 20 с | 2.15 с | 3 | 1×1 | 12 | `potion` |
| Potion of Protection | `Protection` | 10 | 24 с | 2.15 с | 3 | 1×1 | 14 | `potion` |
| Surgical Kit | `HealInstant` | 100 HP | — | 12 с | 1 | 2×2 | 30 | `surgical` |
| Ale | `Haste` | 6 | 15 с | 2.15 с | 2 | 1×1 | 8 | `ale` |
| Troll's Blood | `HealOverTime` | 45 HP | 30 с | 2.15 с | 1 | 1×1 | 40 | `potion` |
| Potion of Invisibility | `Invisibility` | — | 8 с | 2.15 с | 2 | 1×1 | 30 | `potion` |
| Torch | `Light` | 5 м | 60 с | 0 | 1 | 1×2 | 3 | `torch` |

### Bandage
**Русское имя: не задано** · расходник, лечение

| Параметр | Значение |
|---|---|
| Эффект | +15 HP через несколько секунд (`HealInstant`) |
| Время использования | 4 с |
| Стак / размер / цена | 3 / 1×1 / 5 |

Перевязать рану. Есть в стартовом наборе всех классов (Mercenary ×3, остальные ×2). Mercenary с перком Used to Wounds лечится бинтами на 30% больше.

**Источник:** `DungeonItemLibrary.cs` Consumable("Bandage")

### Potion of Healing
**Русское имя: не задано** · расходник, зелье

| Параметр | Значение |
|---|---|
| Эффект | 20 HP за 20 с (`HealOverTime`) |
| Время использования | 2.15 с |
| Стак / размер / цена | 3 / 1×1 / 12 |

Стартовый набор Alchemist (×2). Перки Alchemist Potion Lore, Provident, Generous Flask усиливают зелья.

**Источник:** `DungeonItemLibrary.cs` Consumable("Potion of Healing")

### Potion of Protection
**Русское имя: не задано** · расходник, зелье

| Параметр | Значение |
|---|---|
| Эффект | щит, поглощающий физический урон, величина 10 (`Protection`) |
| Длительность | 24 с |
| Стак / размер / цена | 3 / 1×1 / 14 |

**Источник:** `DungeonItemLibrary.cs` Consumable("Potion of Protection")

### Surgical Kit
**Русское имя: не задано** · расходник, лечение

| Параметр | Значение |
|---|---|
| Эффект | полное лечение, 100 HP (`HealInstant`) |
| Время использования | 12 с, всё время уязвим |
| Стак / размер / цена | 1 / 2×2 / 30 |

**Источник:** `DungeonItemLibrary.cs` Consumable("Surgical Kit")

### Ale
**Русское имя: не задано** · расходник, напиток

| Параметр | Значение |
|---|---|
| Эффект | ускоряет шаг, величина 6 (`Haste`) |
| Длительность | 15 с |
| Стак / размер / цена | 2 / 1×1 / 8 |

«Жидкая храбрость».

**Источник:** `DungeonItemLibrary.cs` Consumable("Ale")

### Troll's Blood
**Русское имя: не задано** · расходник, зелье

| Параметр | Значение |
|---|---|
| Эффект | 45 HP за 30 с (`HealOverTime`) |
| Стак / размер / цена | 1 / 1×1 / 40 |

Густая зелёная кровь, медленно стягивает даже тяжёлые раны.

**Источник:** `DungeonItemLibrary.cs` Consumable("Troll's Blood")

### Potion of Invisibility
**Русское имя: не задано** · расходник, зелье

| Параметр | Значение |
|---|---|
| Эффект | монстры и игроки теряют тебя из виду (`Invisibility`) |
| Длительность | 8 с |
| Стак / размер / цена | 2 / 1×1 / 30 |

**Источник:** `DungeonItemLibrary.cs` Consumable("Potion of Invisibility")

### Torch
**Русское имя: не задано** · расходник света / оружие левой руки

| Параметр | Значение |
|---|---|
| Эффект | свет 5 м вокруг левой руки (`Light`) |
| Топливо | 60 с; брошенный факел горит до конца топлива (время горения хранится в `Seed` стека) |
| Стак / размер / цена | 1 / 1×2 / 3 |

Тьма — главная опасность катакомб. Есть в стартовом наборе всех классов. Боевые данные — на странице [Оружие](#/catalog/weapons).

**Источник:** `DungeonItemLibrary.cs` Consumable("Torch")

## Утилиты

### Campfire Kit
**Русское имя: не задано** · утилита (`UtilityKind.Campfire`)

| Параметр | Значение |
|---|---|
| Эффект | ставит костёр; отдых у него лечит, возвращает заряды заклинаний и Second Wind |
| Время использования | 4 с |
| Стак / размер / цена | 1 / 2×2 / 20 |
| Звуки | `campfire` |

В стартовом наборе Librarian и Confessor. По `Classes.md`: серый костёр горит 18 с, как junk Campfire Kit в DaD.

**Источник:** `DungeonItemLibrary.cs` Utility("Campfire Kit"); `Classes.md`

### Lockpick
**Русское имя: не задано** · утилита (`UtilityKind.Lockpick`)

| Параметр | Значение |
|---|---|
| Эффект | открывает одну запертую дверь или сундук |
| Время использования | 0 |
| Стак / размер / цена | 3 / 1×1 / 6 |
| Звуки | `lockpick` |

В стартовом наборе Knave. По `Attributes.md` взлом без отмычки возможен на пороге Проворства.

**Источник:** `DungeonItemLibrary.cs` Utility("Lockpick")

### Francisca Axe / Throwing Knife
**Русское имя: не задано** · утилита (`UtilityKind.ThrowingWeapon`)

| Параметр | Значение |
|---|---|
| Francisca Axe | урон 18, бросок 0.5 с, стак 2, 1×2, цена 12, звуки `francisca` |
| Throwing Knife | урон 14, бросок 0.4 с, стак 2, 1×2, цена 10, звуки `throwknife` |

Метательное на поясе; подробно — на странице [Оружие](#/catalog/weapons).

**Источник:** `DungeonItemLibrary.cs` Utility(...)

## Сумки

### Tattered Pouch
**Русское имя: не задано** · поясная сумка (`ItemKind.Pouch`)

| Параметр | Значение |
|---|---|
| Эффект | +4 клетки сумки, носится в слоте сумки |
| Размер / цена | 1×1 / 15 |
| Звуки | `leather` |

Потёртая поясная сумка.

**Источник:** `DungeonItemLibrary.cs` (ItemDef Tattered Pouch)

## Кошельки для монет

Монеты бросают на кошелёк — они ложатся внутрь; Ctrl-перетаскивание кошелька достаёт один полный стак; оплата и продажа берут/кладут монеты в кошельки (`InventoryComponent.CountCoins/RemoveCoins/AddCoins`). Монеты внутри хранятся в `Seed` стека. Сделано 2026-12-06 (9a888685); в сессии Fusion (насыпать/достать) не проверено; звуки (DaD GoldBag / GoldChest alike) никто не слушал.

### Small Coin Pouch
**Русское имя: не задано** · кошелёк

| Параметр | Значение |
|---|---|
| Вместимость | 250 монет |
| Размер / цена | 1×2 / 10 |
| Звуки | `coinpurse` (от `leather`) |
| Выпадение | обычные (0.4) и богатые (0.8) сундуки |

Кожаный кошелёк на завязках. Размер и вместимость — спецификация пользователя; имя, цена, шансы из сундуков — выбор агента.

**Источник:** `DungeonItemLibrary.cs` Purse("Small Coin Pouch"); memory coin-purses.md

### Coin Sack
**Русское имя: не задано** · кошелёк

| Параметр | Значение |
|---|---|
| Вместимость | 2500 монет |
| Размер / цена | 2×2 / 40 |
| Звуки | `coinpurse` |
| Выпадение | 0.5% только из кучи золота (`LootTableConfig._rare`, таблица Treasury) |

Тяжёлый, дважды прошитый мешок ростовщика. Шанс и размер — пользователя; имя и цена — выбор агента.

**Источник:** `DungeonItemLibrary.cs` Purse("Coin Sack"); memory coin-purses.md

### Coin Chest
**Русское имя: не задано** · кошелёк

| Параметр | Значение |
|---|---|
| Вместимость | 25 000 монет |
| Размер / цена | 3×2 / 150 |
| Звуки | `coinchest` (от `treasure_l`) |
| Выпадение | 0.1% только из кучи золота |

Окованный железом сундучок казначея Морнхейма. Модель и иконка процедурные (иконка — рендер модели).

**Источник:** `DungeonItemLibrary.cs` Purse("Coin Chest"); memory coin-purses.md

## Боеприпасы

| Предмет | Для | Стак | Размер | Цена |
|---|---|---|---|---|
| Crossbow Bolts | Crossbow: каждая перезарядка берёт болт из сумки | 20 | 1×1 | 1 |
| Arrows | Recurve Bow: каждый выстрел берёт стрелу; россыпь тратится первой | 20 | 1×3 | 1 |
| Quiver | Recurve Bow: 50 стрел, тратится после россыпи; пустой исчезает | 50 | 1×3 | 1 |

### Crossbow Bolts
**Русское имя: не задано** · боеприпас

| Параметр | Значение |
|---|---|
| Стак / размер / цена | 20 / 1×1 / 1 |

В стартовом наборе Huntsman (×20, в сумке).

**Источник:** `DungeonItemLibrary.cs` Treasure(Bolts)

### Arrows / Quiver
**Русское имя: не задано** · боеприпас

| Параметр | Значение |
|---|---|
| Arrows | стак 20, 1×3, цена 1 |
| Quiver | стак 50, 1×3, цена 1 |

Добавлены 2026-10-29 по выбору пользователя «пачка стрел». На бедре висит до 10 стрел (min(10 − потрачено, в сумке)), R пополняет их без расхода. Квартирмейстер продаёт оба.

**Источник:** `DungeonItemLibrary.cs`; memory bow-animations-task.md

## Ценности

Продаются в городе («Sells for gold back in town»). Звуки по материалу: `treasure_s` / `treasure_l` (мелкая/крупная утварь), `gem`, `necklace`, `ore`.

| Предмет | Размер | Стак | Цена | Редкость | Звуки |
|---|---|---|---|---|---|
| Gold Coins | 1×1 | 25 | 1 | — | — |
| Gold Coin Purse | 1×1 | 1 | 100 | — | — |
| Gold Coin Bag | 2×2 | 1 | 500 | — | — |
| Ruby | 1×1 | 3 | 12 | да | `gem` |
| Emerald | 1×1 | 3 | 12 | да | `gem` |
| Sapphire | 1×1 | 3 | 12 | да | `gem` |
| Diamond | 1×1 | 3 | 25 | да | `gem` |
| Tiger's Eye | 1×1 | 3 | 10 | да | `gem` |
| Agate | 1×1 | 3 | 8 | да | `gem` |
| Pearl Necklace | 1×1 | 1 | 80 | да | `necklace` |
| Ancient Scroll | 1×1 | 3 | 60 | да | — |
| Gold Goblet | 1×1 | 1 | 35 | — | `treasure_s` |
| Gold Candlestick | 1×1 | 1 | 50 | — | `treasure_s` |
| Silver Chalice | 1×1 | 1 | 28 | — | `treasure_s` |
| Gold Chalice | 1×1 | 1 | 40 | — | `treasure_s` |
| Silver Candlestick | 1×1 | 1 | 30 | — | `treasure_s` |
| Gold Candelabrum | 2×2 | 1 | 90 | — | `treasure_l` |
| Silver Candelabrum | 2×2 | 1 | 55 | — | `treasure_l` |
| Gold Jug | 1×2 | 1 | 70 | — | `treasure_l` |
| Silver Jug | 1×2 | 1 | 42 | — | `treasure_l` |
| Gold Fork / Silver Fork | 1×1 | 1 | 15 / 9 | — | `treasure_s` |
| Gold Spoon / Silver Spoon | 1×1 | 1 | 14 / 8 | — | `treasure_s` |
| Gold Chain / Silver Chain | 1×1 | 1 | 45 / 26 | — | `necklace` |
| Gold Bracelet / Silver Bracelet | 1×1 | 1 | 40 / 22 | — | `necklace` |
| Gold Crown | 2×2 | 1 | 220 | — | — |
| Gold Ingot | 1×1 | 3 | 90 | — | `ore` |
| Silver Ingot | 1×1 | 3 | 50 | — | `ore` |
| Gold Ore | 1×1 | 5 | 18 | — | `ore` |

### Gold Coins
**Русское имя: не задано** · валюта

| Параметр | Значение |
|---|---|
| Стак / размер / цена | 25 / 1×1 / 1 |

Монеты; складываются в кошельки (см. выше).

**Источник:** `DungeonItemLibrary.cs` Treasure("Gold Coins")

### Gold Coin Purse / Gold Coin Bag
**Русское имя: не задано** · ценность (старые)

| Параметр | Значение |
|---|---|
| Gold Coin Purse | 1×1, цена 100 |
| Gold Coin Bag | 2×2, цена 500 |

Старые ценности-«мешки монет» без вместимости; оставлены при введении настоящих кошельков (выбор агента).

**Источник:** `DungeonItemLibrary.cs`; memory coin-purses.md

### Gold Crown
**Русское имя: не задано** · ценность

| Параметр | Значение |
|---|---|
| Размер / цена | 2×2 / 220 |

Самая дорогая ценность в библиотеке.

**Источник:** `DungeonItemLibrary.cs` Treasure("Gold Crown")

## Материалы

Сырьё из катакомб; пока только на продажу.

| Предмет | Размер | Стак | Цена | Звуки |
|---|---|---|---|---|
| Leather Scraps | 1×1 | 5 | 2 | `leather` |
| Simple Leather | 1×1 | 5 | 5 | `leather` |
| Thick Leather | 1×2 | 1 | 14 | `leather` |
| Cloth Scraps | 1×1 | 5 | 2 | `fabric` |
| Simple Cloth | 1×1 | 5 | 4 | `fabric` |
| Sturdy Cloth | 1×2 | 1 | 12 | `fabric` |
| Metal Scraps | 1×1 | 5 | 3 | `ore` |
| Metal Ingot | 1×1 | 1 | 20 | `ore` |
| Empty Bottle | 1×1 | 1 | 2 | `potion` |

## Ключи

Ключей в библиотеке предметов нет (не задано). Запертые двери и сундуки открывает Lockpick.
