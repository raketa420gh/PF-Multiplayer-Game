# Генерация контента (Editor)

Почти всё, что лежит в `Assets/Game` кроме исходных моделей и записанных звуков, **сгенерировано кодом** из `Assets/Game/Scripts/Editor`: клипы анимаций, контроллер аниматора, конфиги оружия, предметов и классов, префабы бойцов и мобов, комнаты, UI и сами сцены. Источник истины — C#-библиотеки с определениями; ассет — результат сборки. Правка ассета руками живёт до следующей пересборки (исключения — ниже). Пошаговые инструкции для контента — [Пайплайн сборки](#/pipelines/build), [Контент подземелья](#/pipelines/dungeon-content); здесь — как это устроено.

## Конвейер Build All

```diagram
alib = BattleAnimationLibrary | + *Motions.cs @green
wlib = DungeonWeaponLibrary | CatalogOrder @green
ilib = DungeonItemLibrary, | DungeonClassLibrary @green
anim = BattleAnimationBuilder | позы → клипы @green
bat = BattleContentBuilder | оружие, трассы @green
dun = DungeonContentBuilder | предметы, мобы… @green
clips = Animations/Battle | *.anim, Fighter.controller @gold
bcfg = Configs/Battle | Prefabs/Battle @gold
dcfg = Configs/Dungeon | Prefabs/Dungeon @gold
rooms = CatacombRoomBuilder | макеты → комнаты @green
scene = DungeonSceneBuilder | → DungeonMapBuilder, DungeonUiBuilder | HubSceneBuilder, CharacterSelectSceneBuilder @green

row Код: alib, wlib, ilib
row Билдеры: anim, bat, dun
row Ассеты: clips, bcfg, dcfg
row Сцены: rooms, scene*2

alib -> anim
wlib -> bat
ilib -> dun
anim -> bat : клипы
bat -> dun : боец
anim -> clips
bat -> bcfg
dun -> dcfg
rooms -> scene
dcfg -> scene
```

`DungeonBuildMenu.BuildAll` (`Tools/Game/Dungeon/Build All`) вызывает по порядку:

1. `BattleAnimationBuilder.Build` — сначала `BattleCharacterBuilder.Build()` (модель и аватар), затем запись всех клипов из поз `BattleAnimationLibrary` и файлов движений оружия, маски, `Fighter.controller` (удаляется и создаётся заново).
2. `BattleAudioBuilder`, `DungeonAudioBuilder` — синтез звуков (`AudioSynth`).
3. `DungeonTextureBuilder`, `WeaponTextureBuilder`, `DungeonUiSpriteBuilder` — процедурные текстуры и спрайты UI.
4. `BattleContentBuilder.Build` — префабы оружия, `WeaponConfig` на каждое оружие каталога, **трассы клинка, снятые с готовых клипов** (`TraceSampler`; проверки `CheckPeak`, `CheckSwing`), `Fighter.prefab`, `BotFighter.prefab`.
5. `DungeonContentBuilder.Build` — кит, предметы и иконки, `ItemDatabase`, классы и способности, таблицы лута, префабы: предмет на полу, костёр, труп, **искатель и мобы (каждый заново через `BattleContentBuilder.CreateFighter`)**, сессия, матч, сундуки, двери, порталы, святилища, рычаги, ловушки.
6. `CombatSoundBuilder.Build` — собирает записанные дубли в `WeaponSoundConfig`, `FootstepSoundConfig`, `MonsterSoundConfig`.
7. `DungeonSceneBuilder.Build` → `DungeonMapBuilder.Build` (этаж, `CatacombGenerator`, пул комнат; `CatacombRoomBuilder.Build` достраивает только отсутствующие префабы комнат) → `DungeonUiBuilder.Build`.
8. `HubSceneBuilder.Build`, `CharacterSelectSceneBuilder.Build`.

Порядок — это граф зависимостей: трассы читают клипы, предметы ссылаются на `WeaponConfig`, префабы тел включают по хитбоксу блока на каждое оружие каталога, сцены ссылаются на префабы.

## Библиотеки — источник истины

