# Контент подземелья

Весь контент Marrowdeep (предметы, классы, лут, монстры, интерактивные пропсы, Adventurer) собирается кодом в `DungeonContentBuilder.Build` (меню `Tools/Game/Dungeon/Build Content`, режим `RebuildVerify.Run("Dungeon")`). Данные лежат в статических библиотеках editor-кода, а не в ассетах.

## Откуда что берётся

| Данные | Где править | Что получается |
|---|---|---|
| Предметы | `DungeonItemLibrary.CreateItems()` (`ItemDef`) | `Configs/Dungeon/Items/*`, `ItemDatabase.asset`, иконки, модели |
| Классы, перки, навыки, заклинания | `DungeonClassLibrary` (строки `Art` = промпты иконок) | `Configs/Dungeon/Classes/*`, `Configs/Dungeon/Abilities/*` |
| Боевые параметры и позы оружия | `DungeonWeaponLibrary`, `BattleAnimationLibrary`, `*Attacks.cs` / `*Motions.cs` в `Editor/Battle` | `Configs/Battle/<Prefix>.asset`, клипы `Animations/Battle` |
| Таблицы лута | `DungeonContentBuilder.BuildLootTables` | `Configs/Dungeon/Loot/*` (`Monster`, `Warrior`, `Mage`, `ChestCommon`, `ChestLarge`, `ChestOrnate`, `Coffin`, `Barrel`, `Bookshelf`…) |
| Монстры | вызовы `BuildMonster(new MonsterDef { … })`, `BuildFlyingHead`, `BuildJuggernaut`, `BuildSpider`, `BuildStatue` в `DungeonContentBuilder.Build` | `Configs/Dungeon/Monsters/*`, `Prefabs/Dungeon/<Name>.prefab` |
| Контейнеры, двери, порталы, святилища, рычаги | `BuildContainer`, `BuildDoor`, `BuildPortal`, `BuildShrine`, `BuildLever` … | префабы в `Prefabs/Dungeon` |
| Торговцы | `BuildMerchants` | `Configs/Dungeon/Merchants/*` |
| Звуки предметов | `ItemDef.Sounds` (семейство) → `CombatSoundBuilder.LoadItemSet` | `Configs/Battle/Sounds/Items/<family>.asset` |
| Спавн монстров на этаже | `DungeonSceneBuilder`: массив `kinds` (имя префаба + вес) → `DungeonDirector._monsters` | сцена `DungeonScene.unity` |

Build Content дополнительно собирает кит (`DungeonKitBuilder`, `DungeonMedievalBuilder`, деревенский кит, растительность), оружие (`BattleContentBuilder.BuildWeapons`), VFX способностей, зону способностей, труп, превью-риг, сессию и матч.

Каталог классов, идеи перков и прогрессия описаны в `Docs/02_Gameplay` (Classes, Progression, Attributes). Здесь только пайплайн.

## Стабильность id и миграции сохранений

Сохранения (стэш, билды, кит) ссылаются на **индексы в списках**. Нарушение порядка ломает сохранения игроков.

- **Предметы:** id = позиция в `DungeonItemLibrary`. Новые предметы добавлять **только в конец**. Любое удаление требует поднять `StashService.ItemsVersion` и добавить шаг миграции (сейчас `ItemsVersion = 5`; удалённые id перечислены в `s_removedOutfits` / `s_removedClothes`).
- **Навыки класса** сохраняются по индексу, новые добавлять в конец списка класса.
- **Заклинания:** раскладка колеса хранит индекс заклинания, поэтому только добавление в конец `Spells`.
- **Перки:** экипировка хранится битовой маской по индексу (`ClassConfig.SumPerkEffects`). Перк заменять на месте, из середины не удалять.
- **Слоты экипировки:** `EquipSlot.Ring3/Ring4` добавлены после `Pouch2`, старые индексы сохранились. Так же поступать и дальше.
- **Наборы звуков оружия:** id = порядок в `CombatSoundBuilder.s_sets`, передаётся по сети в `HitEventData.Sound`. Только добавление.
- **Сериализованные enum** (`ZoneKind` и др.): удаление значения без ребилда сдвигает сериализованные числа. Неиспользуемые значения оставлять.
- Предмет выше 4 клеток не поместится в сумку.
- После удаления предметов/классов на диске остаются устаревшие ассеты (`Configs/Dungeon/Classes/{Cleric,Sellsword,Chaplain,Barbarian,Warrior}.asset`, старые ability/иконки). Удалять только с согласия пользователя.

