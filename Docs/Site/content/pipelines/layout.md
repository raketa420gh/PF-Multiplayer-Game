# Где что лежит

Практическая карта: где лежит генерированный контент и где искать инструменты. Папки кода, слои и namespace — [Структура и сцены](#/code/structure).

## Assets/Game

Почти всё в `Configs`, `Prefabs`, `Animations`, `Meshes`, `Materials`, `Lightmaps`, `Textures/Icons` и в сценах **генерируется** билдерами ([Сборка и пересборка](#/pipelines/build)). Источник — код в `Scripts/Editor`.

| Путь | Содержимое |
|---|---|
| `Scripts/{Battle,Dungeon,Common,System,Player,GameObjects}` | Рантайм-код — см. [Структура и сцены](#/code/structure#папки-и-слои) |
| `Scripts/Editor` | `RebuildVerify.cs`, `MedkitPickUpVfxBuilder.cs` |
| `Scripts/Editor/Battle` | Анимационный и боевой пайплайн: `BattleAnimationBuilder`, `BattleAnimationLibrary`, `BattleContentBuilder`, `BattleCharacterBuilder`, `CombatSoundBuilder`, `SwordFootage`, `SwingPreview`, `ClipPreview`, файлы атак `*Attacks.cs` / `*Motions.cs`, меши и материалы оружия |
| `Scripts/Editor/Dungeon` | Контент и уровни: `DungeonContentBuilder`, библиотеки `DungeonItemLibrary` / `DungeonClassLibrary` / `DungeonWeaponLibrary`, `Catacomb*` (комнаты, кит, detail, свет, проверки), `Hub*`, `DungeonUiBuilder`, `NetworkBuildMenu`, `TripoPropBuilder` |
| `Animations/Battle` | Сгенерированные клипы оружия/тела, `Fighter.controller` |
| `Animations/BattleSource` | Исходные клипы для ручных правок (Source записей `AnimationEdits`) |
| `Animations/Dungeon` | Контроллеры и маски монстров со своим аниматором (BoneSpider), idle торговцев (`MerchantIdle`, `MannequinIdle.FBX`) |
| `Audio/Battle/Weapons/<set>/` | Звуки оружия по наборам |
| `Audio/Dungeon/{Steps,Items,Monsters,Props,Abilities,Portal}` | Шаги, звуки предметов по семействам, монстры, пропсы, способности. В корне старые синтезированные/одиночные wav |
| `Configs/Battle` | Конфиги оружия `<Prefix>.asset` (модель боя, не менять дрейфом), пары оружие+щит (`<Weapon>Shield/Ecu.asset`), `AnimationEdits.asset`, `Body.asset`, `HitZones.asset`, `Movement.asset`, `Sounds/` |
| `Configs/Dungeon` | `ItemDatabase.asset`, `Dungeon.asset`, `Items/`, `Classes/`, `Abilities/`, `Loot/`, `Monsters/`, `Merchants/`, `Footsteps.asset`, `AbilityVfx.asset`, Volume-профили сцен, `SpiderBody.asset` и др. |
| `Lightmaps` | Лайтмапы комнат `<Room>-N.exr`, `Bake.lighting` |
| `Materials/{Battle,Dungeon,Hub,Vfx}` | Материалы (Hub: плоские `Hub_*` блокаута) |
| `Meshes/{Battle,Dungeon,Vfx}` | Сгенерированные меши. `Meshes/Dungeon/Detail/Hub.catdetail` — look-слой хаба (пустой; у комнат удалён, DD-041) |
| `Models/{Animations,Armor,Characters,Environment,Items,Monsters,Weapons}` | Сторонние и Tripo-модели: `<Category>/<PascalName>/` (Mixamo в `Animations/Mixamo`, тело игрока `Characters/Player`) |
| `Prefabs/Battle` | `Fighter`, `Character`, оружие, снаряды |
| `Prefabs/Dungeon` | Adventurer, монстры, контейнеры, двери, порталы, `Mech*` (механизмы комнат), `Catacombs/` (комнаты и кит, **принадлежат пользователю**), `Hub/` (`HubBlockout.prefab`), `Tripo/`, `Armor/`, `Items/`, `UI/`, `Medieval/` |
| `Prefabs/Vfx` | VFX |
| `Scenes` | `CharacterSelectScene`, `HubScene`, `DungeonScene`; `AnimationEditor` (инструмент, не в билде), `SampleScene` (первый прототип) |
| `Shaders` | `WorldStone` (мировая проекция кладки), `InteractOutline`, `Footprint` (следы Fresh Trail), `Mirror` |
| `Textures/{Battle,Dungeon,Weapons,UI,Vfx,Minimap}` | Сгенерированные/служебные текстуры |
| `Textures/Icons` | Иконки (`Painted/` — ComfyUI, предпочитаются процедурным) |
| `Textures/PolyHaven`, `Textures/Cgbookcase` | CC0 PBR (только diff / nor_gl / arm) |

## Остальное в Assets

| Путь | Что |
|---|---|
| `Assets/TripoModels` | Входящая папка Tripo3D Bridge. Разбирается вручную в `Assets/Game/Models` ([3D и арт](#/pipelines/art)) |
| `Docs/ArtSource/Blender` | Исходники Blender вне `Assets` (Unity их не импортирует): посадка одежды на тело игрока, см. [Подгонка одежды в Blender](#/pipelines/clothes-fit); `QuartermasterHalvard/` — модель интенданта с текстурами и референсом |
| `Assets/SpecialFolder` | Только референсы (правило пользователя), в т. ч. `Screenshots References` |
| `Assets/Settings` | URP-ассеты. `DefaultVolumeProfile.asset` содержит мусор (Lens Flare): сцены используют свои volume |
| `Assets/ParrelSync`, `Photon`, `Plugins`, `TextMesh Pro` | Сторонние пакеты |

## Корень репозитория

| Путь | Что |
|---|---|
| `tools/video_to_animation/` | Скрипты чтения футажа (`sheet.py`, `sheet2.py`, `frames.py`, `cuts.py`, `slow.py`, `refseq.py`, `fpseq.py`, `oursheet.py`), `BRIEF.md` для читателей, `compare.html` |
| `Tools/ClothesFit/` | Грубая посадка одежды Tripo на тело игрока в headless Blender (`lib.py`, `fit_pauper.py`) и экспорт готового комплекта в FBX для Unity (`export_fbx.py`), см. [Подгонка одежды в Blender](#/pipelines/clothes-fit) |
| `Tools/WeaponGen/` | Модели оружия кодом в headless Blender: FBX и PBR-текстуры (цвет, нормали, металл/AO/гладкость). Вилы (боевой посох — так же, `quarterstaff.py`): `blender --background --factory-startup --python Tools/WeaponGen/pitchfork.py -- <папка> <папка сканов> [размер] [папка превью]`, пути абсолютные; сканы CC0 — rough_wood, fine_grained_wood, rust_coarse_01, brown_leather |
| `Tools/NpcRig/` | Скелет и веса для статичной T-позы NPC в headless Blender и экспорт в FBX: `blender --background --factory-startup Docs/ArtSource/Blender/QuartermasterHalvard/QuartermasterHalvard.blend --python Tools/NpcRig/rig_halvard.py -- <путь к FBX>` |
| `tools/RoomLayouts/index.html` | Страница «Катакомбы — макеты комнат» |
| `Builds/DedicatedServer/` | `DungeonServer.exe` (устаревание определять по `DungeonServer_Data/Managed/Assembly-CSharp.dll`) |
| `Builds/Playtest/`, `Builds/Playtest.zip` | Сборка для тестеров |
| `.claude/skills/dad-sound-alike/` | Скилл DaD-подобных звуков |

## Docs

HTML-инструменты, макеты и референсы (атлас, макет хаба, UI-экраны, аниматик, ревью-страницы анимаций, `References/`, `06_Art/`, `07_Audio/`) с командами запуска — [Инструменты и макеты](#/pipelines/tools).

| Папка | Что там |
|---|---|
| `Docs/Site/` | Эта вики: `content/<раздел>/<страница>.md`, `manifest.json`, `tags.json`; списки задач — `content/plan/sleeping-tasks.md`, `daily-tasks.md` (выполненное отмечать `[x]`). Запуск: `start.bat` → http://127.0.0.1:8765/Site/; после правок без сервера — `py Docs/Site/server.py --bundle` |
| `Docs/Site/content/catalog/class-*.md`, `Docs/Site/assets/classes/` | Страницы классов (по одной на класс, индекс — [Классы, перки и скиллы](#/catalog/classes)) и их иконки: копии игровых `Assets/Game/Textures/Icons/Abilities/*.png`, 128 px WebP |
| `Docs/03_World/Lore.md`, `Docs/06_Art/*.md`, `Docs/LevelMockups/Atlas/tools/README.md` | Исходники страниц, оставленные на старых местах (на них ссылается код или инструменты); сайт правит их там же |

## Вне репозитория

| Путь | Что |
|---|---|
| `D:\DaD_Sounds\` | Референсы DaD, CC0-исходники, сгенерированные дубли, декодеры |
| `D:\AI\ComfyUI_windows_portable`, `D:\AI\icons\` | Локальная генерация картинок и скрипт иконок |
| `D:\*.mp4`, `D:\<weapon>_refs\` | Видео-референсы пользователя |
| `D:\Steam\steamapps\common\Dark and Darker` | Установка DaD (только чтение имён/размеров и звуков-референсов) |
| `D:\GameDevelopment\PF-Multiplayer-Game_clone_0` | Клон ParrelSync |

**Источники:** листинг `Assets/Game` (2 уровня), `Assets/`, `tools/`, `Docs/`; `Assets/Game/Scripts/Editor/**`; memory: `unity-mcp-quirks.md`, `tripo-workflow.md`, `mockup-atlas.md`, `hub-mockup.md`, `hub-in-game.md`, `ui-screens-page.md`, `local-image-gen.md`, `footage-reference.md`, `sound-pipeline.md`, `multiplayer-dedicated-server.md`, `editor-rendering-quirks.md`, `video-to-animation-task.md`.
