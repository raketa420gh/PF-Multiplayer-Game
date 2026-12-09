# Предметы и сохранение

Предмет в игре — 8 байт (`ItemStack`) со ссылкой на ассет `ItemConfig` по числовому id. Любое хранилище — `InventoryComponent`: кит и тайник сессии, инвентарь тела, сундук, труп. Менять его может только хост; клиент просит через RPC `InventoryActionsComponent`. Между сценами вещи живут в `PlayerPrefs` клиента. Дизайн — [Инвентарь и экипировка](#/gameplay/inventory), [Лут](#/world/loot), каталог — [Предметы](#/catalog/items).

## Кто хранит предметы

```diagram
lib = DungeonItemLibrary | CreateItems(): ItemDef @green
cfg = ItemConfig | Weapon, Armor, Pouch, | Consumable, Utility, | Treasure @gold
db = ItemDatabase | Get(id) = _items[id - 1] @gold
save = StashService | PlayerPrefs, Base64 @gold
ui = InventoryView | ItemGridView, ItemView @violet
act = InventoryActionsComponent | RPC клиента + IOwner @cyan
kit = Сессия: Kit + Stash x3 | InventoryComponent @ember
body = Тело: инвентарь | InventoryComponent @ember
cont = Сундук, труп | InventoryComponent @ember
world = WorldItemComponent | предмет на полу @ember

row Данные: lib, cfg, db
row Клиент: save, ui, act
row Хост: kit, body, cont
row: ., world, .

lib -> cfg
cfg -> db
ui -> act
save <-> kit : RpcLoad / SaveLocal
act -> body : Move, Equip, Loot…
kit <-> body : кит
body <-> cont : лут
body <-> world : Drop / TryLoot
```

| Класс | Файл | Роль |
|---|---|---|
| `ItemConfig` и наследники | `Dungeon/Config/ItemConfig.cs`, `WeaponItemConfig.cs`, `ArmorItemConfig.cs`, `ConsumableItemConfig.cs`, `UtilityItemConfig.cs`, `TreasureItemConfig.cs`, `PouchItemConfig.cs` | Данные предмета: `Id`, размер в клетках, `MaxStack`, `Value`, `BaseRarity`, `Modifiers`, `WorldModel`, звуки, `CanEquip(slot)` |
| `ItemDatabase` | `Dungeon/Config/ItemDatabase.cs` | Поиск по id и по имени, цвета редкости |
| `ItemStack` | `Dungeon/Core/ItemStack.cs` | Сетевая структура предмета |
| `ItemAffixes` | `Dungeon/Config/ItemAffixes.cs` | Аффиксы по редкости — вычисляются из `Seed`, не хранятся |
| `InventoryComponent` | `Dungeon/Core/InventoryComponent.cs` | Сумка-сетка + слоты экипировки, сериализация |
| `InventoryActionsComponent` | `Dungeon/Core/InventoryActionsComponent.cs` | Все RPC инвентаря; права решает `IOwner` |
| `WorldItemComponent`, `ContainerComponent`, `CorpseComponent`, `HangedCorpseComponent` | `Dungeon/Content/` | Предмет на полу, сундук, труп |
| `LootTableConfig` | `Dungeon/Config/LootTableConfig.cs` | Бросок лута в инвентарь контейнера |
| `MerchantConfig` | `Dungeon/Config/MerchantConfig.cs` | Ассортимент торговца |
| `StashService` | `Dungeon/System/StashService.cs` | Локальное сохранение и миграции |

## ItemStack и id

`ItemStack` (`INetworkStruct`, 8 байт): `short ItemId; byte Count, X, Y, Rarity; ushort Seed; byte Flags` (Hidden — ещё не найден при обыске, Lit — факел горит). Прочности нет.

- **`ItemId` — позиция в списке `DungeonItemLibrary.CreateItems()` + 1** (`DungeonContentBuilder.BuildItems` пишет `_id = i + 1`). Ассеты названы по имени предмета, поэтому ссылки между ассетами переживают перестановку, а id в сохранениях — нет.
- **`Seed` перегружен:** у оружия и брони — зерно аффиксов, у факела — сгоревшие секунды, у кошеля — монеты внутри.
- **Аффиксы не хранятся:** `ItemAffixes.Roll(config, stack, buffer)` детерминированно выдаёт набор из `Seed` и `ItemId` на каждом пире и после каждой загрузки. Число аффиксов растёт с редкостью; только для Weapon и Armor с `Seed != 0`.
- Стакаются только стеки с равными id, редкостью, зерном и флагами (`CanStackWith`).

## InventoryComponent

Сетевое состояние: `int Version`, `NetworkArray<ItemStack> _bag` (до 100 стеков), `_equipment` (по числу `EquipSlot`, сейчас 23 слота). Размеры сетки задаёт префаб: кит и тело 10×5, страница тайника 10×10, сундук 6×4 (ящик и бочка 4×2, гроб 5×3).

- Сумка — неупорядоченный список; место предмета — его `X / Y`; RPC адресуют стек **индексом в массиве**.
- Размещение: `CanPlace` (пересечение прямоугольников), `TryAdd` (сначала доложить в существующие стеки, потом первая свободная клетка слева сверху), `TryPlaceAt`, `Sort`.
- Подсумки (`PouchItemConfig`, слоты `Pouch1/2`) открывают дополнительные клетки под сумкой; предмет не может лежать наполовину в сумке и наполовину в подсумке; подсумок с вещами на его клетках не снять (`CanTakeOff`).
- Двуручное оружие блокирует слот второй руки (`IsSlotBlocked`, `OnMainHandEquipped`). Пояс — `Utility1..6`, руки — `Weapon1Main/Off`, `Weapon2Main/Off`.
- Каждая мутация делает `Version++`; `Render` поднимает `OnChanged`. Статы, одежда на теле, труп и сохранение просто сравнивают `Version`.
- Монеты — обычный предмет (`_currency`), кошелька-поля нет: `CountCoins`, `RemoveCoins`, `AddCoins`, монеты в кошеле — `PurseCoins`.

### Запросы клиента

Все RPC `InventoryActionsComponent` идут InputAuthority → StateAuthority: `RpcMove`, `RpcSplit`, `RpcSort`, `RpcEquip`, `RpcUnequip`, `RpcSwapEquipment`, `RpcLoot`, `RpcTakeAll`, `RpcStoreAll`, `RpcDrop`, `RpcDropEquipment`, `RpcUse`, `RpcLoad`. Чужой инвентарь передаётся как `NetworkBehaviourId`; доступ проверяет `TryResolve` через владельца:

| `IOwner` | `CanAccess` | `OnDropItem` | `OnUseItem` |
|---|---|---|---|
| `AdventurerComponent` | только открытый контейнер в 5 м | спавн `WorldItemComponent` | расходник, утилита, бросок |
| `PlayerSessionComponent` | открытые страницы тайника, только в `Lobby` | в тайник | — |

UI (`InventoryView.EndDrag`, `QuickAction`, `QuickTransfer`) переводит перетаскивание и клики в эти RPC; подсветка клетки считается локально тем же `CanPlace`, а сама сетка меняется только после репликации — [UI и звук](#/code/ui).

Как надетое попадает в бой, статы и на модель — [Персонаж игрока → оружие в руках и вещи на теле](#/code/player#оружие-в-руках-и-вещи-на-теле).

## Лут и контейнеры

- `LootTableConfig.Roll(inventory, seed)`: редкие записи (`_rare`) — каждая со своим шансом; затем проверка `_emptyChance`; затем `_minRolls.._maxRolls` взвешенных выборов. Редкость — из `_rarityWeights`, если предмет её допускает; зерно аффиксов — только оружию и броне. Всё кладётся **скрытым** (`WithHidden(true)`); что не влезло — молча пропадает.
- `ContainerComponent`: один общий `InventoryComponent` на всех; открытие мгновенное (`adventurer.OpenContainer` → сетевой `OpenContainerId`). Наполняет `DungeonDirector.Populate` через `Fill(table, seed)`.
- Обыск — по одному предмету: `AdventurerComponent.SimulateSearch` берёт `FindHidden()`, ждёт `DungeonFormulas.SearchTime(rarity)` (быстрее от Perception и перков) и вызывает `Reveal`. Найденное видят все; скрытые стеки отвергает любой RPC.
- Труп игрока: `SpawnCorpse` → `CorpseComponent.Setup` копирует весь инвентарь; обыскивать можно после задержки (сервер не видит рэгдолл и ждёт, пока тело улеглось бы у любого клиента).
- Труп моба: `MonsterComponent.Reward` → `_corpse.Fill(config.LootTable, …)`. `HangedCorpseComponent` — висельник, который с шансом 20 % оживает при первой попытке обыска.
- `WorldItemComponent`: `[Networked] ItemStack Stack`, подбор мгновенный (`TryLoot`: сначала пояс), пропадает через 300 с.
- Кошели: монеты переносятся на кошель (`RpcMove`), Ctrl-перетаскивание достаёт стопку (`RpcSplit`).

## Торговцы

`PlayerSessionComponent.RpcBuy(merchantIndex, itemId)` — только в `Lobby`, кладёт полный стек в тайник, монеты уходят сначала со страниц тайника, потом из кита. `RpcSell` / `RpcSellEquipped` — цена `DungeonFormulas.SellPrice` (растёт с редкостью), монеты идут в кошели тайника, остаток — россыпью. Четыре `MerchantConfig` собирает `DungeonContentBuilder.BuildMerchants` по типу предметов.

## Сохранение (StashService)

```sequence
c = Клиент | StashService (PlayerPrefs) @cyan
h = Хост | PlayerSession + Adventurer @ember

c -> h : Spawned: RpcSetProfile, RpcSetBuild, | RpcLoad(кит, 3 страницы тайника)
h : OnLoadChunk → Deserialize | HasLoadedKit = true
== хаб: State = Lobby ==
c -> h : RpcMove, RpcBuy, RpcSell…
h --> c : Kit.Version, Stash.Version
c : Render: SaveLocal → SaveKit, SaveStash
== подземелье: State = InDungeon ==
h : SpawnAdventurer: Inventory.CopyFrom(Kit)
c : SaveLocal молчит: кит на кону
h : смерть: Kit.Clear() | выход, спуск: Kit.CopyFrom(инвентарь)
h --> c : State = Dead / Extracted / Descending
c : Render: SaveLocal → кит в PlayerPrefs
```

- Носитель — `PlayerPrefs`, строки Base64. Ключи: `{Account}dad.{имя}` для слота 0 и `{Account}dad{slot+1}.{имя}` для остальных (`kit`, `stash`, `stash2`, `level`, `xp`, `class`, `name`, `skillA`, `skillB`, `perks`, `spells`, `spellSlots`, `subclass`); `{Account}dad.shared` — общая страница аккаунта (третья страница тайника); `dad.slot` — выбранный персонаж; `dad.items` — версия предметов. Слотов персонажей два. `Account` — префикс из `GameServer` (клоны ParrelSync и `-account` имеют свои сохранения).
- Формат инвентаря: `[число стеков сумки][число слотов экипировки][стеки по 8 байт]`; у экипировки в `X` записан индекс слота. Флаги не сохраняются.
- Загрузка: `PlayerSessionComponent.Spawned` у владельца шлёт профиль, билд и инвентари чанками по 16 предметов (`SendLoad` → `RpcLoad` → `OnLoadChunk` → `InventoryComponent.Deserialize`). Сначала экипировка (подсумки открывают клетки), неизвестные id выбрасываются, пересечения перекладываются через `TryAdd`. Пустой кит → стартовый (`GiveDefaultKit`), ноль монет → `_pityCoins`.
- Запись: `SaveLocal` из `Render` при любом `State != InDungeon`, когда изменился `Version`.

### Версии и миграции

`StashService.ItemsVersion` (сейчас 5) и `Migrate()` в статическом конструкторе: на каждый шаг версии сдвигает id вниз и выбрасывает удалённые (`s_removedWeapons`, `s_removedOutfits`, `s_removedClothes` — массивы по возрастанию, поиск бинарный). Проходит по киту и страницам каждого слота.

Правило: **новые предметы — только в конец `CreateItems()`**. Удалил или переставил — `ItemsVersion++`, новый массив удалённых id и новая ветка в `Migrate`. Все правила стабильности — [Правила кода и данных → стабильность id](#/code/conventions#стабильность-id-и-индексов), порядок миграции — [Контент подземелья](#/pipelines/dungeon-content#стабильность-id-и-миграции-сохранений).

## Точки расширения

- **Оружие-предмет:** `Weapon(...)` в конец `DungeonItemLibrary.CreateItems`, лут — по отображаемому имени в таблицах `BuildLootTables`. Само оружие — [Бой → точки расширения](#/code/combat#точки-расширения).
- **Броня:** значение в `ArmorVisual` (жёсткие — до наборов одежды); жёсткая деталь — `Helmet(...)` + привязка в `ArmorMapping` и `BuildArmorPieces`; набор одежды — `Piece(...)` с `Parts`, `Material`, `Set`, `Slot`, `Visual`. Одежда, посаженная в Blender (комплект Pauper): часть в конец `OutfitPart` и `BattleCharacterBuilder.s_parts`, сборка без полного ребилда — `DungeonContentBuilder.BuildPauper`, см. [Подгонка одежды в Blender](#/pipelines/clothes-fit#из-blender-в-игру).
- **Расходник или утилита с поведением:** значение в перечислении эффекта или `UtilityKind`, `ItemDef` в библиотеке, поведение в `AdventurerComponent.OnUseItem` / `ApplyConsumable` / `ApplyUtility`, строка в `ItemTooltip`.
- **Таблица лута или новый контейнер:** массив записей + `BuildLootTable(...)` в `DungeonContentBuilder.BuildLootTables`; префаб — `SetupContainer`; чтобы его наполняли, он должен стоять на маркере комнаты или в списке контейнеров этажа.
- **Слот экипировки:** в `EquipSlot` — в конец, перед `Count` (индексы слотов лежат в сохранениях); `CanEquip` нужных конфигов, `AdventurerStats.IsInUse`, список слотов в `DungeonUiBuilder.BuildInventory`; пересборка префабов и сцен.

## Грабли

- **Сервер верит клиенту.** Кит, тайник, уровень, билд и перенос между этажами приходят из `PlayerPrefs`; проверяется только существование id и тип слота, количество, редкость и зерно берутся как есть. У `OnLoadChunk` нет защиты от повторной загрузки. Это осознанный масштаб прототипа ([Безопасность](#/multiplayer/security)).
- **Общая страница тайника не мигрирует:** ключ `dad.shared` не проходит через `Migrate`, после смены `ItemsVersion` в ней остаются старые id.
- Сдвиг id при миграции меняет результат `ItemAffixes.Roll` (в формуле участвует `ItemId`) — у переживших миграцию вещей аффиксы перебросятся.
- В `Migrate` любой шаг версии ≥ 4 сейчас использует `s_removedClothes` — следующей миграции нужна своя ветка.
- Мутации инвентаря не проверяют `HasStateAuthority` — это договорённость, а не защита; индексы сумки и слоты в RPC не проверяются на диапазон.
- `TryAdd` может доложить часть стека и вернуть `false`: при переносе «всё» остаток нужно учитывать, иначе предмет размножится (см. комментарий в `RpcStoreAll`).
- Редкость оружия в подсказке показана как «урон + уровень редкости», но кода, применяющего это к урону ближнего боя, не найдено — проверить перед балансом.
- Выход из игры посреди забега оставляет кит входа: в `InDungeon` ничего не пишется.