## Монстры

Существующие типы:

| Тип | Билдер | Анимация |
|---|---|---|
| SkeletonSwordsman / Archer / Crossbowman / Warrior / Mage | `BuildMonster` | общее Tripo-тело `Models/Monsters/Skeleton` (rigged humanoid, `globalScale 1.75`) через `DungeonSkeletonBuilder.Attach`, оружие из каталога (`WeaponIndex = Catalog(...)`) |
| FlyingHead | `BuildFlyingHead` | Tripo-череп `Models/Monsters/FlyingSkull` |
| Juggernaut | `BuildJuggernaut` | собственный аниматор: `CreatureAnimComponent` + `DungeonJuggernautBuilder`, фиксированный луч атаки `BuildFixedAttack` |
| BoneSpider (+ SpiderPot) | `BuildSpider`, `BuildSpiderPot` | `DungeonSpiderBuilder` ригует статичный Tripo-меш в коде и запекает клипы с IK ног |
| LivingStatue | `BuildStatue` | статуя из декора |

`MonsterDef` задаёт HP, урон, скорость, `ActionSpeed`, `Aggro`, опыт, лут, `IsDormant`, `IsRanged`, `CanBlock`, `IsDirect` (без стрейфа), `Patrol`, `Spell` (`MonsterSpell`) и т. д.

### Как добавить монстра

1. **Модель.** Tripo → `Assets/Game/Models/Monsters/<Name>/` (см. [3D и арт](art.md)). Гуманоид садится на скелет через `DungeonSkeletonBuilder.Attach`. Всё остальное получает свой аниматор (`CreatureAnimComponent` + билдер монстра) или риг в коде, как паук.
2. **Атаки.** Если монстр держит оружие, в каталог добавляется новое оружие (как `SkeletonStaff`, добавлен **последним**) со своими позами в `DungeonWeaponLibrary`. Дальше Battle rebuild. Свои атаки мобов: `SkeletonSwordMotions.cs` как пример.
3. **Конфиг и префаб.** Вызов `BuildMonster(new MonsterDef { … })` (или свой `BuildX`) в `DungeonContentBuilder.Build`, таблица лута в `BuildLootTables`.
4. **Тело и хитбоксы.** Мелкому монстру нужен свой body-конфиг без spine pivots, как `SpiderBody.asset`: на стандартном `Body` луч атаки поворачивается вокруг человеческого позвоночника в пол. Хитбоксы на костях, Animator `AlwaysAnimate`. Правило блокеров: `playerCC 0.36 + monsterBlocker ≥ playerBlocker 0.528 + monsterCC`, иначе игрок толкает монстра.
5. **Бюджет хитбоксов Fusion.** `HitboxDefaultCapacity` 4096 в `NetworkProjectConfig.fusion` фиксирован. Если его превысить, **все** мили-трейсы молча перестают попадать. Пересчитать `FighterComponent.All × HitboxRoot.Hitboxes.Length` (гуманоид = 27, летающая голова = 1).
6. **Звуки.** Добавить запись в `CombatSoundBuilder.s_monsterSounds` (папка `Audio/Dungeon/Monsters/<Kind>/`), недостающие категории наследуются через `s_monsterParents`. Затем Build Combat Sounds. См. [Звук](sound.md).
7. **Расстановка.**
   - Случайный спавн: имя и вес в массив `kinds` в `DungeonSceneBuilder` (→ `DungeonDirector._monsters`).
   - Только комнатой или пропсом (без случайного выбора): маркер в макете комнаты (например `Mob.Mage` → `CatacombMarkerComponent` в префабе) или trap-маркер пропса (как `Trap SpiderPot`).
