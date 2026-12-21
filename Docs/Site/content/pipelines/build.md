# Сборка и пересборка

Почти весь игровой контент генерируется editor-билдерами: анимации, конфиги, префабы, иконки, сцены. Ручная правка сгенерированного ассета будет перезаписана при следующей сборке. Данные меняются в библиотеках (`BattleAnimationLibrary`, `DungeonWeaponLibrary`, `DungeonItemLibrary`, `DungeonClassLibrary`, map/room-билдеры), после чего запускается нужный пункт меню.

Исключения, которыми владеет пользователь (билдер сохраняет их, только если файла нет): комнаты катакомб, кит `Prefabs/Dungeon/Catacombs/Kit/{Structure,Props,Lights,Markers}`, `HubBlockout.prefab` (после ручной замены примитивов), подгонка шлемов в корне префаба, ручные правки клипов в `Configs/Battle/AnimationEdits.asset`.

## Меню Tools

Все исходники лежат в `Assets/Game/Scripts/Editor/`.

| Меню | Что делает | Исходник |
|---|---|---|
| `Tools/Rebuild & Verify/Verify Only` · `Battle` · `Dungeon` · `All` | Пересборка в выбранном режиме и отчёт (см. ниже) | `RebuildVerify.cs` |
| `Tools/Game/Battle/Build All` | Animations → Audio → Weapon Textures → Battle Content → Combat Sounds | `Battle/BattleBuildMenu.cs` |
| `Tools/Game/Battle/Rebuild Animations And Content` | Animations → Battle Content → Combat Sounds. ~4–8 мин | `Battle/BattleBuildMenu.cs` |
| `Tools/Game/Battle/Build Animations` | Тело персонажа (тот же `BattleCharacterBuilder.Build()`, первым шагом), затем все боевые клипы и `Fighter.controller` | `Battle/BattleAnimationBuilder.cs` |
| `Tools/Game/Battle/Rebuild First Person Actions` | Только FP busy-состояния и equip/unequip (CastFp, UseFp, Hold, BandageFp, InteractFp, ThrowAim/Release, PickUpFp), за секунды | `Battle/BattleAnimationBuilder.cs` |
| `Tools/Game/Battle/Build Content` | Конфиги оружия `Configs/Battle/<Prefix>.asset`, трейсы, префабы Fighter, проверки поз | `Battle/BattleContentBuilder.cs` |
| `Tools/Game/Battle/Build Character` | Только тело персонажа (`Character.prefab`, вложен в Fighter и Adventurer). Тело пересобирает и каждая сборка анимаций (`Build Animations`, `Rebuild Animations And Content`, оба `Build All`); `Rebuild First Person Actions` — нет | `Battle/BattleCharacterBuilder.cs` |
| `Tools/Game/Battle/Build Cloth Materials` | Материалы одежды | `Battle/BattleCharacterBuilder.cs` |
| `Tools/Game/Battle/Build Plate Harness` | Скиннированный доспех Plate Harness | `Battle/BattleCharacterBuilder.PlateHarness.cs` |
| `Tools/Game/Battle/Build Pauper Set` | Только части комплекта «Голытьба» на `Character.prefab` (меши из `Models/Armor/Pauper/PauperSet.fbx`, материалы) | `Battle/BattleCharacterBuilder.Pauper.cs` |
| `Tools/Game/Dungeon/Build Pauper Set` | Комплект «Голытьба» целиком без полной сборки контента: части тела, 4 предмета с иконками, облики `ArmorPieces.asset`, товар торговцев, таблицы лута, слои частей во вложенных префабах. Секунды | `Dungeon/DungeonContentBuilder.cs` (`BuildPauper`) |
| `Tools/Game/Battle/Build Audio` | Синтезированные звуки (`AudioSynth`) | `Battle/BattleAudioBuilder.cs` |
| `Tools/Game/Battle/Build Combat Sounds` | `Configs/Battle/Sounds/<set>.asset`, `Configs/Dungeon/Footsteps.asset`, звуки предметов и монстров, назначение в конфиги и префабы | `Battle/CombatSoundBuilder.cs` |
| `Tools/Game/Battle/Apply Combat Sounds To Scenes` | Прописывает наборы звуков в `_weaponSounds` всех build-сцен | `Battle/CombatSoundBuilder.cs` |
| `Tools/Game/Battle/Build Weapon Textures` | Текстуры оружия | `Battle/WeaponTextureBuilder.cs` |
| `Tools/Game/Battle/Build Animation Test Scene` | Тестовая сцена анимаций | `Battle/BattleAnimationTestSceneBuilder.cs` |
| `Tools/Game/Dungeon/Build All` | Animations → Battle/Dungeon Audio → Dungeon/Weapon Textures → UI sprites → Battle Content → Dungeon Content → Combat Sounds → Dungeon Scene → Hub Scene → Character Select Scene | `Dungeon/DungeonBuildMenu.cs` |
| `Tools/Game/Dungeon/Build Audio` | Battle + Dungeon audio | `Dungeon/DungeonBuildMenu.cs` |
| `Tools/Game/Dungeon/Build Textures` | Dungeon/Weapon textures + UI sprites | `Dungeon/DungeonBuildMenu.cs` |
| `Tools/Game/Dungeon/Build Battle Content` | То же, что Battle/Build Content | `Dungeon/DungeonBuildMenu.cs` |
| `Tools/Game/Dungeon/Build Kit` | Кит пропсов (`DungeonKitBuilder`, Fantasy Props MegaKit) и medieval-префабы (`DungeonMedievalBuilder`) | `Dungeon/DungeonBuildMenu.cs` |
| `Tools/Game/Dungeon/Build Content` | `DungeonContentBuilder.Build`: предметы, `ItemDatabase`, классы, лут, монстры, сундуки, двери, порталы, Adventurer, иконки | `Dungeon/DungeonContentBuilder.cs` |
| `Tools/Game/Dungeon/Build Scene` | `DungeonScene.unity` (~30 с) | `Dungeon/DungeonSceneBuilder.cs` |
| `Tools/Game/Dungeon/Build Hub Scene` | `HubScene.unity` из `HubBlockout.prefab` как есть | `Dungeon/HubSceneBuilder.cs` |
| `Tools/Game/Dungeon/Build Character Select Scene` | `CharacterSelectScene.unity` | `Dungeon/CharacterSelectSceneBuilder.cs` |
| `Tools/Game/Dungeon/Hub/Apply Mockup` | `hub.json` → `Prefabs/Dungeon/Hub/HubBlockout.prefab` (**перезаписывает**) | `Dungeon/HubBlockoutBuilder.cs` |
| `Tools/Game/Dungeon/Hub/Apply Life` | `live.json.gz` → `HubBlockout/Life`: декор, механизм, свет, звук; остальной префаб не трогает | `Dungeon/HubLifeBuilder.cs` |
| `Tools/Game/Dungeon/Hub/Rebuild Hub From Mockup` | Hub content → HubBlockout → Hub Scene → Character Select Scene | `Dungeon/DungeonBuildMenu.cs` |
| `Tools/Game/Dungeon/Build Ability Vfx` | `AbilityVfxConfig` | `Dungeon/AbilityVfxBuilder.cs` |
| `Tools/Game/Dungeon/Catacombs/Export Mockups` | Префабы комнат → `Docs/LevelMockups/Atlas/data/<Room>.js` (комнаты с `"edited":true` пропускает) | `Dungeon/CatacombRoomBuilder.Mockups.cs` |
| `Tools/Game/Dungeon/Catacombs/Apply Mockups` | Данные атласа → префабы комнат (~1.5 мин и дольше). Строит только комнаты, чей `data/<Room>.js` помечен `"edited":true`; остальные префабы не трогает | `Dungeon/CatacombRoomBuilder.Apply.cs` |
| `Tools/Game/Dungeon/Catacombs/Apply Mockups Of Selected Rooms` | То же для префабов комнат, выделенных в Project (тоже только с `"edited":true`) | `Dungeon/CatacombRoomBuilder.Apply.cs` |
| `Tools/Game/Dungeon/Catacombs/Build Missing Rooms` | Строит только отсутствующие префабы комнат | `Dungeon/CatacombRoomBuilder.Apply.cs` |
| `Tools/Game/Dungeon/Catacombs/Balance Room Lighting` | Делит лампы на baked / switchable / убранные (DD-027) | `Dungeon/CatacombRoomBuilder.Apply.cs` |
| `Tools/Game/Dungeon/Catacombs/Bake Room Lightmaps` | Лайтмапы на префаб для комнат без карты (49 комнат ≈ 6 мин на GPU) | `Dungeon/CatacombLightBaker.cs` |
| `Tools/Game/Dungeon/Catacombs/Let Prefab Lights Reach Baked Stone` | Выставляет light layers новым префабам со светом | `Dungeon/CatacombLightBaker.cs` |
| `Tools/Game/Dungeon/Catacombs/Dress Rooms` | Расставляет Tripo-пропсы по `s_dressings` | `Dungeon/CatacombRoomBuilder.Dressing.cs` |
| `Tools/Game/Dungeon/Catacombs/Check Rooms` | Проверка комнат по настоящему NavMesh (обе стороны внутренних дверей, доступность контейнеров) | `Dungeon/CatacombRoomChecker.cs` |
| `Tools/Game/Dungeon/Catacombs/Separate Coplanar Faces` | Убирает z-fighting: меньшую грань сдвигает на 1 см, идемпотентно | `Dungeon/CatacombRoomSeparator.cs` |
| `Tools/Game/Dungeon/Catacombs/Apply Stone Surfaces` | Перекрашивает кит в мировую проекцию `Game/WorldStone` | `Dungeon/CatacombSurfaceBuilder.cs` |
| `Tools/Game/Dungeon/Catacombs/Build Detail Materials` | Материалы detail-слоя | `Dungeon/CatacombDetailBuilder.cs` |
| `Tools/Game/Dungeon/Catacombs/Refresh Room Maps` | Перерисовка карт комнат | `Dungeon/CatacombKit.cs` |
| `Tools/Game/Dungeon/Catacombs/Rebuild Rooms And Kit From Layouts (overwrites edits)` | Пересобирает комнаты и кит из старых layout-ов. **Затирает правки пользователя** | `Dungeon/CatacombKit.cs` |
| `Tools/Game/Art/Build Tripo Props` | `Prefabs/Dungeon/Tripo/<Name>.prefab` по `TripoPropBuilder.s_specs` | `Dungeon/TripoPropBuilder.cs` |
| `Tools/Game/Network/Build Dedicated Server` | `Builds/DedicatedServer/DungeonServer.exe` (2.5–5 мин, после многих новых материалов 30+ мин) | `Dungeon/NetworkBuildMenu.cs` |
| `Tools/Game/Network/Build Playtest` | Клиент для тестеров: Development-плеер с вложенным dedicated server в `Builds/Playtest` + `Builds/Playtest.zip` | `Dungeon/NetworkBuildMenu.cs` |
| `Tools/Game/Network/Open Server Logs` | Открывает в проводнике папку сервера с логами | `Dungeon/NetworkBuildMenu.cs` |
| `Tools/Game/Build Medkit PickUp VFX` | VFX подбора аптечки | `MedkitPickUpVfxBuilder.cs` |

