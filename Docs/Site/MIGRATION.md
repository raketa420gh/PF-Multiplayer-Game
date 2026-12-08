# Миграция документации в сайт (2026-12-07)

Вся текстовая документация `Docs/` перенесена в сайт `Docs/Site` (content/**.md). Исходники ниже удалены из `Docs/` (их история — в git до этого коммита).

## Удалённые файлы → страницы сайта

| Было | Стало |
|---|---|
| `Docs/01_Master_GDD/README.md` | `Docs/Site/content/overview/gdd.md` (Master GDD) |
| `Docs/01_Master_GDD/Game_Vision.md` | `Docs/Site/content/overview/vision.md` (Видение игры) |
| `Docs/01_Master_GDD/Core_Loops.md` | `Docs/Site/content/overview/core-loops.md` (Core Loops) |
| `Docs/README.md` | `Docs/Site/content/overview/docs-readme.md` (О документации) |
| `Docs/02_Gameplay/README.md` | `Docs/Site/content/gameplay/index.md` (Обзор раздела) |
| `Docs/02_Gameplay/Combat.md` | `Docs/Site/content/gameplay/combat.md` (Бой) |
| `Docs/02_Gameplay/Movement.md` | `Docs/Site/content/gameplay/movement.md` (Передвижение) |
| `Docs/02_Gameplay/Attributes.md` | `Docs/Site/content/gameplay/attributes.md` (Атрибуты (Гексаграмма)) |
| `Docs/02_Gameplay/Classes.md` | `Docs/Site/content/gameplay/classes.md` (Классы (дизайн)) |
| `Docs/02_Gameplay/Progression.md` | `Docs/Site/content/gameplay/progression.md` (Прогрессия) |
| `Docs/02_Gameplay/Inventory.md` | `Docs/Site/content/gameplay/inventory.md` (Инвентарь и экипировка) |
| `Docs/02_Gameplay/Economy.md` | `Docs/Site/content/gameplay/economy.md` (Экономика) |
| `Docs/02_Gameplay/Death_And_Loss.md` | `Docs/Site/content/gameplay/death.md` (Смерть и потери) |
| `Docs/02_Gameplay/Teamplay.md` | `Docs/Site/content/gameplay/teamplay.md` (Командная игра) |
| `Docs/02_Gameplay/Hub.md` | `Docs/Site/content/gameplay/hub.md` (Хаб) |
| `Docs/03_World/README.md` | `Docs/Site/content/world/index.md` (Обзор раздела) |
| `Docs/03_World/Intro_Cinematic.md` | `Docs/Site/content/world/intro.md` (Вступительный ролик) |
| `Docs/03_World/Map_Design.md` | `Docs/Site/content/world/map.md` (Дизайн карты) |
| `Docs/03_World/POI.md` | `Docs/Site/content/world/poi.md` (Точки интереса) |
| `Docs/03_World/PvE.md` | `Docs/Site/content/world/pve.md` (PvE) |
| `Docs/03_World/Bosses.md` | `Docs/Site/content/world/bosses.md` (Боссы) |
| `Docs/03_World/Loot.md` | `Docs/Site/content/world/loot.md` (Лут) |
| `Docs/03_World/Quests.md` | `Docs/Site/content/world/quests.md` (Квесты) |
| `Docs/03_World/Extraction.md` | `Docs/Site/content/world/extraction.md` (Extraction) |
| `Docs/03_World/Traps_And_Secrets.md` | `Docs/Site/content/world/traps.md` (Ловушки и секреты) |
| `Docs/04_Multiplayer/README.md` | `Docs/Site/content/multiplayer/index.md` (Photon Fusion 2) |
| `Docs/04_Multiplayer/Fusion_Architecture.md` | `Docs/Site/content/multiplayer/fusion.md` (Архитектура Fusion) |
| `Docs/04_Multiplayer/Matchmaking.md` | `Docs/Site/content/multiplayer/matchmaking.md` (Матчмейкинг) |
| `Docs/04_Multiplayer/Networked_Objects.md` | `Docs/Site/content/multiplayer/networked.md` (Сетевые объекты) |
| `Docs/04_Multiplayer/Security_AntiCheat.md` | `Docs/Site/content/multiplayer/security.md` (Безопасность и античит) |
| `Docs/05_Technical/README.md` | `Docs/Site/content/tech/index.md` (Обзор раздела) |
| `Docs/05_Technical/Architecture.md` | удалена 2026-12-08 (пустая заготовка) → `Docs/Site/content/code/index.md` (Карта кода) |
| `Docs/05_Technical/Unity_Project_Structure.md` | удалена 2026-12-08 → `Docs/Site/content/code/structure.md` (Структура и сцены) |
| `Docs/05_Technical/Data_Driven_Design.md` | удалена 2026-12-08 → `Docs/Site/content/code/conventions.md` (Правила кода и данных) |
| `Docs/05_Technical/Performance.md` | `Docs/Site/content/tech/performance.md` (Производительность) |
| `Docs/05_Technical/Build_And_Release.md` | `Docs/Site/content/tech/build-release.md` (Сборка и релиз) |
| `Docs/05_Technical/Coding_Standards.md` | удалена 2026-12-08 (пустая заготовка) → `Docs/Site/content/code/conventions.md` (Правила кода и данных) |
| `Docs/05_Technical/Animation_Test_Scene.md` | `Docs/Site/content/tech/anim-test-scene.md` (Animation Test Scene) |
| `Docs/05_Technical/Video_To_Animation_Process.md` | `Docs/Site/content/tech/video-to-anim.md` (Видео → анимация) |
| `Docs/06_Art/README.md` | `Docs/Site/content/art/index.md` (Обзор раздела) |
| `Docs/06_Art/Art_Direction.md` | `Docs/Site/content/art/direction.md` (Арт-дирекшн) |
| `Docs/06_Art/Characters.md` | `Docs/Site/content/art/characters.md` (Персонажи) |
| `Docs/06_Art/Environment.md` | `Docs/Site/content/art/environment.md` (Окружение) |
| `Docs/06_Art/Weapons.md` | `Docs/Site/content/art/weapons.md` (Оружие (арт)) |
| `Docs/06_Art/Helmets.md` | `Docs/Site/content/art/helmets.md` (Шлемы (справка)) |
| `Docs/06_Art/PlateHarness.md` | `Docs/Site/content/art/plate-harness.md` (Plate Harness) |
| `Docs/06_Art/BoneNest.md` | `Docs/Site/content/art/bone-nest.md` (Костяное гнездо) |
| `Docs/06_Art/VFX.md` | `Docs/Site/content/art/vfx.md` (VFX) |
| `Docs/06_Art/Tripo_Models.md` | `Docs/Site/content/art/tripo-models.md` (Модели из Tripo AI) |
| `Docs/07_Audio/Audio_Design.md` | `Docs/Site/content/ui/audio.md` (Звуковой дизайн) |
| `Docs/08_UI_UX/README.md` | `Docs/Site/content/ui/index.md` (UI / UX) |
| `Docs/08_UI_UX/HUD.md` | `Docs/Site/content/ui/hud.md` (HUD) |
| `Docs/08_UI_UX/Screens_And_Flows.md` | `Docs/Site/content/ui/screens.md` (Экраны и флоу) |
| `Docs/08_UI_UX/Accessibility.md` | `Docs/Site/content/ui/accessibility.md` (Доступность) |
| `Docs/09_Balance/README.md` | `Docs/Site/content/balance/index.md` (Баланс) |
| `Docs/09_Balance/Combat_Balance.md` | `Docs/Site/content/balance/combat.md` (Баланс боя) |
| `Docs/09_Balance/Economy_Balance.md` | `Docs/Site/content/balance/economy.md` (Баланс экономики) |
| `Docs/10_Analytics/Events.md` | `Docs/Site/content/balance/events.md` (События аналитики) |
| `Docs/10_Analytics/KPIs.md` | `Docs/Site/content/balance/kpis.md` (KPI) |
| `Docs/11_QA/Test_Strategy.md` | `Docs/Site/content/balance/qa.md` (Стратегия QA) |
| `Docs/11_QA/Regression_Checklist.md` | `Docs/Site/content/balance/regression.md` (Регрессионный чеклист) |
| `Docs/Tasks/Sleeping Tasks.md` | `Docs/Site/content/plan/sleeping-tasks.md` (Ночные задачи) |
| `Docs/Tasks/Daily Tasks.md` | `Docs/Site/content/plan/daily-tasks.md` (Задачи на день) |
| `Docs/12_Roadmap/Roadmap.md` | `Docs/Site/content/plan/roadmap.md` (Рабочий roadmap) |
| `Docs/12_Roadmap/README.md` | `Docs/Site/content/plan/phases.md` (Фазы и стадии) |
| `Docs/12_Roadmap/Closed_Beta.md` | `Docs/Site/content/plan/cbt.md` (Closed Beta Test) |
| `Docs/12_Roadmap/MVP.md` | `Docs/Site/content/plan/mvp.md` (MVP) |
| `Docs/12_Roadmap/Vertical_Slice.md` | `Docs/Site/content/plan/vertical-slice.md` (Vertical Slice) |
| `Docs/12_Roadmap/Backlog.md` | `Docs/Site/content/plan/backlog.md` (Backlog) |
| `Docs/12_Roadmap/Task_Catacomb_Rooms.md` | `Docs/Site/content/plan/catacomb-rooms.md` (Задача: комнаты катакомб) |
| `Docs/13_Decision_Log/Decision_Log.md` | `Docs/Site/content/decisions/log.md` (Decision Log) |
| `Docs/13_Decision_Log/Changelog.md` | `Docs/Site/content/decisions/changelog.md` (Changelog) |

Всего удалено: 72.

## Оставлены на месте

Сайт показывает и редактирует их по старым путям (manifest `kept`): на них ссылается код Unity или они лежат в папках инструментов.

- `Docs/03_World/Lore.md` → страница `world/lore`
- `Docs/06_Art/Free_PBR_Sources.md` → страница `art/pbr`
- `Docs/06_Art/Tripo_Batch_WellRest.md` → страница `art/tripo-wellrest`
- `Docs/LevelMockups/Atlas/tools/README.md` → страница `pipelines/atlas-readme`
- `Docs/Tasks/ArmingSword_Animations/Task.txt` → страница `plan/arming-task`
- `Docs/Tasks/ArmingSword_Animations/Task_Rework.txt` → страница `plan/arming-rework`

Не тронуты: HTML-инструменты и макеты (`LevelMockups/Atlas`, `02_Gameplay/HubMockup`, `03_World/IntroAnimatic`, `Tasks/UI_Screens`, `Tasks/*_Animations`), `References/`, `06_Art/Logo`, `06_Art/TripoRefs`, `07_Audio/*.csv`.

## Перегруппировка 2026-12-08

Правило: у факта одна страница-источник (Геймплей — правила, Каталоги — числа, Код — «как устроено», Пайплайны — «как сделать»). Удалённые страницы есть в истории git.

| Было | Стало |
|---|---|
| `overview/gdd`, `overview/core-loops` | слиты в `overview/vision` (Видение и циклы) |
| `overview/docs-readme` | удалена (устарела), карта разделов — `overview/home` |
| `gameplay/index`, `world/index`, `art/index`, `ui/index`, `tech/index` | удалены (списки ссылок, дублировали меню) |
| `world/poi` | строка Ствола Морнхейма — в `world/map`, шаблон удалён |
| `world/map` «Escape», «Floor Transitions», рой | `world/extraction` (Эвакуация: порталы и рой) |
| `multiplayer/index`, `multiplayer/fusion` | слиты в `multiplayer/matchmaking` (Матчмейкинг и сессии) |
| `multiplayer/networked` | требования — `multiplayer/security` (Сетевые правила и античит), фактическая authority — `code/network` |
| `tech/build-release` | `pipelines/release` (Версии и релиз) |
| `tech/anim-test-scene`, `tech/video-to-anim` | `pipelines/anim-test-scene`, `pipelines/video-to-anim` |
| `tech/performance` | `pipelines/testing#производительность` |
| `art/characters`, `art/vfx` | слиты в `art/direction` |
| `art/tripo-models` | `pipelines/art#tripo` |
| `ui/accessibility` | раздел в `ui/screens` |
| `balance/index`, `balance/events` | слиты в `balance/kpis` (KPI и аналитика) |
| `balance/economy` | слита в `gameplay/economy` |
| `balance/regression` | раздел в `balance/qa` |
| `plan/mvp`, `plan/vertical-slice` | разделы в `plan/phases` |
| `plan/arming-task`, `plan/arming-rework` | страниц нет, файлы `Docs/Tasks/ArmingSword_Animations/Task*.txt` открываются ссылкой из `pipelines/tools` |
