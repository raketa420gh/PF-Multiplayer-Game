# Где что лежит

Структура проекта и её правила описаны в [Структура и сцены](#/code/structure). Ниже практическая карта: где лежит генерированный контент и где искать инструменты.

## Assets/Game

Почти всё в `Configs`, `Prefabs`, `Animations`, `Meshes`, `Materials`, `Lightmaps`, `Textures/Icons` и в сценах **генерируется** билдерами ([Сборка и пересборка](build.md)). Источник — код в `Scripts/Editor`.

| Путь | Содержимое |
|---|---|
| `Scripts/Battle` | Боевая система (бойцы, оружие, трейсы, аниматор) |
| `Scripts/Dungeon/{AI,Config,Content,Core,Network,System,View}` | Игра-подземелье. Все типы в namespace `Game.Scripts.Dungeon`, в какой бы папке ни лежали |
| `Scripts/Common`, `System`, `Player`, `GameObjects` | Общий код |
| `Scripts/Editor` | `RebuildVerify.cs`, `MedkitPickUpVfxBuilder.cs` |
| `Scripts/Editor/Battle` | Анимационный и боевой пайплайн: `BattleAnimationBuilder`, `BattleAnimationLibrary`, `BattleContentBuilder`, `BattleCharacterBuilder`, `CombatSoundBuilder`, `SwordFootage`, `SwingPreview`, `ClipPreview`, файлы атак `*Attacks.cs` / `*Motions.cs`, меши и материалы оружия |
| `Scripts/Editor/Dungeon` | Контент и уровни: `DungeonContentBuilder`, библиотеки `DungeonItemLibrary` / `DungeonClassLibrary` / `DungeonWeaponLibrary`, `Catacomb*` (комнаты, кит, detail, свет, проверки), `Hub*`, `DungeonUiBuilder`, `NetworkBuildMenu`, `TripoPropBuilder` |
| `Animations/Battle` | Сгенерированные клипы оружия/тела, `Fighter.controller` |
| `Animations/BattleSource` | Исходные клипы для ручных правок (Source записей `AnimationEdits`) |
| `Animations/Dungeon` | Контроллеры и маски монстров со своим аниматором (BoneSpider, Juggernaut) |
| `Audio/Battle/Weapons/<set>/` | Звуки оружия по наборам |
| `Audio/Dungeon/{Steps,Items,Monsters,Props,Abilities,Portal}` | Шаги, звуки предметов по семействам, монстры, пропсы, способности. В корне старые синтезированные/одиночные wav |
| `Configs/Battle` | Конфиги оружия `<Prefix>.asset` (модель боя, не менять дрейфом), пары оружие+щит (`<Weapon>Shield/Ecu.asset`), `AnimationEdits.asset`, `Body.asset`, `HitZones.asset`, `Movement.asset`, `Sounds/` |
| `Configs/Dungeon` | `ItemDatabase.asset`, `Dungeon.asset`, `Items/`, `Classes/`, `Abilities/`, `Loot/`, `Monsters/`, `Merchants/`, `Footsteps.asset`, `AbilityVfx.asset`, Volume-профили сцен, `SpiderBody.asset` и др. |
| `Lightmaps` | Лайтмапы комнат `<Room>-N.exr`, `Bake.lighting` |
| `Materials/{Battle,Dungeon,Hub,Vfx}` | Материалы (Hub: плоские `Hub_*` блокаута) |
| `Meshes/{Battle,Dungeon,Vfx}` | Сгенерированные меши. `Meshes/Dungeon/Detail/<Room>.catdetail` — look-слой комнат и хаба |
| `Models/{Animations,Armor,Characters,Environment,Items,Monsters,Weapons}` | Сторонние и Tripo-модели: `<Category>/<PascalName>/` (Mixamo в `Animations/Mixamo`, тело игрока `Characters/Player`) |
| `Prefabs/Battle` | `Fighter`, `Character`, оружие, снаряды |
| `Prefabs/Dungeon` | Adventurer, монстры, контейнеры, двери, порталы, `Mech*` (механизмы комнат), `Catacombs/` (комнаты и кит, **принадлежат пользователю**), `Hub/` (`HubBlockout.prefab`), `Tripo/`, `Armor/`, `Items/`, `UI/`, `Medieval/` |
| `Prefabs/Vfx` | VFX |
| `Scenes` | `HubScene`, `DungeonScene`, `CharacterSelectScene`, `AnimationEditor` |
| `Shaders` | `WorldStone` (мировая проекция кладки), `InteractOutline`, `XRaySilhouette`, `Mirror` |
| `Textures/{Battle,Dungeon,Weapons,UI,Vfx,Minimap}` | Сгенерированные/служебные текстуры |
| `Textures/Icons` | Иконки (`Painted/` — ComfyUI, предпочитаются процедурным) |
| `Textures/PolyHaven`, `Textures/Cgbookcase` | CC0 PBR (только diff / nor_gl / arm) |

## Остальное в Assets

| Путь | Что |
|---|---|
| `Assets/TripoModels` | Входящая папка Tripo3D Bridge. Разбирается вручную в `Assets/Game/Models` ([3D и арт](art.md)) |
| `Assets/SpecialFolder` | Только референсы (правило пользователя), в т. ч. `Screenshots References` |
| `Assets/Settings` | URP-ассеты. `DefaultVolumeProfile.asset` содержит мусор (Lens Flare): сцены используют свои volume |
| `Assets/ParrelSync`, `Photon`, `Plugins`, `TextMesh Pro` | Сторонние пакеты |

## Корень репозитория

| Путь | Что |
|---|---|
| `tools/video_to_animation/` | Скрипты чтения футажа (`sheet.py`, `sheet2.py`, `frames.py`, `cuts.py`, `slow.py`, `refseq.py`, `fpseq.py`, `oursheet.py`), `BRIEF.md` для читателей, `compare.html` |
| `tools/RoomLayouts/index.html` | Страница «Катакомбы — макеты комнат» |
| `Builds/DedicatedServer/` | `DungeonServer.exe` (устаревание определять по `DungeonServer_Data/Managed/Assembly-CSharp.dll`) |
| `Builds/Playtest/`, `Builds/Playtest.zip` | Сборка для тестеров |
| `.claude/skills/dad-sound-alike/` | Скилл DaD-подобных звуков |

## Инструменты в Docs

| Папка | Что там | Как запускать |
|---|---|---|
| `Docs/LevelMockups/Atlas/` | Атлас модулей катакомб + превью генератора. Данные `data/`, код комнат `tools/rooms/`, правила `tools/README.md` | `index.html#room/<Name>`, `node tools/build.js <Room>`, `node tools/shot.js …` |
| `Docs/02_Gameplay/HubMockup/` | Макет хаба «Устье» (`index.html`, `look.js`, `scenes.js`), экспорт `tools/export.js` → `export/hub.json` | `index.html#at=x,z,yaw,pitch,full`, `node tools/export.js`, `node tools/shot.js` |
| `Docs/Site/content/catalog/class-*.md`, `Docs/Site/assets/classes/` | Страницы классов на сайте (по одной на класс, индекс — `catalog/classes.md`) и их иконки: копии игровых `Assets/Game/Textures/Icons/Abilities/*.png`, 128 px WebP | [Классы, перки и скиллы](#/catalog/classes) |
| `Docs/03_World/IntroAnimatic/` | HTML-аниматик интро (`shots.js`, `sets.js`, `data/`, `tools/build.js`) | `index.html` |
| `Docs/Tasks/UI_Screens/` | HTML-порт всех экранов `DungeonUiBuilder` (`engine.js`, `screens.js`, `data.js`, `sprites.js`) | `index.html#shot=<ID>` |
| `Docs/Tasks/<X>_Animations/` | Ревью-страницы анимаций: `ArmingSword_Animations`, `Club_Animations`, `Zweihander_Animations`, `BoneSpider_Animations` | `index.html` / `mockup/index.html` |
| `Docs/Tasks/*.md` | Списки задач (`Daily Tasks.md`, `Sleeping Tasks.md`) | выполненное отмечать `[x]` |
| `Docs/References/` | `3D Objects Refs` (виды front/left/back для Tripo), `DarkAndDarker`, `DungeonRooms`, `catacomb-room-choice.json` | — |
| `Docs/06_Art/Logo/` | Логотип `marrowdeep_logo.png` | — |
| `Docs/06_Art/TripoRefs/` | Референс-виды из ComfyUI для Tripo (`<Name>_front|left|back|sheet.png`) | — |
| `Docs/07_Audio/` | `Audio_Design.md`, атрибуция CC0 `AbilitySoundSources.csv`, `ItemSoundSources.csv` | — |
| `Docs/05_Technical/` | Архитектура, структура проекта, data-driven, производительность, билд/релиз, стандарты кода, тестовая сцена анимаций, журнал Video → Animation | — |

## Вне репозитория

| Путь | Что |
|---|---|
| `D:\DaD_Sounds\` | Референсы DaD, CC0-исходники, сгенерированные дубли, декодеры |
| `D:\AI\ComfyUI_windows_portable`, `D:\AI\icons\` | Локальная генерация картинок и скрипт иконок |
| `D:\*.mp4`, `D:\<weapon>_refs\` | Видео-референсы пользователя |
| `D:\Steam\steamapps\common\Dark and Darker` | Установка DaD (только чтение имён/размеров и звуков-референсов) |
| `D:\GameDevelopment\PF-Multiplayer-Game_clone_0` | Клон ParrelSync |

**Источники:** листинг `Assets/Game` (2 уровня), `Assets/`, `tools/`, `Docs/`; `Assets/Game/Scripts/Editor/**`; memory: `unity-mcp-quirks.md`, `tripo-workflow.md`, `mockup-atlas.md`, `hub-mockup.md`, `hub-in-game.md`, `ui-screens-page.md`, `local-image-gen.md`, `footage-reference.md`, `sound-pipeline.md`, `multiplayer-dedicated-server.md`, `editor-rendering-quirks.md`, `video-to-animation-task.md`.