8. **Всегда добавлять в список спавна Dungeon Test.** Панель F2 показывает `DungeonDirector.TestMonsters` = `_monsters` + `_testExtras` + босс. Если монстр не попадает в `_monsters`, его имя добавляется в `_testExtras` в `DungeonSceneBuilder` (сейчас там `BoneSpider`). Иначе протестировать его в Dungeon Test нельзя.
9. **Сеть.** Новые NetworkObject-префабы требуют `RebuildPrefabTable()`. Всё, что спавнится в рантайме, должно иметь `NetworkTransform`.
10. **Сборка:** Battle rebuild (если есть оружие) → Build Content → Build Combat Sounds + Apply Combat Sounds To Scenes → Apply Mockups комнат с маркерами + bake → Build Scene → (сервер). Потом проверка рендеров поз, VFX, плей-тест в Dungeon Test.

## Новое оружие: порядок сборки

1. Код: определение в `DungeonWeaponLibrary` (+ клипы/позы), префаб-билдер (`BattleWeaponPrefabBuilder.BuildTripo(name, model, turn, scale, pivot, target)` для Tripo-модели), предмет в конце `DungeonItemLibrary`.
2. **Ранний Battle rebuild**: он создаёт `Configs/Battle/<Prefix>.asset`, без которого SwingPreview не рисует оружие.
3. Превью и сравнения с футажом (см. [Анимации](animation.md)).
4. Battle rebuild.
5. Dungeon Build Content: `_loadout` Adventurer, ассет предмета, иконка, `ItemDatabase`, Weaponsmith, carry-данные (`SetCarry`). `RebuildVerify.Run("Dungeon")` этого хватает.
6. Звуки: набор в конце `s_sets` (+ `s_parents` для заимствования) → Build Combat Sounds → **Apply Combat Sounds To Scenes** (открывает все build-сцены, после этого переоткрыть сцену пользователя).
7. Build Scene → плей-тест.
8. Коммит: Fighter, Adventurer и четыре префаба `Skeleton*` (в них запечён каталог) вместе с остальным.

Особенности:

- **Вариант существующего оружия** со своими клипами (Morning Star от Mace): конфиг и слот каталога уже есть, Build Content не нужен. Убрать его из `s_variants` и дать определению свой Prefix.
- **Одноручное оружие со щитом:** одна строка в `DungeonWeaponLibrary.ShieldPairs`, пары генерирует `WithShield`, атаки пар запекает `BakeShieldSwings`. Пары руками не авторить. Riposte не копируется.
- **Левая рука / зеркальное оружие** меняет местами ЛКМ/ПКМ, кроме `WeaponKind.TwoHanded`. `IsLeftHanded` запекает зеркало в `.anim` (`BakeLeftHanded` → `ClipMirror`).
- **Обратный хват** (Poniard): отрицательные `BladeBase/BladeTip`, отрицательный `Strike` на атаку, `IsReverseGrip` на меше.
- **Ломание пропсов** (DaD: удары = ceil(Endurance / (Impact Power − Impact Resistance))) идёт через отдельное поле `PropPower` (`DungeonWeaponLibrary.s_propPower`), а не через `WeaponConfig.Impact`.
- Что откатывать после ребилдов (шум `RebuildFirstPerson` и т. п.): [Сборка и пересборка](build.md).

**Источники:** `Assets/Game/Scripts/Editor/Dungeon/DungeonContentBuilder.cs`, `DungeonSceneBuilder.cs`, `Assets/Game/Scripts/Dungeon/System/DungeonDirector.cs`, `StashService.cs`, `Dungeon/View/DungeonTestView.cs`; memory: `dungeon-prototype.md`, `new-weapon-pipeline-quirks.md`, `battle-asset-pipeline.md`, `class-system.md`, `equipment-rework-task.md`, `skeleton-mage-task.md`, `spider-nest-task.md`, `fusion-quirks.md`, `sound-pipeline.md`, `ui-screens-page.md`, `carried-gear.md`, `tripo-workflow.md`.
