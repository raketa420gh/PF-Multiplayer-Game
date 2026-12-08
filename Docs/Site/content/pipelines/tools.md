# Инструменты и макеты

HTML-инструменты и данные, которые лежат в `Docs/` на своих местах: их читает код Unity (`CatacombRoomBuilder`, `CatacombDetailBuilder`, `HubBlockoutBuilder`) или они самостоятельные страницы. Ссылки открываются в новой вкладке; при запуске через `start.bat` сервер отдаёт всю папку `Docs/`.

## Уровни и хаб

| Инструмент | Что это | Кто читает |
|---|---|---|
| [Атлас макетов катакомб](../LevelMockups/Atlas/index.html) | Модули комнат 7×7, превью подземелья, look-слой, стадии draft/work/ready. Сборка — [README атласа](#/pipelines/atlas-readme) | `CatacombRoomBuilder.Mockups` (`Docs/LevelMockups/Atlas/data`), `CatacombDetailBuilder` (`data/detail`) |
| [Макет хаба «Устье»](../02_Gameplay/HubMockup/index.html) | Раскладка хаба, станции, look-слой (`look.js`, `scenes.js`); экспорт `export/hub.json` | `HubBlockoutBuilder` (`export/hub.json`), `CatacombDetailBuilder` (`look.js`) |

## Интерфейс

| Инструмент | Что это |
|---|---|
| [UI-экраны](../Tasks/UI_Screens/index.html) | Все экраны билдера по ID (C/H/D/O/X), проверка `#shot=ID` |

Отдельных HTML-страниц классов (`Docs/02_Gameplay/ClassPages`) больше нет: с 2026-12-08 классы с иконками, гексаграммой и открытием по уровням — страницы сайта, см. [Классы, перки и скиллы](#/catalog/classes).

## Кино и анимации

| Инструмент | Что это |
|---|---|
| [Аниматик «Договор»](../03_World/IntroAnimatic/index.html) | HTML-аниматик вступительного ролика, сценарий — [Вступительный ролик](#/world/intro) |
| [Arming Sword — макет атак](../Tasks/ArmingSword_Animations/mockup/index.html) | 3D-макет атак по футажу; кадры — `Tasks/ArmingSword_Animations/arming_sword_refs`; задачи — [Задача: Arming Sword](#/plan/arming-task), [переделка](#/plan/arming-rework) |
| [Club — макет атак](../Tasks/Club_Animations/mockup/index.html) | Макет атак дубины; кадры — `Tasks/Club_Animations/club_refs` |
| [Zweihander — макет атак](../Tasks/Zweihander_Animations/mockup/index.html) | Макет атак цвайхендера; кадры — `Tasks/Zweihander_Animations/zweihander_refs` |
| [Bone Spider — анимации](../Tasks/BoneSpider_Animations/index.html) | Раскадровки (strips) анимаций костяного паука |

## Арт и референсы

| Папка | Что там |
|---|---|
| [Логотип](../06_Art/Logo/marrowdeep_logo.png) | `06_Art/Logo/marrowdeep_logo.png` |
| `Docs/06_Art/TripoRefs/` | Референсы для генерации моделей в Tripo, см. [Модели из Tripo AI](#/art/tripo-models) |
| `Docs/References/DarkAndDarker/` | Скриншоты Dark and Darker (лобби, меню, блок, перки) |
| `Docs/References/DungeonRooms/` | Референсы комнат подземелья |
| `Docs/References/3D Objects Refs/` | Ракурсы пропсов (b/f/l) для моделирования |
| [AbilitySoundSources.csv](../07_Audio/AbilitySoundSources.csv), [ItemSoundSources.csv](../07_Audio/ItemSoundSources.csv) | Учёт CC0-исходников звуков: файл, ссылка, автор, лицензия (OpenGameArt) |