| Библиотека | Файл (`Editor/…`) | Что определяет | Что зависит от порядка записей |
|---|---|---|---|
| `DungeonWeaponLibrary` | `Dungeon/DungeonWeaponLibrary.cs` | Оружие: `CreateAll()`, `CatalogOrder`, пары со щитом `ShieldPairs`, сила удара, `s_propPower` | `CatalogOrder` = индекс в `CombatComponent._loadout` и `MonsterConfig.WeaponIndex` |
| `BattleAnimationLibrary` + `*Motions.cs`, `*Attacks.cs` | `Battle/` | Позы (`PoseKey`), атаки (`AttackDefinition`), движения из футажа (`SwordFootage`) | — |
| `DungeonItemLibrary` | `Dungeon/DungeonItemLibrary.cs` | `CreateItems()`: все предметы; типы `ItemDef`, `AbilityDef`, `PerkDef`, `ClassDef` | **id предмета = позиция + 1**, лежит в сохранениях |
| `DungeonClassLibrary` | `Dungeon/DungeonClassLibrary.cs` | `CreateClasses()`: 6 классов, скиллы, заклинания, перки, подклассы | индексы скиллов, биты перков, слоты заклинаний в сохранённом билде |
| `CatacombRoomLayouts` | `Dungeon/CatacombRoomLayouts.cs` | Комнаты, заданные кодом, и список имён комнат из макетов | — |
| `CombatSoundBuilder.s_sets` | `Battle/CombatSoundBuilder.cs` | Наборы звуков оружия | индекс + 1 = сетевой id набора в событии попадания |
| `MonsterDef` | `Dungeon/DungeonContentBuilder.cs` | Мобы (прямо в `Build`) | — |

