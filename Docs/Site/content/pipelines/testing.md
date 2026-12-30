# Тестирование и запуск

## Перед любым плей-тестом: сохранение пользователя

Плей-тесты используют настоящие PlayerPrefs. Смерть = потеря кита, и однажды тестовый персонаж так обнулил кит пользователя.

```bat
reg export "HKCU\Software\Unity\UnityEditor\DefaultCompany\Marrowdeep" backup.reg
:: … тест …
reg import backup.reg
```

- Ключи: слот 0 = `dad.*`, слот n = `dad{n+1}.*`, выбранный слот `dad.slot`, общий стэш `dad.shared`, клоны ParrelSync с префиксом `clone<N>.`.
- Безопасный тест класса: свободный слот → `StashService.CreateCharacter(slot, classId)`, `SelectSlot`, тест, затем `DeleteCharacter` + `SelectSlot(0)`.
- После теста: `manage_editor stop`, `reg import`, переоткрыть сцену, которая была открыта у пользователя.

## Dungeon Test

Тестовый режим подземелья: выбранные комнаты без случайных монстров, монстры вызываются вручную.

- Запуск в редакторе: play в `HubScene` (стартует сразу в хабе) → книга спусков (`HubBoardView`) → назначение Dungeon Test → Start. Без ввода: private `ShowDestination(…)` + `StartRun()` через reflection. Сейчас у книги одно назначение, `ShowDestination(0)`.
- `DungeonScene` поднимается за ~40 с как Host, если серверный билд устарел. Свежий `DungeonServer` делает редактор клиентом, поэтому host-side вещи тестировать до пересборки сервера.
- Комнаты: `CatacombGenerator._testRooms` (см. [Макеты → комнаты](#/pipelines/mockups)). Старт и ряд сундуков (Small/Large Oak, Golden) в первой комнате.
- **F2** — [Workbench](#/pipelines/workbench); его раздел Monsters (только при `MatchComponent.IsTest`) — по кнопке на каждый монстр из `DungeonDirector.TestMonsters` (`_monsters` этажа + `_testExtras` + `_bossPrefab`; босс сейчас не назначен), монстр появляется в нескольких шагах перед игроком лицом к нему. «Clear all» убирает всех. RPC `PlayerSessionComponent.RpcSpawnTestMonster`.
- Новый монстр должен попасть в этот список, иначе его не протестировать (см. [Контент подземелья](#/pipelines/dungeon-content)).
- В Dungeon Test нет случайного спавна монстров, нет босса, рой сходится к средней комнате.
- Туман войны без глаз: private `MapFogView._fog` (Color32[256×256], альфа 255 = закрыто, 0 = открыто) на объекте `[UI]`; пиксель игрока `(x + size/2) · 256 / size`, `size` = 239,4 м. После `FighterMoveComponent.Teleport` число открытых пикселей растёт на ~230 за круг.

## Хаб как песочница

- В хабе кит не рискует (пол здоровья = 1). `HubDirector` каждый кадр ставит всех бойцов в одну команду и делает их мирными вне зала.
- Тест урона: выключить директор (`enabled = false`), `Receiver.SetTeam(2)` монстру и `Combat.SetPeaceful(false)` игроку, потом включить обратно.
- Экипировка без UI: `adv.Inventory.SetEquipment(EquipSlot.Weapon1Main, new ItemStack { ItemId, Count = 1, Rarity = 1 })`. Перед остановкой очистить слоты.
- Удар рядом с геометрией хаба сначала отражается от неё. Бить на открытом месте (точка спавна).

## Headless-тесты через MCP (`execute_code`)

| Что | Как |
|---|---|
| UI-кнопки | вызвать `onClick`: `[UI]/Select/Slot{i}`, `[UI]/Select/Enter Hub`, `[UI]/Create/Class<Name>`, `[UI]/Create/Create`, `[UI]/Result/Return`. Страницы хаба: private `HubUiRoot.Open(HubStation, index, title)`, затем `[UI]/Pages/Board/Descent/Map|Start|Queue|Characters`, `[UI]/Pages/Board/Party/…` |
| Host-side вызовы | `RpcSelectClass`, `FighterMoveComponent.Teleport`, `BattleContext.Input.SetLook`, `Runner.Spawn(LoadAssetAtPath<NetworkObject>(…))`, `container.Complete(adventurer)`, `Descend`, `Extract`, `Fighter.Health.Kill()`, private `DungeonDirector.OpenEscapePortal(0, i)` (порталов спуска на этаже 1 нет — `SetDescendPortal` ничего не откроет) |
| Фейковый ввод | бит в `BattleInputPolling._buttons` + `_resetButtons=false` через reflection (ЛКМ = `PlayerInputButtons.Primary`). Оси движения не подделать (`Input.GetAxisRaw`) |
| Временные ряды | callback `EditorApplication.update`, пишущий в `UnityEditor.SessionState` |
| Скриншот на пике | `ScreenCapture.CaptureScreenshot("Temp/x.png")` из update-callback, когда `StateTime` в активном окне. `manage_camera screenshot` не видит overlay UI |

- После входа в play mode хост-сессии нужно ~5–8 с, чтобы появились бойцы: опрашивать `FighterComponent.All.Count`.
- Fusion-объекты называются `[id] Name`, искать по `Contains`.
- Монстры убивают стоящего игрока за 1–2 с. Для визуальных проверок деспавнить `MonsterComponent.All`. Тестовых монстров спавнить на NavMesh внутри карты.
- ShieldDummy отражает первый взмах. У манекенов нет коллайдера на слое Character: ловушки тестировать на монстре.
- Редактор в фоне крутит play mode на ~4 fps: время брать из `combat.StateTime`, а не со стенных часов.
- **Никогда не править скрипты в play mode:** следующий refresh перезагрузит домен и убьёт сессию Fusion. Порядок: stop → правка → refresh → play. Перед `isPlaying = true` выполнить `RebuildVerify.Run("Verify")`, чтобы отложенная компиляция не прилетела посреди сессии.
- `DungeonScene` напрямую сессию не стартует (нет runner, `DungeonContext` null). Заходить через хаб/лобби. Раскладки катакомб можно проверять в edit mode: `CatacombGenerator.Generate(seed)` + `BakeNavMesh()` + `NavMesh.CalculatePath` короткими прыжками (≤ 36 м, иначе PathPartial), потом переоткрыть сцену без сохранения.

## Мультиплеер и dedicated server

- Релиз будет на dedicated-серверах. Матчмейкер запускает `Builds/DedicatedServer/DungeonServer.exe` или откатывается на Host. В режиме Host сессия умирает, когда хост уходит или спускается, поэтому для честной проверки dedicated-пути нужен серверный билд или клон с аргументом `server`.
- Сервер = обычный StandaloneWindows64-плеер (`NetworkBuildMenu.Build`, модуль Dedicated Server для 6000.5 не установлен, пользователь решил оставить так). Сборка: `Tools/Game/Network/Build Dedicated Server`, 2.5–5 мин, после многих новых материалов 30+ мин. Без нужды не запускать.
- Устаревание определять по mtime `DungeonServer_Data/Managed/Assembly-CSharp.dll`, а не exe. Устаревший сервер даёт у клиента «Behaviour count mismatch» и двойное движение. `LocalServer.IsStale` читает dll и следит за `Prefabs/Dungeon`.
- **ParrelSync:** клон `D:\GameDevelopment\PF-Multiplayer-Game_clone_0`, аргумент `client_0`. Аргументы с `server` / `trio` переключают роль/режим. Аккаунт клона использует PlayerPrefs `clone<N>.` и стартует без персонажей.
- Photon `FixedRegion = eu`, чтобы два редактора встретились.
- Рецепт: CharacterSelect → Enter Hub → Party/Queue/Start. Порталы побега форсировать через private `DungeonDirector.OpenEscapePortal(0, i)`; спуск не проверяется — этаж один, порталов спуска нет.
- Ошибки Fusion, которые уже встречались: «guid failed to be translated into a prefab id» → `RebuildPrefabTable()`. Клиент завис в данже с `OutOfMemoryException … All buckets are full` → поднять `Heap.PageCount` в `NetworkProjectConfig.fusion` (сейчас 1024). Все мили-удары молча мажут → превышен бюджет хитбоксов (4096).
- Плейтест-сборка для тестеров: `Tools/Game/Network/Build Playtest` → `Builds/Playtest.zip`.

## Headless batch mode (редактор закрыт)

```bat
Unity.exe -batchmode -quit -projectPath D:\GameDevelopment\PF-Multiplayer-Game -executeMethod Namespace.Class.Method -logFile x.log
```

- `-quit` нужен для билдеров (~3 мин). Для play-mode прогона `-quit` не ставится: метод открывает сцену, ставит флаг в `UnityEditor.SessionState` и вызывает `EditorApplication.EnterPlaymode()`. `[InitializeOnLoad]`-конструктор после reload заново цепляет `EditorApplication.update`, пишет отчёт в файл и вызывает `EditorApplication.Exit(0)`.
- Fusion Single-сессия стартует за ~13 с. `[System]` уходит в DontDestroyOnLoad, поэтому `[UI]` искать через `SceneManager.GetActiveScene().GetRootGameObjects()`.
- Ошибка компиляции даёт тихий exit 0: в логе искать `error CS`. `Temp/` стирается при выходе, отчёты писать в другое место.
- Первый `camera.Render()` временной камеры выходит с неверным светом. Сначала отрендерить кадр «на выброс».
- MCP может быть подключён к **другому** проекту Unity. Перед изменениями проверить `Application.dataPath`.

## Проверка компиляции без Unity

Если редактор закрыт и запускать его нельзя, компиляцию можно проверить за ~1 мин компилятором из поставки Unity:

```bat
"C:/Program Files/Unity/Hub/Editor/<version>/Editor/Data/DotNetSdk/dotnet.exe" ^
  "C:/Program Files/Unity/Hub/Editor/<version>/Editor/Data/DotNetSdk/sdk/8.0.318/Roslyn/bincore/csc.dll" @file.rsp
```

- `.rsp` собирается небольшим Node-скриптом из `Assembly-CSharp.csproj` / `Assembly-CSharp-Editor.csproj`: `<Compile Include>` → исходники, `<HintPath>` → `-r:`, `<ProjectReference>` → `-r:Library/ScriptAssemblies/<name>.dll`, `<DefineConstants>` → `-define:`, плюс `-nologo -noconfig -nostdlib+ -target:library -langversion:<LangVersion> -out:<scratch>`.
- Для editor-сборки ссылку на `Library/ScriptAssemblies/Assembly-CSharp.dll` заменить на только что собранную runtime-dll.
- Проверяется только C#: без Fusion weaving, сериализации и ребилда ассетов. Новый `.cs` попадёт в csproj только после регенерации, поэтому до неё его добавляют руками.
- На 6000.4 путь был `Editor/Data/NetCoreRuntime/dotnet.exe` + `Editor/Data/DotNetSdkRoslyn/csc.dll`.

## Unity MCP: особенности

- `execute_code` компилируется только против `Assembly-CSharp`: editor-типы через `System.Type.GetType("…, Assembly-CSharp-Editor")` + reflection. Синтаксис C# 6: без pattern matching, писать `UnityEngine.Object`. Тело без `using` и top-level классов.
- Долгие вызовы отваливаются по таймауту, но доходят до конца. Пусть сниппет пишет результат в файл, ждите файл.
- `AssetDatabase.DeleteAsset` в `execute_code` заблокирован. Удаление (только с разрешения пользователя): shell `rm` ассета + `.meta`, затем `refresh_unity`.
- Если MCP отвалился после domain reload (ECONNREFUSED), сервер на `http://127.0.0.1:8080/mcp` обычно ещё отвечает: можно ходить через `Temp/mcp.py` (JSON-RPC). Если порт закрыт совсем, процесс сервера не запущен: запустить `uvx --from "mcpforunityserver==<версия пакета>" mcp-for-unity --transport http --http-url http://127.0.0.1:8080`, затем пользователь жмёт Start Session в Window → MCP for Unity.
- Модальные окна (reload после `git checkout` открытого файла, сохранение грязной сцены, ошибка MoveAsset) блокируют MCP. Их закрывает пользователь.
- Git Bash heredoc с C# или апострофами ломается. Скрипты писать через Write в файл. `sed -i` в Git Bash переводит в LF каждый переданный файл, даже без совпадений.

## Производительность

Цель — 60+ FPS в подземелье на GTX 1660 Super с запасом под пропсы и мобов. Замеры 2026-12-30: Dungeon Test (12 комнат, 62–63 моба), редактор — хост, 2560×1248, 1660S + Ryzen 5 3600.

| Состояние | Средний кадр, мс |
|---|---|
| Debug-компиляция C# (как было) | ~45 |
| Release-компиляция | 22,3 |
| + сложенные скелеты держат позу без аниматора | 15,2 |
| + спящие скелеты не симулируются | 12,9 |
| + отлетавшие снаряды не обходятся (Fusion Render 1,8 → 0,9 мс) | 12,9 (в этом прогоне часть мобов уже не спала) |

- **Редактор держать в Release** (значок жука в статус-баре); Debug — только на время отладки, без него нет брейкпойнтов.
- **Упор в CPU**, GPU 5–8 мс. Тени, SSAO, частицы, свет и меши при этом дают 0–2 мс: возвращаться к ним, когда упрёмся в GPU.
- **Самая тяжёлая комната — Four Chambers**: 16,0 мс (p95 17,0), ~350 setpass против ~100 в других. Резерв: разобрать её во Frame Debugger, сравнить `StaticBatchingUtility.Combine` с GPU Resident Drawer.
- **Второй резерв** — убрать отдельную камеру UI (Canvas в Screen Space Overlay), оценка 1–1,5 мс.
- **В билде не мерили.**
- В Release JIT запекает `static readonly`: подмена `GameServer.s_account` на `kittest.` не действует, для тестов брать свободный слот персонажа.
- Прибывшего игрока мобы не видят, пока действует `IsLoadingIn` (до первого движения или `LoadInProtection`).

Не заданы: целевые разрешение, CPU, RAM и время загрузки клиента; для сервера — tick rate, бюджет CPU и памяти, число игроков, трафик. Ещё не разобранные кандидаты: LOD, пул объектов, сетевой куллинг, дистанция симуляции ИИ, стриминг сцен.

**Источники:** `Assets/Game/Scripts/Dungeon/View/Workbench/WorkbenchView.cs`, `DungeonUiRoot.cs`, `Dungeon/System/DungeonDirector.cs`, `CatacombGenerator.cs`, `Editor/Dungeon/NetworkBuildMenu.cs`; memory: `play-test-recipes.md`, `multiplayer-dedicated-server.md`, `fusion-quirks.md`, `compile-check-without-unity.md`, `unity-mcp-quirks.md`, `hub-in-game.md`, `mockup-atlas.md`, `great-hall-shaft-task.md`, `fps-optimization-task.md` (план FPS), `new-weapon-pipeline-quirks.md`.
