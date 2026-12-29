# Макеты → комнаты

Уровни делаются через HTML-макеты в `Docs/`, а не руками в Unity. Модули катакомб берутся из атласа `Docs/LevelMockups/Atlas`, хаб «Устье» из `Docs/02_Gameplay/HubMockup`. Макет — источник правды: Unity-билдеры собирают из него префабы, и ручные правки этих префабов перезаписываются.

## Атлас модулей катакомб

`Docs/LevelMockups/Atlas/index.html` (в вики — [Макеты → Модули катакомб](#/mockups/atlas)) — живой атлас всех модулей (комнат) и превью генератора подземелья. Хэши: `#room/<Name>`, `#dungeon/<seed>`, `#room/<Name>/shot/…` для headless-снимков. Правила кода комнат, roomkit, прыжки и высокие залы описаны в [Сборка макетов катакомб (README атласа)](#/pipelines/atlas-readme) (здесь не дублируются).

| Файл / папка | Что это |
|---|---|
| `data/<Room>.js`, `manifest.js` | Blockout комнаты (его читает Unity). `"edited":true` означает, что источник — макет: экспорт его пропускает, Apply Mockups строит из него префаб |
| `data/stages.js` | Стадии модулей (ручные данные): `work` = комнаты в Dungeon Test (`_testRooms`), `ready` = одобренные пользователем, остальное `draft` |
| `titles.js` | Ручные данные: русские названия и `story` всех модулей (не экспортируется) |
| `tools/rooms/<Room>.js` | Код комнаты: `build` (геометрия, пропсы, сундуки, свет). Комнаты без файла (Crypt, Ossuary, Labyrinth, WellRest, Chasm, AlchemyLab) живут только данными |
| `tools/build.js`, `roomkit.js` | Сборка комнаты и её API |
| `tools/validate.js` | Валидатор (первый фильтр): «марш упирается», «проход загорожен», хопы для прыжков |
| `tools/shot.js` | `node tools/shot.js <Room> out.png "cam=…;at=…"` — headless-снимок |
| `generator.js` | Порт `CatacombGenerator.Lay` + `System.Random`, совпадает с Unity на тестовых сидах |
| `notes.json` | Оценки и заметки пользователя к модулям. При сервере вики атлас читает и пишет их сюда (`/api/save`), без сервера — localStorage `atlas-notes` |

Правило по стадиям: `work` держать синхронно с `_testRooms`, переводить комнату в `ready` только после одобрения пользователя.

### Цикл правки модуля

```bash
# 1. правка кода комнаты
node Docs/LevelMockups/Atlas/tools/build.js <Room>     # только с аргументом: без него переписывается titles.js
node Docs/LevelMockups/Atlas/tools/shot.js <Room> out.png "cam=…;at=…"
```

2. Unity: `Tools/Game/Dungeon/Catacombs/Apply Mockups` (все комнаты с `"edited":true`) или `Apply Mockups Of Selected Rooms`. Через reflection: `CatacombRoomBuilder.ApplyMockups("Arena", "MinersRow")`. Конец ждать по `Mockups applied` в `Editor.log`.
3. Переоткрыть сцену (`EditorSceneManager.OpenScene`). Частичный apply оставляет её грязной, и тогда `BakeRooms` только пишет «Save the open scene before baking» и выходит.
4. `Tools/Game/Dungeon/Catacombs/Bake Room Lightmaps` или `BakeRooms(new[] { names })`. Конец по `Room lightmaps baked`.
5. `Check Rooms`: реальная проверка NavMesh.
6. Если нужен dedicated-путь, пересобрать сервер. Иначе Dungeon Test захостит сам.

Когда редактор закрыт, apply + bake + headless-прогон делаются тремя batch-mode вызовами `-executeMethod` чернового editor-класса (см. [Тестирование и запуск](#/pipelines/testing)).

### Слой деталей снят (2026-12-12)

Одевание модулей (декор атласа и `.catdetail` в игре) удалено целиком, мелкие пропсы блокаута тоже (кости, черепа, табуреты, брошенное оружие, знамёна). Модули — чистый блокаут с материалами блоков. Вид будет делаться заново по [Пайплайну уровня](#/pipelines/level-pipeline). `CatacombDetailBuilder` в Unity остался: без файлов деталей он только красит блоки по `m`; хаб пишет свой `Hub.catdetail` сам.

### Освещение (DD-027)

- В каждом модуле есть baked, switchable и тёмные места: `CatacombRoomLighting`, `CatacombLightBaker`, `RoomLightmapComponent`, `CatacombLampComponent`.
- Лампы комнаты меняются только через макет, потом Apply + Bake. Пересобранная комната до запекания светит обычными real-time лампами.
- Роли ламп в макете: `r.steady(() => …)` — запечены, `r.switched(() => …)` — гасятся F (поле `role`). Такая комната случайно не делится: лампы в игре те же, что на макете. Нужна хотя бы одна `switched`, иначе `Balance` поделит её сам.
- Порядок расстановки: ориентир комнаты → проёмы и марши → рабочие места (очаг, стол, алтарь) → гасимые акценты. Вторичные факелы слабее (`{ i: 4.5, r: 10 }`), непрямой свет даёт запекание (4 отскока), а не заполняющие лампы.
- `Balance` пропускает комнату, в которой уже есть маркеры `Trap Lamp *`. Чтобы заново поделить лампы в не-макетных комнатах, префаб восстанавливают из git.
- Light layers: baked-камень только на `BakedStone`. Real-time двойник baked-лампы только на `Default`. Любой другой свет должен быть `Everything`. Новый `AddComponent<Light>` → `DungeonLightLayers.Set`, новый префаб со светом → `Let Prefab Lights Reach Baked Stone`.
- Рантайм-лайтмапы требуют `LightmapSettings.lightmapsMode = NonDirectional`, иначе камень в ~1000 раз ярче.
- `m_LightmapStripping` = Custom в GraphicsSettings, иначе Automatic вырежет варианты лайтмап из билда.

### Правила геометрии (NavMesh, кит)

- Как билдер строит формы: возвышения — слоями ≤ 1,5 м (чтобы NavMesh не находил пол внутри); лестницы — видимые ступени + скрытый выпуклый пандус и заполнители под ним; ямы — пол режется прямоугольниками, стенки `Pit Wall` (на карте обводятся чернилами); вода — поверхность + мелкий триггер на слое Ignore Raycast; решётки — прутья через 0,25 м (тело не пролезает, свет и выстрелы проходят); пропсы — модели или блоки по размерам макета, верх непроходим для NavMesh (`Wall Prop …`).
- Агент NavMesh лезет на 0.75 м, а CharacterController шагает на 0.3 м. Уступы делать ≤ 0.25 м или ≥ 1 м, всё между ними — через `Stairs`.
- Коридор уже 1.6 м не получает полигонов. Проходы > 1.0 м, результат зависит от фазы вокселей (комната, повёрнутая в ячейке, может провалиться).
- Верх стены вровень с полом или подножием марша режет NavMesh. Внутренний дверной проём на y > 0 получает порог 0.15 м.
- Низкий проп во всю ширину яруса трибуны отрезает ярусы над ним. Рядом оставлять ≥ 1.6 м.
- Двери: одна створка, проём 1.1 × 2.4, `NavMeshModifier.ignoreFromBuild`. Агент 0.3 / voxel 0.15.
- Миникарта рисует `Wall*` как тушь и прячет `Ceiling*`. Называйте меши соответственно.
- Z-fighting внутри комнат убирает `Separate Coplanar Faces`, между комнатами его нет: модули разделяет зазор 1,8 м (DD-045).
- Вертикальный предел −10…24 (запекание останавливается на −11). Для высоких залов NavMesh-границы расширены до 46 м.
- Перед плотными пропсами считать треугольники на комнату (Storeroom когда-то весил 1.1M). Целевой бюджет из плана оптимизации FPS: ≤ 60k tris / ≤ 150 рендереров на комнату, с проверкой в Check Rooms.

### Слепые зоны JS-валидатора

Валидатор — только первый фильтр, окончательный ответ даёт `Check Rooms`. Валидатор не видит: прутья 0.12 м на чётных десятых координатах (проваливаются между ячейками растра), коридоры < 1.6 м и стены вровень с полом, лампы-жаровни (не считаются препятствием). Известные «ложные» FAIL Check Rooms: FourChambers и контейнеры ямы Arena (доступны только лифтом).

### Dungeon Test

`CatacombGenerator._testRooms` содержит **имена префабов** комнат. Они выкладываются рядами по `TestColumns = 3` к востоку от средней ячейки, следующий ряд севернее. Ключевая комната (`GreatHallShaft`, 1×2), если она есть в списке, встаёт в среднюю ячейку. Старт и ряд сундуков (`_testChests`, место ряда — `DungeonDirector._testChestRow` в координатах первой комнаты) есть только в первой комнате. Список задан и в коде, и в сериализованном поле `DungeonScene.unity`; имя без префаба в пуле просто пропускается. Сейчас (2026-12-29) их двенадцать, предел без Ствола — 12: Ствол в средней ячейке, к востоку от него ряды Колосс (старт), Зал колонн, Часовня; севернее Провал, Лабиринт, Колодец; ещё севернее Расселина, Алхимическая, Зиккурат; дальше Четыре палаты и Кузница. Мобы комнат в тесте появляются сами: все маркеры `monster` макета, кроме тех, что ближе 18 м к точкам старта (повороты комнат случайны, поэтому у стены стартовой комнаты может пропасть моб соседней).

### Работа со страницей

- `python` в PATH — заглушка Windows Store; Python запускается лаунчером `py`, инструменты атласа — на Node 24. Снимки делаются headless Edge (`msedge --headless=new --screenshot=… --virtual-time-budget=…`, для WebGL `--use-angle=swiftshader --enable-unsafe-swiftshader`). Ошибки страницы смотреть через `--enable-logging=stderr`.
- Заметки пользователя лежат в localStorage Brave (`atlas-notes`). Читать профиль можно только с явного разрешения. Кнопка «Скопировать правки» даёт текст для чата.
- Ревью-листы: снимать по 3 комнаты за раз (больше параллельно → пустые кадры).
- Правка roomkit может перенумеровать id `Wa*` в других комнатах (заметки пользователя привязаны к id). После неё пересобрать все комнаты и убедиться, что `git status` показывает только нужную.
- Для параллельной работы агентов: каждый правит только свой `rooms/<Room>.js` и запускает `build.js <Room>`.

## Хаб: макет → hub.json → HubScene

```
Docs/02_Gameplay/HubMockup/index.html       (дизайн-страница «Копёр Ствола»: данные hub.js, движок engine.js)
  └─ node Docs/02_Gameplay/HubMockup/tools/export.js     (headless Edge, хэш #export&check; падает, если проверка раскладки не прошла)
       → HubMockup/export/hub.json                       (координаты Unity, z = −plan z)
       → HubMockup/export/live.json.gz                   (слой «Оживление», хэш #exportlive)
       → Assets/Game/Meshes/Dungeon/Detail/Hub.catdetail (look-слой; сейчас пустой)
  └─ Tools/Game/Dungeon/Hub/Apply Mockup     (HubBlockoutBuilder → Prefabs/Dungeon/Hub/HubBlockout.prefab, ПЕРЕЗАПИСЬ)
  └─ Tools/Game/Dungeon/Hub/Apply Life       (HubLifeBuilder → HubBlockout/Life; Apply Mockup зовёт его сам)
  └─ Tools/Game/Dungeon/Build Hub Scene      (HubSceneBuilder, берёт префаб как есть)
```

- `Hub/Rebuild Hub From Mockup` делает всё сразу (контент + префаб + сцены). После него активна CharacterSelect.
- Пользователь будет менять примитивы на модели прямо в префабе. Поэтому Apply Mockup поверх ручных правок без вопроса не запускать.
- Каждый mesh и свет страницы помечен `TAG` = ID элемента. Станция — это её модель: пропсы станции тегаются её ID (`A3`, `B2`, `M1`…), `HubBlockoutBuilder.s_stations` перечисляет теги. Новый проп станции без своего `TAG` даёт ошибку билдера.
- Структура префаба: `Geometry/<ID>`, `Markers/…`, `Stations/<ID>`, `Spawns/Home|Anchor|Infirmary|Gate`, `Dummies/E2|E3`, `FencingHall`, `Mirror` (место зеркала `F5`), `Detail`, `Life`.
- Слой «Оживление»: `Apply Life` заново строит только `Life` и фигуры `M2`–`M5` под станциями, остальной префаб не трогает; детали блокаута из списка `drop` и огни блокаута удаляет. Узел, который движется, в `live.js` назван через `named(id, …)`, по имени его находит `HubLifeBuilder.Animate`. Движение — компоненты `Scripts/Dungeon/View/Hub`, огонь, пыль и лучи — шейдер `Game/HubLife`.
- Раскладка задаётся в `hub.js`: комнаты на гранях восьмигранника (`side(id, имя, угол, ширина, глубина, высота)`), проёмы `doors`, окна-прилавки `wins` (с ID станции), станции `st`, точки появления `spawns`, реквизит `props`. Флаги меша для выгрузки (`engine.js`): `nc` — без коллизии, `inv` — лицом внутрь (пол, свод, стенки провала), `skip` — только для страницы.
- Материалы: имена `stone`, `ceil`, `flag`, `rock`, `wood` билдер заменяет поверхностями кита (`HubBlockoutBuilder.s_surfaces`), остальное красится ровным цветом. Огни: `i` в единицах макета (1 = настенный факел), `f` — мерцает.
- Правка геометрии: export → Apply Mockup → Build Hub Scene. Правка UI/логики: только Build Hub Scene.
- Проверки страницы: `index.html#check` пишет в заголовок вкладки итог (станции достижимы от `G2`, точки появления свободны, выхода за контур нет, ID не повторяются, длины маршрутов). Снимки: `node tools/shot.js out.png x,z,yaw,pitch` — прогулка, `node tools/shot.js out.png cut` — разрез с метками; профиль Edge скрипты удаляют сами.
- С закрытым редактором: два batch-прогона `-quit` (`…HubBlockoutBuilder.Build`, затем `…DungeonBuildMenu.BuildHubScene`). Коммитить только `HubBlockout.asset`, `HubLife.asset`, `HubBlockout.prefab`, `HubScene.unity`.

## Другие HTML-страницы

UI-экраны, аниматик интро, ревью-страницы анимаций, страница `tools/RoomLayouts` — в списке [Инструменты и макеты](#/pipelines/tools).

**Источники:** `Docs/LevelMockups/Atlas/` (структура), `Assets/Game/Scripts/Editor/Dungeon/CatacombRoomBuilder.*.cs`, `CatacombLightBaker.cs`, `DungeonBuildMenu.cs`, `HubBlockoutBuilder.cs`, `Assets/Game/Scripts/Dungeon/System/CatacombGenerator.cs`; memory: `mockup-atlas.md`, `detail-in-game.md`, `room-lighting.md`, `level-design-rules.md`, `great-hall-shaft-task.md`, `hub-mockup.md`, `hub-in-game.md`, `ui-screens-page.md`.
