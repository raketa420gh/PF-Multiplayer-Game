# Инструменты и макеты

HTML-инструменты и данные, которые лежат в `Docs/` на своих местах: их читает код Unity (`CatacombRoomBuilder`, `CatacombDetailBuilder`, `HubBlockoutBuilder`) или они самостоятельные страницы. Ссылки открываются в новой вкладке; при запуске через `start.bat` сервер отдаёт всю папку `Docs/`.

## Уровни и хаб

| Инструмент | Что это | Кто читает |
|---|---|---|
| [Атлас макетов катакомб](../LevelMockups/Atlas/index.html), в вики [Модули катакомб](#/mockups/atlas) | Модули комнат 7×7, превью подземелья, стадии draft/work/ready. Данные `data/`, код комнат `tools/rooms/`; `index.html#room/<Name>`, `node tools/build.js <Room>`, `node tools/shot.js …`. Сборка — [README атласа](#/pipelines/atlas-readme), цикл правки — [Макеты → комнаты](#/pipelines/mockups) | `CatacombRoomBuilder.Mockups` (`Docs/LevelMockups/Atlas/data`), `CatacombDetailBuilder` (`data/detail`) |
| `tools/RoomLayouts/index.html` (корень репозитория, сайт её не отдаёт) | Страница «Катакомбы — макеты комнат», отдельно от атласа | — |
| [Макет хаба «Устье»](../02_Gameplay/HubMockup/index.html), в вики [Хаб «Копёр Ствола»](#/mockups/hub) | Закрытый хаб «Копёр Ствола» (итерация 7): план с ID, 3D-разрез, прогулка, маршруты. Данные `hub.js`, движок `engine.js`; `#m=walk&at=x,z,yaw,pitch&full`, `#check`; экспорт `node tools/export.js` → `export/hub.json`, снимки `node tools/shot.js` | `HubBlockoutBuilder` (`export/hub.json`) |
| [Гексаграмма атрибутов](../02_Gameplay/Attributes/index.html), в вики [Атрибуты](#/gameplay/attributes) | Шесть атрибутов на углах, рёберные статы на сторонах, пороги 25; пресеты классов, ползунки и перетаскивание точек, наведение — что от чего зависит и формула, кривая `k(V)`. `#c=knave`, `#a=12,12,5,3,10,8` | — |
| [Древо класса](../02_Gameplay/ClassTree/index.html), в вики [Древо класса](#/gameplay/class-trees) | Макет экрана прокачки для четырёх классов CBT: узлы владения оружием, перки, навыки и заклинания на одном дереве, уровень и очки, карточки узлов; колесо — масштаб к курсору, перетаскивание — сдвиг, двойной клик — сброс. Данные `trees.js`; `#c=archivist&lvl=50&walk=0,3`, `&step=2`, `&nonames` | — |
| [Метрики объектов](../02_Gameplay/ObjectMetrics/index.html), в вики [Метрики объектов](#/mockups/metrics) | Ключевые объекты игры в одной 3D-сцене: размеры, коллайдеры, сравнение с игроком, анализ. Данные `data/*.js` выгружает меню Unity `Docs/Export Object Metrics`, оценки — `notes.js` | — |
| [Анимации скелетов](../Tasks/SkeletonAnimations/index.html), в вики [Анимации скелетов (CC0)](#/mockups/skeleton-animations) | Каталог готовых клипов CC0 на нашей модели скелета, выбор «Беру / Убрать» пишется в `picks.json` | — |
| [Хаб без неба — варианты](../Tasks/HubIndoor/index.html) | Архив выбора: четыре концепта закрытого хаба (застава, грот, палаты замка, копёр Ствола), выбран четвёртый (DD-040). План с ID станций, 3D-разрез и прогулка, сравнение маршрутов. Данные `variants.js`, движок `engine.js`; `#v=1…4&m=cut|walk&at=x,z,yaw,pitch`, `#check` пишет итог проверки достижимости в заголовок | — |

## Интерфейс

| Инструмент | Что это |
|---|---|
| [UI-экраны](../Tasks/UI_Screens/index.html) | HTML-порт всех экранов `DungeonUiBuilder` (1920×1080) по ID C/H/D/O/X (`engine.js`, `screens.js`, `data.js`, `sprites.js`); `#shot=<ID>` показывает один экран. Unity страницу не читает — синхронизируется вручную |

Отдельных HTML-страниц классов (`Docs/02_Gameplay/ClassPages`) больше нет: с 2026-12-08 классы с иконками, гексаграммой и открытием по уровням — страницы сайта, см. [Классы, перки и скиллы](#/catalog/classes).

## Кино и анимации

| Инструмент | Что это |
|---|---|
| [Аниматик «Договор»](../03_World/IntroAnimatic/index.html) | HTML-аниматик вступительного ролика (`shots.js`, `sets.js`, `data/`, `tools/build.js`), сценарий — [Вступительный ролик](#/world/intro) |
| [Arming Sword — макет атак](../Tasks/ArmingSword_Animations/mockup/index.html) | 3D-макет атак по футажу; кадры — `Tasks/ArmingSword_Animations/arming_sword_refs`; задачи — [Task.txt](../Tasks/ArmingSword_Animations/Task.txt), [Task_Rework.txt](../Tasks/ArmingSword_Animations/Task_Rework.txt) |
| [Club — макет атак](../Tasks/Club_Animations/mockup/index.html) | Макет атак дубины; кадры — `Tasks/Club_Animations/club_refs` |
| [Zweihander — макет атак](../Tasks/Zweihander_Animations/mockup/index.html) | Макет атак цвайхендера; кадры — `Tasks/Zweihander_Animations/zweihander_refs` |
| [Bone Spider — анимации](../Tasks/BoneSpider_Animations/index.html) | Раскадровки (strips) анимаций костяного паука |
| [Оружие и анимации — сверка с референсом](../Tasks/WeaponAnimations/index.html) | Плеер «референс DaD / наш персонаж» с трёх камер, «до / после», покадрово; разметка и инструменты съёма — `Tasks/WeaponAnimations/tools`; задача — [Оружие и анимации: с нуля по видео](#/pipelines/weapon-animations) |

## Арт и референсы

| Папка | Что там |
|---|---|
| [Логотип](../06_Art/Logo/marrowdeep_logo.png) | `06_Art/Logo/marrowdeep_logo.png` |
| `Docs/06_Art/TripoRefs/` | Референсы для генерации моделей в Tripo, см. [3D и арт → Tripo](#/pipelines/art#tripo) |
| `Docs/References/DarkAndDarker/` | Скриншоты Dark and Darker (лобби, меню, блок, перки) |
| `Docs/References/DungeonRooms/`, `catacomb-room-choice.json` | Референсы комнат подземелья и выбор комнат |
| `Docs/References/3D Objects Refs/` | Ракурсы пропсов (front / left / back) для Tripo |
| [AbilitySoundSources.csv](../07_Audio/AbilitySoundSources.csv), [ItemSoundSources.csv](../07_Audio/ItemSoundSources.csv) | Учёт CC0-исходников звуков: файл, ссылка, автор, лицензия (OpenGameArt) |
