# Предметы

Каталог неоружейных предметов по `Assets/Game/Scripts/Editor/Dungeon/DungeonItemLibrary.cs` (`CreateItems`), плюс память проекта (equipment-rework-task, coin-purses, plate-harness-task, bow-animations-task). Оружие, щиты, метательное и факел как оружие — на странице [Оружие](#/catalog/weapons).

- **Id предмета = позиция в списке `CreateItems()` + 1** (0 — пусто), сохранённые тайники ссылаются на него: новое добавляется только в конец, удалённое мигрирует `StashService` (`ItemsVersion`, сейчас 5).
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

Дом Весов выдаёт его каждому новому жильщику, любого класса. В стартовом наборе Archivist, Huntsman, Knave. Подгоняется в Equipment Fit как шлем. Последний предмет сета Veinworker: рубаха, обмотки, штаны и сапоги удалены 2026-12-06. Без игрового теста.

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
| Классы | Mercenary; Huntsman — после узла Iron Cap (`_isLightHelmet`) |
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

### Leather Coif
**Русское имя: не задано** · броня, шлем (`ArmorType.Leather`) · id 86

| Параметр | Значение |
|---|---|
| Слот | `EquipSlot.Head` |
| Броня | 12 |
| Штраф скорости | 2 |
| Защита головы (`HeadshotReduction`) | 0.05 |
| Размер / цена | 2×2 / 12 |
| Классы | любой |
| Звуки | `leather` |
| Где | Armourer; обычные сундуки (0.8), гробы и повешенные (0.6) |

Сшитая кожа на черепе и ушах, завязки под подбородком так и не завязаны. Tripo-модель на кости головы; модель режется по ободу на шапку (`Cap`) и лямки (`Straps`, Unity `Cloth`: верх пришит, кончики отходят до ~5 см). Посадка — AnimationEditor → Equipment Fit → `LeatherCoif`; отдельная сборка — Tools/Game/Dungeon/Build Leather Coif.

**Источник:** `DungeonItemLibrary.cs` Helmet("Leather Coif"), `DungeonContentBuilder.BuildCoif`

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

### Pauper set
**Голытьба** · броня, сет Pauper (`ArmorType.Cloth`). Концепт утверждён пользователем 2026-12-07, в игре с 2026-12-09 (id 82–85)

Самый слабый комплект в игре. Шлема и плаща нет. Базовых статов нет, только аффиксы по редкости (`RollsRarity = true`). Рубаха 2×3, остальное 2×2; цена 3 / 3 / 2 / 2 (предложение агента). Носить может любой класс. Голытьба в долине — это те, кто пришёл к Устью без гроша: им Дом Весов не выдаёт даже худа.

| Слот | Id | По-русски | Броня | Скорость | Вид |
|---|---|---|---|---|---|
| Chest | `Pauper's Shirt` | Грязная рубаха | 5 | штраф 3 | Посконная рубаха до бёдер серо-бурого цвета с надорванным воротом, пятном пота и копоти на спине, заплатой другого цвета на рукаве. Подпоясана пеньковой верёвкой |
| Legs | `Pauper's Breeches` | Рваные портки | 4 | штраф 3 | Холщовые штаны с протёртыми до дыр коленями. Низ обмотан бечёвкой под коленом, одна штанина короче другой |
| Hands | `Rawhide Bracers` | Сыромятные наручи | 3 | штраф 2 | Две полосы дешёвой сыромятной кожи на предплечье, стянуты шнуром. Кожаная петля между большим и указательным пальцами закрывает только край ладони, пальцы и тыльная сторона кисти голые |
| Feet | `Bast Shoes` | Лапти | 2 | **бонус +5** | Лапти из лыка с соломой, надетые поверх грязных онуч и подвязанные оборами до икры. Из одного торчит солома |

**Весь комплект:** броня 14 (у Veinworker Hood одной 12). Штраф 8, бонус +5, итого −3. Лапти считаются ботами: ботинки не дают штрафа, а прибавляют скорость. Цитаты для тултипов — в [Lore.md](#/world/lore) → «Снаряжение».

**Модели:** четыре модели Tripo, посаженные на тело игрока и доведённые руками в `Docs/ArtSource/Blender/PauperSet.blend` (петля наруча обведена вокруг большого пальца, правый наруч — зеркало левого); в игру идут одним FBX `Assets/Game/Models/Armor/Pauper/PauperSet.fbx`, 25 тыс. треугольников на комплект. Весь путь — [Подгонка одежды в Blender](#/pipelines/clothes-fit).

**В игре:** предметы в конце `DungeonItemLibrary` (`Pauper(...)`, id 82–85). Каждый — своя скиннинговая часть модели персонажа (`OutfitPart.PauperShirt / PauperBreeches / RawhideBracers / BastShoes`, облики `ArmorVisual.PauperChest / PauperHands / PauperLegs / PauperFeet`) со своим материалом. Тело под одеждой не скрывается, кроме ступней под лаптями: у рубахи открыт ворот, у портков дыры на коленях. Звуки: `fabric`, у наручей `leather`.

**Стартовая одежда (2026-12-09):** рубаха, портки и лапти входят в стартовый набор каждого класса (`DungeonClassLibrary.StartingClothes`, добавляются к набору класса в `DungeonContentBuilder.BuildClasses`); наручи — только из добычи. Новый персонаж ещё до первого входа в хаб показан на экране выбора в стартовом наборе своего класса (`ClassConfig.StartingEquipment`, `StashService.HasKit`). Уже созданные персонажи одежду не получают — только через Reset Kit.

**Где взять:** бронник Освин Тарн в хабе (как любая броня, монета за штуку); лут — обычные сундуки (вес 0,9, как Veinworker Hood), гробы и висельники (0,8), бочки и ящики (0,6). Веса лута — предложение агента.

**Не сделано:** посадка на женское тело (сейчас все игроки мужские; на женском теле бёдра и грудь пробивают ткань); шаги в лаптях как самый мягкий тип обуви — задача FootstepSurfaces; человеком в игре комплект не проверен — только автотест на хосте в хабе 2026-12-09 (все четыре вещи надеваются в свои слоты, броня +14, скорость −3, части видны от первого лица и со стороны).

#### Промпт концепт-листа (одно изображение, 4 части × перед/зад)

```
Game asset concept sheet, orthographic turnaround, dark grim medieval fantasy, realistic hand-painted style.
One single image on a plain light-grey background, a clean 4x2 grid: four separate clothing pieces, each shown
twice side by side — FRONT view on the left, BACK view on the right. No mannequin, no body, no head, no hands —
garments only, laid out flat-on as if worn by an invisible person, symmetrical neutral pose, even flat studio
lighting, no cast shadows, no perspective, same scale for every piece. Small clean caption under each view:
"SHIRT FRONT", "SHIRT BACK", "BREECHES FRONT", "BREECHES BACK", "BRACERS FRONT", "BRACERS BACK",
"BAST SHOES FRONT", "BAST SHOES BACK".

Set theme: the poorest beggar's clothing in the game, worn by a penniless miner, dirty, faded, patched, torn.
Muted palette: grey-brown undyed linen, dull ochre, soot black, raw tan leather, straw yellow.

1. Shirt: long coarse undyed hemp linen peasant shirt down to the hips, loose long sleeves, torn slit collar,
   one sleeve has a patch of differently coloured cloth, sweat and soot stain on the back, frayed hem,
   belted at the waist with a knotted hemp rope.
2. Breeches: baggy coarse canvas trousers, knees worn through into holes, frayed edges, legs tied with twine
   just below the knee, one leg slightly shorter than the other, simple drawstring waist.
3. Bracers (pair, left and right): two cheap rawhide leather strips wrapped around the forearm only, laced with
   a thin cord, ending at the wrist with a narrow leather loop that passes between thumb and index finger and
   covers only the edge of the palm; fingers and back of the hand stay bare (show the loop empty).
4. Bast shoes (pair): woven birch-bark bast shoes with straw mixed in, worn over dirty linen foot wraps (onuchi),
   tied with long thin cords criss-crossed up to mid-calf, a few straw ends sticking out of one shoe.

Clear readable silhouettes and seams for 3D modelling reference, high detail on fabric weave, tears and stitching.
No weapons, no armour plates, no jewellery, no helmet, no cloak, no text other than the captions, no watermark.
```

### Veinworker Shirt / Wraps / Trousers / Boots
**Русское имя: не задано** · броня, сет Veinworker (`ArmorType.Cloth`) — удалены

| Параметр | Значение |
|---|---|
| Состав | рубаха, обмотки, штаны, сапоги |
| Статы | старые статы сета Peasant (точные числа в текущем коде отсутствуют — неизвестно) |
| Удалены | 2026-12-06, `ItemsVersion 5`, id 36–39 в `s_removedClothes` |

Этап 1 переработки экипировки (2026-10-18) оставил один универсальный сет Veinworker и убрал украшения и 8 других сетов. 2026-12-06 по задаче пользователя удалена вся одежда, кроме головных уборов.

**Источник:** memory equipment-rework-task.md

### Комплекты классов, плащи и кольца
Двенадцать комплектов, пять плащей и девять колец — на отдельной странице: [Комплекты классов](#/catalog/outfits).

## Расходники

Время питья (`DrinkTime`) = длина клипа питья, 129 кадров = 2.15 с при базовой скорости действий.

Тип лечения пишется в подсказке строкой под видом предмета (`ConsumableItemConfig.HealingLabel`): **Physical Healing** — бинт и сыворотка (`HealInstant`, растёт от Physical Healing), **Magical Healing** — зелья (`HealOverTime`, от Magical Healing). У заклинаний и навыков лечения так же (`AbilityConfig.HealingLabel`, в строке деталей): Heal / Healing Touch — по `DamageType`, Area Heal — магическое.

| Предмет | Эффект (`ConsumableEffect`) | Величина | Длительность | Время использования | Стак | Размер | Цена | Звуки |
|---|---|---|---|---|---|---|---|---|
| Bandage | `HealInstant` | 15 HP | — | 4 с | 3 | 1×1 | 5 | `bandage` |
| Potion of Healing | `HealOverTime` | 20 HP | 20 с | 2.15 с | 3 | 1×1 | 12 | `potion` |
| Potion of Protection | `Protection` | 10 | 24 с | 2.15 с | 3 | 1×1 | 14 | `potion` |
| Marrow Serum | `HealInstant` | 100 HP | — | 12 с | 1 | 2×2 | 30 | `serum` (drop/pickup ← `potion`) |
| Ale | `Haste` | 6 | 15 с | 2.15 с | 2 | 1×1 | 8 | `ale` |
| Troll's Blood | `HealOverTime` | 45 HP | 30 с | 2.15 с | 1 | 1×1 | 40 | `potion` |
| Potion of Invisibility | `Invisibility` | — | 8 с | 2.15 с | 2 | 1×1 | 30 | `potion` |
| Torch | `Light` | 5 м | 60 с | 0 | 1 | 1×2 | 3 | `torch` |

### Bandage
**Русское имя: не задано** · расходник, физическое лечение. Перевязать рану: лечит через несколько секунд. Модель — Tripo `Models/Items/Bandage` (рулон 10 см, на полу лежит на боку), в руке стоит в кулаке как бутылка и видна всё время перевязки. В стартовом наборе Alchemist, Confessor, Huntsman и Knave (×2); Mercenary и Archivist начинают без бинтов (с 2026-12-10).

### Potion of Healing
**Русское имя: не задано** · расходник, зелье. Стартовый набор Alchemist (×2). Перки Alchemist Potion Lore, Provident, Generous Flask усиливают зелья.

### Potion of Protection
**Русское имя: не задано** · расходник, зелье. Щит, поглощающий физический урон.

### Marrow Serum
**Русское имя: Сыворотка мозга** · расходник, лечение. Шприц с настойкой ossarite: полное лечение после долгого укола; всё время использования уязвим. Модель — Tripo `Models/Items/MarrowSerum` (шприц 24 см с тремя кольцами), в кулаке иглой вниз. Использование (`BusyInject`, клипы `InjectFp` / `InjectRelease`): правая рука вгоняет иглу в левое плечо спереди и медленно давит поршень; при конце или отмене шприц выдёргивается (звук `release`). В FP рука уходит из кадра — выбор пользователя 2026-12-15 («честно в плечо»).

### Ale
**Русское имя: не задано** · расходник, напиток. Ускоряет шаг. «Жидкая храбрость».

### Troll's Blood
**Русское имя: не задано** · расходник, зелье. Густая зелёная кровь, медленно стягивает даже тяжёлые раны.

### Potion of Invisibility
**Русское имя: не задано** · расходник, зелье. Монстры и игроки теряют тебя из виду.

### Torch
**Русское имя: не задано** · расходник света / оружие левой руки. Свет вокруг левой руки; брошенный факел горит до конца топлива (время горения хранится в `Seed` стека). Тьма — главная опасность катакомб. Есть в стартовом наборе всех классов. Боевые данные — [Оружие → Torch](#/catalog/weapons#torch).

## Утилиты

### Campfire Kit
**Русское имя: не задано** · утилита (`UtilityKind.Campfire`)

| Параметр | Значение |
|---|---|
| Эффект | ставит костёр; отдых у него лечит, возвращает заряды заклинаний и Second Wind |
| Время использования | 4 с |
| Стак / размер / цена | 1 / 2×2 / 20 |
| Звуки | `campfire` |

В стартовом наборе Archivist и Confessor. По [Классам (дизайн)](#/gameplay/classes): серый костёр горит 18 с, как junk Campfire Kit в DaD.

Модель — связка хвороста 45 см, перетянутая верёвкой (Tripo, `Models/Items/CampfireKit`); в руке держится за верёвку. Звук доставания взят у факела.

**Источник:** `DungeonItemLibrary.cs` Utility("Campfire Kit")

### Lockpick
**Русское имя: не задано** · утилита (`UtilityKind.Lockpick`)

| Параметр | Значение |
|---|---|
| Эффект | открывает одну запертую дверь или сундук |
| Время использования | 0 |
| Стак / размер / цена | 3 / 1×1 / 6 |
| Звуки | `lockpick` |

В стартовом наборе Knave. По [Атрибутам](#/gameplay/attributes) взлом без отмычки возможен на пороге Проворства.

**Источник:** `DungeonItemLibrary.cs` Utility("Lockpick")

### Francisca Axe / Throwing Knife
**Русское имя: не задано** · утилита (`UtilityKind.ThrowingWeapon`). Метательное на поясе; числа и описание — [Оружие → Francisca Axe](#/catalog/weapons#francisca-axe), [Throwing Knife](#/catalog/weapons#throwing-knife).

Модели Tripo: франциска 45 см (`Models/Items/Francisca`), нож 30 см с кольцом на навершии (`Models/Items/ThrowingKnife`). В руке — за конец топорища / обмотку рукояти, лезвие к костяшкам. Летит сама модель, кувыркаясь через голову (2 оборота в секунду, в момент броска остриё вверх). Попав в стену, пол или дверь, застревает тем, чем бьёт: нож — остриём, франциска — лезвием, топорище наружу и вниз (точка `Tip` в префабе предмета, глубина 6 см); такой предмет поднимается как обычный. Попавший в тело падает на пол. Лежит 300 с, как любой предмет на полу (исчезновение через ~30 с — на потом, по итогам тестов).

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
| Crossbow Bolts | Crossbow: каждая перезарядка берёт болт из сумки; выпущенный можно подобрать | 20 | 1×1 | 1 |
| Arrows | Recurve Bow: каждый выстрел берёт стрелу; россыпь тратится первой; выпущенную можно подобрать | 20 | 1×3 | 1 |
| Quiver | Recurve Bow: 50 стрел, тратится после россыпи; пустой исчезает; подобранные стрелы ложатся россыпью | 50 | 1×3 | 1 |

### Crossbow Bolts
**Русское имя: не задано** · боеприпас. В стартовом наборе Huntsman (×20, в сумке).

### Arrows / Quiver
**Русское имя: не задано** · боеприпас. Добавлены 2026-10-29 по выбору пользователя «пачка стрел». На бедре висит до 10 стрел (min(10 − потрачено, в сумке)), R пополняет их без расхода. Квартирмейстер продаёт оба.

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
**Русское имя: не задано** · валюта. Монеты; складываются в кошельки (см. выше).

### Gold Coin Purse / Gold Coin Bag
**Русское имя: не задано** · ценность (старые). Старые ценности-«мешки монет» без вместимости; оставлены при введении настоящих кошельков (выбор агента).

### Gold Crown
**Русское имя: не задано** · ценность. Самая дорогая ценность в библиотеке.

## Особые предметы

### Map
Карта игрока (id 81, 1×2, цена 0): всегда лежит в слоте `EquipSlot.Map`, не продаётся, не выпадает, не перекладывается. Пометка в подсказке: `Not charted` вне забега, `Being charted` в подземелье. Правила кражи — [Инвентарь → Карта и кража карты](#/gameplay/inventory#карта-и-кража-карты) (DD-038).

### Soul Heart
Сердце души погибшего игрока (id 80, 2×2, цена 0): появляется в его трупе, берёт только союзник, −10 Move Speed носителю, из подземелья не выносится. Правила — [Смерть и потери → Воскрешение](#/gameplay/death#воскрешение) (DD-037).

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