## RebuildVerify

`Game.Scripts.Editor.RebuildVerify.Run(mode)` (`Editor/RebuildVerify.cs`) — одна точка входа «собрать и проверить». Считает ошибки компиляции, ошибки и исключения в логе за время сборки и missing GUID в сценах `DungeonScene`, `HubScene`, `CharacterSelectScene` и всех префабах `Assets/Game/Prefabs`. Возвращает короткий отчёт:

```
OK [Verify] 3.2s
compile: ok | logged errors: 0 | missing refs: 0
```

| Режим | Что запускает | Время |
|---|---|---|
| `Verify` | Ничего не собирает, только проверки | секунды |
| `Battle` | `BattleBuildMenu.BuildAnimationsAndContent`: анимации → боевой контент → звуки боя | ~6 мин (перерешивает все footage-оружия) |
| `Dungeon` | `DungeonBuildMenu.BuildContent` | ~3.5 мин в последнем замере; сам `DungeonContentBuilder.Build` доходил до ~15 мин |
| `All` | `DungeonBuildMenu.BuildAll` | минуты, переписывает сцены и префабы |

```csharp
// execute_code
return Game.Scripts.Editor.RebuildVerify.Run("Verify");
```

- `Battle` и `All` — полная пересборка контента. Использовать их просто для перекомпиляции нельзя, для этого есть `Verify`.
- `Verify` может показать `compile: ok`, хотя ошибка CS оставила загруженной старую сборку. После правки скриптов вызовите в том же `execute_code` новый член кода, чтобы убедиться, что новый код загружен. Если не загружен, ищите через `read_console` с `filter_text "error CS"`.
- После пересборки, вызвавшей перекомпиляцию, запустите `Verify` ещё раз (он может отставать на один domain reload).
- `FAIL … logged errors: N` в `Battle` суммирует pose-проверки `BattleContentBuilder` по **всем** оружиям. Фильтруйте консоль по имени своего оружия.
- `Battle` и `Dungeon` через MCP возвращают `success:false` / `null`, но доходят до конца. Пусть сниппет пишет результат в файл, ждите этот файл.

