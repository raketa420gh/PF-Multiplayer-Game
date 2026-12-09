# 3D и арт

Модели делаются в Tripo (вручную, через студию), иконки и референс-виды генерируются локально в ComfyUI, локомоция берётся из Mixamo/UAL, текстуры — CC0 PBR. Арт-дирекция и спецификации — раздел «Арт» ([Арт-дирекшн](#/art/direction)). Здесь только пайплайн.

## Tripo

**Поток:**

1. **Список** — агент пишет батч: имя ассета (PascalName), английский промпт, режим (text / image), текстура, риг, целевой размер, место назначения.
2. **Генерация** — пользователь запускает задания в веб-студии Tripo на кредиты подписки и выбирает удачный вариант.
3. **Перенос** — `Tools > Tripo3D Bridge` → `Start Server`, из студии отправить в Unity. Мост кладёт модель в `Assets/TripoModels/<имя>/` (`<имя>.fbx`, текстуры в `<имя>.fbm/`, материал в `Materials/`). Папка в git не идёт.
4. **Приём** — см. ниже.

Пачки-примеры: [Tripo-пачка WellRest](#/art/tripo-wellrest) (полный набор одного модуля катакомб), [Plate Harness](#/art/plate-harness) (латный доспех: картинки ChatGPT → Multiview).

- API (platform.tripo3d.ai) не используется: ключ в MCP for Unity валиден, но баланс API отдельный от подписки и пустой (`403 code 2010`, проверено 2026-11-05). `generate_model` не вызывать, пока пользователь не скажет, что баланс пополнен.
- **Шаблон промпта:** `<предмет>, <материал и состояние>, dark fantasy medieval, game asset, realistic PBR, clean quad topology, low poly, single object, neutral pose, no base, no background`. Хвост пользователя: realistic dungeon game asset + 3 orthographic views front/left/back. Персонажи и мобы — `T-pose` или `A-pose`, без оружия в руках (оружие — отдельные модели на риге). Предметы — один объект без подставки, лицевая сторона вперёд. Стиль — реалистичный, приглушённый, потёртый, как у остального окружения.
- **Image → Multiview:** для деталей, где важна форма с разных сторон, сначала 3 картинки в ChatGPT Image (front / left / back, в одном чате, «the exact same … from the previous image»), потом Multiview в Tripo. Референс-виды лежат в `Docs/References/3D Objects Refs/` и `Docs/06_Art/TripoRefs/`.
- Имя задачи в Tripo = PascalName из таблицы, тогда папка моста сразу получает финальное имя.
- Стены, пол и потолок остаются блоками кита с тайловым PBR. Паутина, кровь и трещины — декали, а не Tripo.

**Приём (intake) делает агент, без скрипта.** В любой 3D-задаче проверить `Assets/TripoModels` и другие неразложенные 3D-файлы, перенести их **через AssetDatabase** (через Unity MCP, не через shell) в `Assets/Game/Models/<Monsters|Environment|Items|Weapons|Armor>/<PascalName>/` (части доспеха: `Armor/<Set>/<Part>/`), переименовать и проверить габариты, треугольники, риг, текстуры:

```
Assets/Game/Models/<Category>/<Name>/<Name>.fbx
Assets/Game/Models/<Category>/<Name>/Textures/<Name>_Color|Normal|MetallicSmoothness
```

Имена — осмысленный английский (`золотой_кубок` → `GoldenGoblet`, не транслит). `Assets/SpecialFolder` только для референсов.

- Текстуры: `<Name>_Color.jpg`, `_Normal.png`, `_MetallicSmoothness.png` (металл в R, гладкость в A).
- Материал URP Lit собирает билдер (`DungeonSkeletonBuilder.TripoMaterial`), импортёр — `materialImportMode = None`.
- Масштаб: Tripo отдаёт модель высотой около 1 м — `globalScale` в импортёре под реальный размер.
- Риг Tripo — Generic: для гуманоидов импортёр переводится в `Human` (`DungeonSkeletonBuilder.Import`), тело надевается на риг бойца через `Retarget`.
- Одежда из ткани (рубаха, штаны, обувь, наручи) сначала сажается на тело игрока в Blender: [Подгонка одежды в Blender](#/pipelines/clothes-fit).

**Куда дальше:**

| Тип | Билдер | Результат |
|---|---|---|
| Пропсы окружения | строка в `TripoPropBuilder.s_specs` (размер по большей стороне, доп. поворот, mount Floor/Wall/Ceiling, solid) → `Tools/Game/Art/Build Tripo Props` | `Prefabs/Dungeon/Tripo/<Name>.prefab`, расстановка: `CatacombRoomBuilder.Dressing.cs` (`s_dressings`, Dress Rooms) |
| Оружие | `BattleWeaponPrefabBuilder.BuildTripo(name, model, turn, scale, pivot, target)` | префаб оружия. Pivot привязывается к кадру старого меша (гарда, кончик), чтобы анимации остались валидными |
| Шлемы и жёсткие части | `DungeonContentBuilder.s_helmets` (дефолт первой сборки), подгонка в AnimationEditor → Equipment Fit, Save в корень префаба | `Prefabs/Dungeon/Armor/Armor_<Visual>.prefab` |
| Монстры | Tripo-тело → `Models/Monsters/<Name>`, гуманоид через `DungeonSkeletonBuilder.Attach`, статичный меш ригуется кодом (`DungeonSpiderBuilder`) | см. [Контент подземелья](#/pipelines/dungeon-content) |
| Тело игрока | Tripo + AccuRig `Models/Characters/Player/Player.fbx` (`CC_Base_` скелет) | `Tools/Game/Battle/Build Character` |

**Подводные камни Tripo:**

- Корень FBX несёт свой поворот: композировать, не перезаписывать.
- Мост кладёт файлы в нижнем регистре (`_metallic.JPEG`, `_metallic_Smoothness.png`), иногда только Metallic/Roughness. MetallicSmoothness тогда собирается вручную.
- «Лежащие» объекты часто приходят стоя. Настенные куски повёрнуты спиной к +Z.
- Меши — полые оболочки (сундук не разрезать на корпус + крышку), в 2–7 раз больше лимита полигонов. Просили 4–6k, получили 8–12k.
- Импорт нормализован к ~1 м по +Y, лицом к +Z. Пороги в source-space (например `BootTop`) масштабировать.
- Меши регионов > 65535 вершин требуют UInt32 индексов.
- Проверять FBX новых паков на встроенные камеры и свет (из-за `ChestTomb.fbx` в сцене оказалось 27 лишних камер и FPS обвалился). Билдеры ставят `importCameras/importLights = false`.
- `AssetDatabase.MoveAsset` больших папок может показать модалку «Moving file failed» (файлы заняты клонами ParrelSync или Explorer). Сначала закрыть клоны. Запасной вариант: shell `mv` папки + `.meta`, GUID сохраняются.
- Паки, брошенные в `Content Packs`, иногда приходят в `Assets/Game/Models` одними `.meta`. Файлы докопировать.

**Модели в проекте:**

| Модель | Где лежит | Где используется |
|---|---|---|
| Skeleton | `Models/Monsters/Skeleton` | тело всех скелетов (`DungeonSkeletonBuilder.Attach`) |
| FlyingSkull | `Models/Monsters/FlyingSkull` | летающий череп |
| BoneSpider | `Models/Monsters/BoneSpider` | костяной паук, риг в коде (`DungeonSpiderBuilder`) |
| TerracottaPot | `Models/Environment/TerracottaPot` | паучий горшок (`DungeonContentBuilder.SpiderPotModel`) |
| Пропсы окружения | `Models/Environment/{Catacomb,Lights,Containers,Debris}` | `TripoPropBuilder.s_specs` → `Prefabs/Dungeon/Tripo`, список — [Tripo-пачка WellRest](#/art/tripo-wellrest) |
| PlateHarness | `Models/Armor/PlateHarness` | латный доспех; предмет удалён из игры 2026-12-06, модель не используется — [Plate Harness](#/art/plate-harness) |
| Pauper | `Models/Armor/Pauper` (`PauperSet.fbx` — посаженный комплект из Blender, `Source/` — исходники Tripo, `Textures/`) | комплект «Голытьба»: рубаха, портки, наручи, лапти — [Подгонка одежды в Blender](#/pipelines/clothes-fit) |
| TerracottaVase, GoldenGoblet, SilverGoblet | `Models/Environment/TerracottaVase`, `Models/Items/<Name>` | пока не подключены |

## Локальная генерация изображений (ComfyUI)

- ComfyUI portable `D:\AI\ComfyUI_windows_portable`, модель `DreamShaperXL_Turbo_v2_1.safetensors`. Выбрана вместо fal.ai (бесплатно).
- GTX 1660 SUPER: fp16 в 8 раз медленнее fp32 и даёт чёрные (NaN) картинки. Рабочий запуск:

```bat
python_embeded\python.exe -s ComfyUI\main.py --windows-standalone-build --force-fp32 --fp16-unet --fp16-text-enc --fp32-vae --disable-auto-launch --disable-smart-memory
```

  ~35 с на 1024² при 7–8 шагах (`dpmpp_2m_sde` karras, cfg 2). С `--disable-smart-memory` ~50 с, зато Claude Code не убивает процесс при нехватке RAM на 16 ГБ.
- **Иконки:** `D:\AI\icons\gen_icons.py icons.json <out> [names] [--force]` (python_embeded ComfyUI, сервер на :8188, вывод 512²). Выход для игры: `Assets/Game/Textures/Icons/Painted/<SanitizedName>.png` (подклассы `Subclass_<Name>`). Билдер иконок способностей предпочитает их процедурным.
- Правила промпта: субъект первым с весом, `style` школы (фиксированная палитра), «medieval dark fantasy dungeon setting», NEG modern/soldier/gun/pen и анатомический NEG-список, пост-обработка `circle()`. Слово «circle» в промпте рисует буквальное кольцо. Руки и фигуры Turbo портит: переписывать арт на предметы или латные перчатки.
- **Референс-виды для Tripo:** текстом Turbo не знает нишевые доспехи. Рабочий рецепт — img2img с фото пользователя (объект ~80% белого холста 1024², denoise 0.45, cfg 2.5), сбоку — коллаж из фото при denoise 0.5. Вывод: `Docs/06_Art/TripoRefs/<Name>_front|left|back|sheet.png`.

## Mixamo → ноги игрока

Пользователь скачивает тейк Mixamo «without skin» для своего персонажа (префикс `mixamorig1:`) вне репо. Он кладётся в `Assets/Game/Models/Animations/Mixamo/<Take>.fbx` и записывается в legs-клип игрока (`Run.anim`). Sprint/Walk пока из UAL.

- Обработка: `BattleCharacterBuilder.SetupModel(path, true, "", clipName)` + `SetMixamoRestPose`. Rest-поза файла — это кадр 0 тейка, а не T-поза. Нужна точная T-поза рига (кости вдоль локальной Y). Avatar смотрит в +Z, модель с `bakeAxisConversion` — в −Z: бёдрам T-позы `Euler(0,180,0)`, клипу `rotationOffset = 180`.
- `pace:` = скорость земли, под которую авторен тейк (скорость опорной стопы под бёдрами; для бега 2.3 м/с). Шаг `RecordLegs` (2 × z-размах стопы) занижает бег с фазой полёта.
- Опускание бёдер мерить по самому тейку (`RunDrop` 0.06 = минус среднее `SampleLegs(...).Hips.y`), а не брать число от UAL.
- Перезапись одного клипа без ребилда описана в [Сборка и пересборка](#/pipelines/build). Ground truth — временная Generic-копия FBX с `bakeAxisConversion`. После сравнения копию удалить.
- Проверять положение колена вбок, а не только угол и стопы (так пропустили разлёт колена).

## Текстуры (PBR)

- Источники, лицензии, подготовка карт под URP Lit и таблица используемых материалов: [Бесплатные PBR-текстуры](#/art/pbr) (Poly Haven, ambientCG, cgbookcase…).
- Poly Haven: из пакета нужны только `diff`, `nor_gl`, `arm` (имена файлов — там же). `.blend/.gltf/EXR` в Assets не класть. Пользователь качает 4K-паки в `Textures/PolyHaven`, лишнее оттуда выносится.
- Кладка катакомб: шейдер `Game/WorldStone` (мировая проекция, Tiling = 1 / размер тайла в м), чтобы ряды шли ровно через блоки и ступени. Это жёсткое требование пользователя. Меню `Apply Stone Surfaces`.
- Kit-материалы с vertex-тинтом требуют `Particles/Lit`.
- Editor-рендеры (иконки, миникарта): `ShaderUtil.allowAsyncCompilation = false`, иначе объекты рендерятся пустыми. Первый `DungeonIconBuilder.Render` в сессии пустой, поэтому он рендерит дважды.

**Источники:** memory: `tripo-workflow.md`, `local-image-gen.md`, `mixamo-locomotion-import.md`, `battle-asset-pipeline.md`, `level-design-rules.md`, `detail-in-game.md`, `unity-mcp-quirks.md`, `editor-rendering-quirks.md`, `spider-nest-task.md`, `class-system.md`; [Бесплатные PBR-текстуры](#/art/pbr); бывшая страница «Модели из Tripo AI» слита сюда.