Общее правило: **в библиотеки дописывают в конец**; удаление и перестановка — это миграция ([Предметы → версии и миграции](#/code/items#версии-и-миграции)) или сломанные билды игроков.

## Как пишется билдер

- Ассеты создаются по **фиксированным путям**: `LoadOrCreate<T>(path)` для ScriptableObject, `PrefabUtility.SaveAsPrefabAsset` для префабов. Файл перезаписывается на месте, GUID сохраняется — ссылки из сцен и других ассетов не рвутся.
- Приватные сериализованные поля заполняются через `BattleEditorUtility.Set(target, "_field", value)` (`SerializedObject`). Это и есть «внедрение зависимостей» проекта: рантайм-код получает ссылки готовыми и ничего не ищет в сцене.
- Сцена собирается с нуля: объекты `[System]`, этаж, `[Spawns]`, `[Camera]`, `[Volume]`, `[UI]`. На `[System]` — `NetworkEvents`, `BattleBootstrapper`, `BattleInputPolling`, `BattleContext`, `DungeonAdmission`, `DungeonDirector`, `DungeonContext`, дочерние `Feedback` и `Audio`.
- Меню — тонкие обёртки в `BattleBuildMenu`, `DungeonBuildMenu`, `NetworkBuildMenu`: логика в статических `Build()`, чтобы её же вызывать из `RebuildVerify` и MCP.

## Комнаты: из макета в префаб

```diagram
atlas = Атлас макетов | Docs/LevelMockups/Atlas/ | data/<Room>.js @muted
apply = ApplyMockups | PlaceMockupItem, | RoomMechanismBuilder @green
prefab = Префаб комнаты | Prefabs/Dungeon/ | Catacombs @gold
finish = FinishRooms | Separate, Dress, | Balance, SetRoomPool @green
bake = CatacombLightBaker | BakeRooms → | RoomLightmapComponent @green

row: atlas, apply, prefab
row: ., bake, finish

atlas -> apply
apply -> prefab
prefab -> finish
finish -> bake
```

- `CatacombRoomBuilder` (partial: `.Apply`, `.Mockups`, `.Dressing`, `.Hall`, `.Kit`, `.Shaft`) читает данные атласа (`HallItem`) и расставляет детали кита по категориям; механизмы комнаты собирает `RoomMechanismBuilder` в отдельный сетевой префаб.
- Макет применяется только к комнатам с пометкой `"edited": true`; есть вариант для выделенных комнат (`Apply Mockups Of Selected Rooms`).
- `FinishRooms`: разнести копланарные грани → одеть (`CatacombDetailBuilder`, чанки `.catdetail` через `CatacombDetailImporter`) → выровнять свет → `NetworkProjectConfigUtilities.RebuildPrefabTable()` → `DungeonMapBuilder.SetRoomPool`.
- `CatacombLightBaker.BakeRooms` запекает каждую комнату отдельно во временной сцене и кладёт лайтмапы в `RoomLightmapComponent` префаба (DD-027).
- `CatacombRoomChecker.Check` — проходимость, проёмы, маркеры.
- **Префабы комнат и кита — исключение из правила «ассет = результат сборки»:** `Build Missing Rooms` строит только отсутствующие, дальше префаб можно править руками. Перезаписывает их только `Rebuild Rooms And Kit From Layouts (overwrites edits)` и повторное применение макета. Полный список того, что билдеры не трогают (блокаут хаба после ручной замены, подгонка шлемов, ручные правки клипов), — в начале [Сборки и пересборки](#/pipelines/build).

Подробно — [Макеты → комнаты](#/pipelines/mockups), [Атлас](#/pipelines/atlas-readme).

## Анимации

`BattlePoseRig` переводит позу, заданную целями рук и корпуса, в мышцы humanoid (IK), `BattleAnimationBuilder.Record` пишет клип с шагом 60 Гц. Движения новых оружий задаются текстовыми ключами в `*Motions.cs` и решаются `SwordFootage` (камера и клинок из футажа → позы). Проверочные инструменты: `SwingPreview`, `ClipPreview`, `BattlePosePreview`, `ClipMeasure`. Ручные правки клипов из сцены-редактора хранит `AnimationEditConfig` и накладывает `AnimationEditBaker`. Подробно — [Анимации](#/pipelines/animation), [Видео → анимация](#/tech/video-to-anim).

## RebuildVerify

`Game.Scripts.Editor.RebuildVerify.Run(mode)` (`Editor/RebuildVerify.cs`, меню `Tools/Rebuild & Verify/*`) — одна точка «пересобрать и проверить»:

| Режим | Что собирает |
|---|---|
| `Verify` | ничего, только проверки |
| `Battle` | `BattleBuildMenu.BuildAnimationsAndContent`: анимации → боевой контент → звуки боя |
| `Dungeon` | `DungeonBuildMenu.BuildContent` |
| `All` | `DungeonBuildMenu.BuildAll` |

Проверки: число ошибок в логе за время сборки, битые ссылки (`FindMissingReferences`: GUID-ы в сценах и префабах `Assets/Game/Prefabs`, которых нет в проекте), статус компиляции. Ответ — строка `OK|FAIL [mode] N.Ns` и `compile: … | logged errors: N | missing refs: N`. Если сборка вызвала перекомпиляцию — запустить `Verify` ещё раз.

## Изменил X — пересобери Y

| Что изменил | Что запустить (`Tools/Game/…`) |
|---|---|
| Позу, тайминг, движение атаки | `Battle/Rebuild Animations And Content` (режим `Battle`) — клипы **и** трассы |
| Числа оружия (урон, блок, сила) | `Battle/Build Content` |
| Новое оружие | `Battle/Rebuild Animations And Content` → `Dungeon/Build Content` (хитбокс блока и вложения в префабах тел) → сцены |
| Модель или пропорции персонажа | `Battle/Build Character` → анимации и контент |
| Предметы, классы, перки, способности, лут, мобы | `Dungeon/Build Content` (режим `Dungeon`) |
| Состав компонентов бойца (`CreateFighter`) | `Dungeon/Build Content` — искатель и мобы собираются из него заново |
| Экран UI, состав `[System]`, директор, пул мобов | `Dungeon/Build Scene` (хаб — `Build Hub Scene`, выбор персонажа — `Build Character Select Scene`) |
| Макет комнаты | `Dungeon/Catacombs/Apply Mockups` (или `… Of Selected Rooms`) → `Bake Room Lightmaps` → `Check Rooms` |
| Макет хаба | `Dungeon/Hub/Rebuild Hub From Mockup` или `Hub/Apply Mockup` |
| Записанные звуки | `Battle/Build Combat Sounds` (+ `Apply Combat Sounds To Scenes`) |
| Синтезированные звуки | `Dungeon/Build Audio` |
| Эффекты способностей | `Dungeon/Build Ability Vfx` |
| Новый сетевой префаб | `Tools/Fusion/Rebuild Prefab Table` (сам вызывается только при применении макетов) |
| Что угодно, что исполняет сервер | `Network/Build Dedicated Server` — иначе клиент и сервер разойдутся |

## Точки расширения

- **Новый вид контента:** `Def`-класс рядом с остальными в библиотеке → метод `Build*` в `DungeonContentBuilder` (ассет по фиксированному пути) → передать результат тем, кто на него ссылается, параметром следующего `Build*`.
- **Новый пункт меню:** статический метод в `*BuildMenu` с `[MenuItem("Tools/Game/…")]`, который только вызывает `Build()`.
- **Новая проверка сборки:** `Debug.LogError` из билдера — `RebuildVerify` посчитает её в `logged errors`.
- **Новая сцена:** свой `*SceneBuilder` по образцу `CharacterSelectSceneBuilder`, сцена в Build Settings, вызов в `BuildAll`.

## Грабли

- Билдеры сцен начинаются с `SaveCurrentModifiedScenesIfUserWantsTo()` — при несохранённой сцене появляется диалог, а автоматический запуск на нём повисает.
- `Fighter.controller` пересоздаётся при каждой сборке анимаций: ручные правки контроллера не выживают.
- `Rebuild First Person Actions` перезаписывает клипы действий от первого лица и **не** накладывает ручные правки заново.
- `CatacombKit` помечен `[InitializeOnLoad]`: его код исполняется при каждой перезагрузке домена.
- Сборка контента меняет сотни ассетов (в том числе «шумом» пересериализации) — в коммит класть только относящееся к задаче.
- Билдеры исполняются только в редакторе; сервер — обычный Win64-плеер из тех же сцен (`NetworkBuildMenu`), ему нужен уже собранный контент.
- Компиляцию без запущенного Unity можно проверить `csc` по `rsp` из сгенерированного `csproj` — см. [Тестирование](#/pipelines/testing).