## Порядки пересборки

Как устроен конвейер и почему порядок именно такой — [Генерация контента (Editor)](#/code/editor). Пункты меню — `Tools/Game/…`.

| Что изменил | Что запустить |
|---|---|
| Всё / не уверен | `Dungeon/Build All` (или `RebuildVerify.Run("All")`) |
| Позу, тайминг, движение атаки | `Battle/Rebuild Animations And Content` (режим `Battle`) — клипы **и** трассы |
| Только FP-действия (CastFp, UseFp, equip…) | `Battle/Rebuild First Person Actions` (`BattleAnimationBuilder.RebuildFirstPerson()`), затем откатить шум (см. ниже) |
| Числа оружия (урон, блок, сила) | `Battle/Build Content` |
| Новое или переделанное оружие | код библиотеки и префаб-билдера → Battle rebuild → превью и сравнения → Battle rebuild → `Dungeon/Build Content` (хитбокс блока и вложения в префабах тел) → `Build Scene` → плей-тест. Подробно — [Контент подземелья](#/pipelines/dungeon-content#новое-оружие-порядок-сборки) |
| Модель или пропорции персонажа | `Battle/Build Character` → анимации и контент |
| Предметы, классы, перки, способности, лут, мобы | `Dungeon/Build Content` (режим `Dungeon`). Заново рендерит все PNG иконок (шумный diff) |
| Состав компонентов бойца (`CreateFighter`) | `Dungeon/Build Content` — искатель и мобы собираются из него заново |
| Всё, кроме анимаций | `Build Textures` → `Build Battle Content` → `Build Content` → `Build Scene` → `Build Hub Scene` / `Build Character Select Scene` |
| Экран UI, состав `[System]`, директор, пул мобов | только билдеры сцен: `Dungeon/Build Scene` (хаб — `Build Hub Scene`, выбор персонажа — `Build Character Select Scene`) |
| Макет комнаты | правка атласа → `Catacombs/Apply Mockups` (или `… Of Selected Rooms`) → переоткрыть сцену → `Bake Room Lightmaps` → `Check Rooms`. См. [Макеты → комнаты](#/pipelines/mockups) |
| Макет хаба | `node Docs/02_Gameplay/HubMockup/tools/export.js` → `Hub/Apply Mockup` → `Build Hub Scene` (или `Hub/Rebuild Hub From Mockup`) |
| Записанные звуки | `Battle/Build Combat Sounds` → `Apply Combat Sounds To Scenes`. Новый набор без него в игру не попадает |
| Синтезированные звуки | `Dungeon/Build Audio` |
| Эффекты способностей | `Dungeon/Build Ability Vfx` |
| Новый сетевой префаб | `Tools/Fusion/Rebuild Prefab Table` (сам вызывается только из `Apply Mockups`, `Build Missing Rooms`, `Balance Room Lighting`) |
| Что угодно, что исполняет сервер (сцены, префабы, сетевые структуры) | `Network/Build Dedicated Server` — иначе клиент и сервер разойдутся. Без нужды не пересобирать: Dungeon Test из редактора сам хостит, если билд устарел |

## Частичные пересборки без полного ребилда

«Через reflection» здесь — вызов из `execute_code`: он компилируется против `Assembly-CSharp` и editor-типы видит только так (см. [Тестирование и запуск](#/pipelines/testing#unity-mcp-особенности)).

| Задача | Как |
|---|---|
| Один legs-клип (Mixamo/UAL) | `BattleAnimationBuilder.RecordLegs(rig, "Run", clip, drop, speed, lean, anchor, pace)` через reflection с `new BattlePoseRig()`, потом `SetDirty` + `SaveAssets`. GUID сохраняется |
| Атаки пары оружие+щит | `BakeShieldSwings(CreateAll())` через reflection, затем пересэмплировать `_attacks[i]._traceBase/_traceTip` конфигов пар через `BattleContentBuilder.TraceSampler.SampleTrace` |
| Одна ручная правка клипа | `AnimationEditBaker.Save` с сохранённым Source. `BakeAll` взял бы запечённый клип как источник |
| Carry-данные оружия (на спине) | `DungeonContentBuilder.SetCarry` через reflection вместо Build Content |
| Equip-время нового оружия | `_equipTime/_equipShown` конфига через `SerializedObject`, без полного ребилда контента |
| Одна комната (с `"edited":true`) | `CatacombRoomBuilder.ApplyMockups("Arena", "MinersRow")` через reflection → переоткрыть сцену → `BakeRooms(new[] { names })` (~0.2 мин на комнату) |
| Пересобрать одну комнату через Build Missing Rooms | Удалить её префаб + `.meta`, затем Build Missing Rooms |
| Новые NetworkObject-префабы | `Fusion.Editor.NetworkProjectConfigUtilities.RebuildPrefabTable()` — публичный метод Fusion, билдеры зовут его напрямую; вручную — меню `Tools/Fusion/Rebuild Prefab Table` |

## Шум пересборок: что откатывать

- `Configs/Battle/*.asset`: модель боя **не должна меняться** (жёсткое требование пользователя). После любого ребилда или смены тела проверить `git diff`. Смена тела сдвигала числа не больше чем на 0.3 мм.
- `RebuildFirstPerson` переписывает ~45 FP/equip `.anim` дрейфом float, теряет ручные правки `Hold.anim`, без причины меняет `Misericorde{Ecu,Shield}_Equip.anim`. Откатить все `M *.anim`, которые он оставил, кроме своих целей. `Fighter.controller` и новые клипы оставить.
- Полный Battle rebuild переписывает клипы с ручными правками (ArmingSword/VikingSword/Spellbook, MorningStar, BattleAxe_Idle) даже без изменений в коде. В коммит не брать, если они не были целью задачи.
- В конфигах накопился старый шум: стейджить только свои строки (`git show HEAD:p | sed … | git hash-object -w --stdin` + `git update-index --cacheinfo`).
- Сохранение `DungeonScene` переписывает две строки `repeatInterval`, их вернуть.
- Player/server-билд оставляет записи `preloadedAssets` в `ProjectSettings/ProjectSettings.asset`. Это шум, откатить.
- Каталог оружия запечён в Fighter, Adventurer и четыре префаба `Skeleton*`: новое оружие коммитить вместе со всеми шестью.
- `git checkout` открытой сцены или префаба вызывает модальное окно «reload?» в Unity, которое блокирует MCP. Откат шума автоматический классификатор тоже может запретить, тогда его делает пользователь.

## Подводные камни

- Пока идёт `Rebuild Animations And Content`, скрипты не править. Окончание ловить по timestamp `ShieldDummy.prefab` / `Fighter.prefab`.
- Ребилд удаляет и создаёт заново `Fighter.controller`. Префабы, которые никакой билдер не пересохраняет (Adventurer, монстры), до реимпорта держат null-контроллер: оружие невидимо, `animator.layerCount == 0`. Это лечит `ReloadUsers`, проверьте его первым делом.
- После Battle rebuild переоткрыть `AnimationEditor.unity`: открытая сцена держит устаревшую ссылку на контроллер (`AnimatorOverrideController with no AnimatorController`, `UnassignedReferenceException: _animator`).
- Ключи клипов должны лежать на сетке 60 Гц (sampler читает i/60), иначе появляются кадры-глитчи.
- Новый префикс оружия: SwingPreview рисует оружие только после того, как ребилд создаст `Configs/Battle/<Prefix>.asset`. Поэтому один ребилд нужно сделать в самом начале.
- Билдер сцены спрашивает про сохранение грязной сцены, и это блокирует MCP. Сначала `EditorSceneManager.OpenScene` целевой сцены, потом билдер через reflection.
- `EditorApplication.delayCall` не срабатывает, пока Unity в фоне. Билдеры вызывать напрямую и проверять mtime `Library/ScriptAssemblies/Assembly-CSharp-Editor.dll`.
- Долгие пункты меню (`Build All`, Apply Mockups, Build Dedicated Server) возвращают «disconnected» через ~30 с, но продолжают работать. Конец ловить в `Editor.log` по строкам `Scene built`, `Mockups applied`, `Room lightmaps baked`, `[NetworkBuildMenu] Build Succeeded`.
- После краша редактора посреди Apply Mockups в `Assets/Game/Meshes/Dungeon` оставались пустые меши `KitBox_*.asset` (`vertexCount == 0`). `CatacombKit.Apply` теперь пересоздаёт их, но после краша их стоит проверить.
- StackOverflow в editor-коде оставляет пустой AssetDatabase, а Odin удаляет свой модуль Unity.Mathematics. Нужно перезапустить Unity и сделать `git checkout` модуля.
- Файлы `ProjectSettings/*.asset`, изменённые на диске, запущенный редактор не перечитывает и при следующем сохранении откатывает. Применять через API.

**Источники:** `Assets/Game/Scripts/Editor/**` (`MenuItem`, `RebuildVerify.cs`, `BattleBuildMenu.cs`, `DungeonBuildMenu.cs`); memory: `battle-asset-pipeline.md`, `new-weapon-pipeline-quirks.md`, `dungeon-prototype.md`, `unity-mcp-quirks.md`, `fusion-quirks.md`, `mockup-atlas.md`, `room-lighting.md`, `hub-in-game.md`, `mixamo-locomotion-import.md`, `carried-gear.md`, `editor-rendering-quirks.md`; `CLAUDE.md`.
