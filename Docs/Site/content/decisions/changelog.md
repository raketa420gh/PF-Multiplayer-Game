# Changelog

## 2026-12-30
- **Выбранные анимации скелетов — в игре**: 20 клипов CC0 у мечника, щитового, лучника, арбалетчика и мага. Пока моб не видит игрока, он стоит и бродит по-зомбячьи, в бою берёт боевую стойку. Щитовой бьёт теми же ударами, что мечник, скорость атак 0,65 → 0,85; мечник больше не хромает. Четыре двуручных клипа отложены до тяжёлого моба. Подробно — [Анимации скелетов (CC0)](#/mockups/skeleton-animations).
- **Исправленный риг перенесён в игровую модель скелета** (Swordsman, Archer, Crossbowman, Warrior): пятки стоят на полу (висели в 10 см), таз, рёбра и ладони не гнутся, пальцы сгибаются на костяшках. Масштаб модели 1,75 → 1,83, рост прежний. Хромая нога Мечника учитывает носок и не уходит под пол. Skeleton Mage не тронут.
- **Риг кистей и пальцев скелета в каталоге исправлен**: суставы на костяшках, жёсткая ладонь, поворот кисти делит предплечье; в просмотре есть «Кисть крупно». Модель в игре пока прежняя. Подробно — [Анимации скелетов (CC0)](#/mockups/skeleton-animations).
- **Риг скелета в каталоге анимаций исправлен**: ровные стопы, жёсткие таз и рёбра, верные суставы бёдер; добавлена сверка с оригиналом на родной болванке. Модель в игре пока прежняя. Подробно — [Анимации скелетов (CC0)](#/mockups/skeleton-animations).
- **Каталог анимаций для скелетов**: 169 готовых клипов CC0 на нашей модели, с выбором «Беру / Убрать». В игре пока прежние анимации. Подробно — [Анимации скелетов (CC0)](#/mockups/skeleton-animations).
- **Боевой посох и алебарда — правки**: у посоха руки не скользят во время удара, древко подаётся сквозь них один раз на замахе, как в DaD. Алебарда укорочена с 2,5 до 1,87 м (к копью — как в DaD), досягаемость 2,85 → 2,22 м, рывок между ударами серии убран. Подробно — [Анимации оружия](#/pipelines/weapon-animations).
- **Копьё, вилы и фальшион утверждены** пользователем после правок 2026-12-29. Подробно — [Оружие](#/catalog/weapons).

## 2026-12-29
- **Копьё, вилы, фальшион — правки по ударам**: копьё и вилы ставят блок только после того, как удар или рипост доигран; у фальшиона убран рывок между ударами серии, удары хлёстче на той же траектории, в блоке рука вытянута вперёд. Подробно — [Анимации оружия](#/pipelines/weapon-animations).
- **Dungeon Test: двенадцать модулей вместо четырёх**. К Колоссу, Зиккурату, Четырём палатам и Кузнице добавлены модули с оценкой «Готов»: Зал колонн, Часовня, Провал, Лабиринт, Колодец, Расселина, Алхимическая и Ствол Морнхейма. Старт по-прежнему в Колоссе.
- **Зал колонн на готовых моделях**: столбы, обломки и упавшие стволы — модель StonePillar, завалы — универсальный камень; ламп 22 вместо 2. Подробно — [Окружение](#/art/environment).
- **Коридоры маятников и Галерея шипов — новая концепция, Караульная перестроена**: открытый зал с мостами над крестовой пропастью; неф с полом из шипов, балконами и запасом под ним; двор 16 м с башней в три яруса и разными постройками вокруг. Собраны, в Dungeon Test их нет. Подробно — [Атлас](#/mockups/atlas).
- **Блоки и рипост как в Dark and Darker**: заработал блок у Zweihander, Club, Flanged Mace, War Maul, Spear, Falchion, Halberd и Pitchfork (их хитбоксы не помещались в лимит Fusion). Блок действует с начала подъёма и без угла, отбитый атакующий открыт 1,27 с, ход в блоке и множители рипоста взяты из ассетов DaD. Подробно — [Баланс боя](#/balance/combat).
- **Ударные стойки в фехтовальном зале**: две стойки с рычагами — удар сверху вниз (Zweihander) и сбоку (Arming Sword) через 3 с после рычага, чтобы проверять блоки и рипосты. Подробно — [Hub](#/gameplay/hub).
- **Одежда для всех классов**: двенадцать комплектов (по два на класс, 60 вещей), пять плащей и девять колец — свои модели с PBR-картами, иконки, цитаты, лут и товар оружейника. Подробно — [Комплекты классов](#/catalog/outfits).
- **Шкала редкости DD-042 в коде**: у новой одежды родной атрибут 1 / 1 / 2 / 3 / 3, аффиксов 0 / 1 / 1 / 2 / 3 у всего оружия и брони (было до 5).
- **Копьё и вилы утверждены** пользователем. Блок копья — как у вил, кулаки плотно обхватывают древко. Подробно — [Оружие](#/catalog/weapons).

## 2026-12-28
- **Хаб, итерация 8 — в игре**: над залом барабан с окнами до 24 м, колесо поднято к нему; арки, столбы и карнизы — в стиле C; дом игрока стоит в глубине жилого ряда с соседями; Весовщик и книга спусков — на оси ворот; ступени вокруг Ствола и у очага; знаки, знамёна и балки больше не пересекаются с камнем. Подробно — [Hub](#/gameplay/hub).
- **Копьё и вилы держатся одинаково**: копьё укорочено с 2,35 до 1,76 м (как вилы), досягаемость 2,77 → 2,18 м; стойка общая — левая рука от вил, правая от копья.
- **Quarterstaff в игре**: боевой посох 1,83 м в двух руках — четыре быстрых удара то передним, то задним концом и рипост с видео, блок наискось, своя модель, предмет 1×5 у оружейницы за 15 и в сундуках. Берёт Archivist с новым узлом Battle Staff. Подробно — [Оружие](#/catalog/weapons).
- **Pitchfork в игре**: вилы 1,76 м в двух руках — два первых укола копья, рипост уколом из блока, своя модель с PBR-текстурами, свой набор звуков, предмет 1×5 у оружейницы за 20 и в сундуках. Берут Mercenary и Confessor с 1 уровня, Huntsman — с узлом Spears and Forks. Подробно — [Оружие](#/catalog/weapons).

## 2026-12-26
- **Свет четырёх комнат Dungeon Test расставлен вручную**: роль каждой лампы (запечена / гасится F) задана в макете, случайного деления и пропавших ламп в них больше нет. Лампы в игре: Колосс 26 → 40, Зиккурат 7 → 25, Четыре палаты 6 → 24, Кузница 6 → 25 (из них гасятся 9 / 5 / 6 / 5). Почти чёрного в кадре: 31 → 24 %, 77 → 42 %, 72 → 29 %, 76 → 20 %. В очагах горит огонь, жаровни больше не утоплены в пол на 0,7 м (в этих комнатах), выключаемая жаровня светит как запечённая. Запекание — 4 отскока вместо 2. Все 70 точечных ламп комнат стоят ~1,3 мс GPU (2560 × 1248).
- **Мобов в Dungeon Test 36 вместо 30** (+20 %): Колосс 9, Зиккурат 8, Четыре палаты 10 + паучий горшок, Кузница 9. Новые: мечник и арбалетчик во дворе Колосса, мечник на западной полосе Зиккурата, мечники в кладовой и склепе Палат, мечник в северо-восточной мастерской Кузницы.
- **Дверь катакомб не задевает косяк**: створка вращается вокруг грани со стороны открывания (было до 12 см внутрь косяка, стало 0).

## 2026-12-23
- **Блок, рипост и серии как в Dark and Darker**: блок больше не пробивается — удар легче, равный или тяжелее блока даёт реакцию 0,45 / 0,90 / 1,30 с, это и есть окно рипоста; рипост на ПКМ; Heavy не прерывает серию атакующего и звучит парированием. Impact / Stability переведены на шкалу DaD, `PropPower` слит с Impact. Следующий удар серии стартует после доводки (Transition из DaD) с блендом 0,25 с. Подробно — [Бой](#/gameplay/combat).
- **Перк на любое оружие** (Anything Sharp) работает и в хабе, раньше только в подземелье.
- **Workbench (F2)**: панель поверх игры вместо списка мобов. Game Feel Hub — тайминги, задержки, замедления, темп и движение слайдерами; Player — любая экипировка, перки, лечение, бессмертие; Monsters — вызов мобов в Dungeon Test. Подробно — [Workbench](#/pipelines/workbench).
- **Скелеты разлетаются на кости**: лучник, арбалетчик и воин умирают как мечник; кости с лутом лежат, пока не обысканы.
- **Экран выбора персонажа на чёрном фоне**: таверна убрана, персонаж виден в полный рост. Удалён пак Fantasy Props MegaKit (158 МБ) со всем, что из него собиралось: `Prefabs/Dungeon/Kit`, `Materials/Dungeon/Kit`, `Table`, `WallTorch`, маски и `DungeonKitBuilder` (больше нигде не использовались).

## 2026-12-22
- **Halberd в игре**: алебарда 2,5 м в двух руках — рубящий, укол, рубящий со сменой рук и рипост с видео, айдл, доставание, блок, набор звуков, предмет 2×5 у оружейницы за 70. Берёт Huntsman с узлом Spears. Подробно — [Оружие](#/catalog/weapons), числа — `pipelines/weapon-animations`.
- **Falchion в игре**: одноручный меч 0,99 м — три рубящих удара и рипост с видео, айдл, блок над бровью, пары с Round Shield и Écu, предмет 1×3 у оружейницы за 35. Берёт Mercenary с узлом Swords. Подробно — [Оружие](#/catalog/weapons), числа — `pipelines/weapon-animations`.
- **Оживление хаба в игре**: слой `live.js` перенесён в Unity (`Apply Life`) — механизм с норией, порталы, статуи, знамёна, люстры, лучи Ствола с тенями лопастей, частицы, звук, толчок Хребта.
- **Макет хаба**: прогулка больше не зависает, добавлен полный экран (⛶ или F).
- **Макет хаба оживлён** (слой `live.js`): механизм от тяги Ствола с норией, порталы, карнизы, статуи, знамёна, люстры, лучи и тени, звук, толчок Хребта. Подробно — [Hub](#/gameplay/hub), посмотреть — [макет](#/mockups/hub).
- **Spear в игре**: копьё 2,35 м в двух руках — три укола и рипост с видео (обе руки скользят по древку), айдл, доставание, блок, свой набор звуков, предмет 1×5 у оружейницы за 45. Берёт Huntsman с узлом Spears. Подробно — [Оружие](#/catalog/weapons), числа — `pipelines/weapon-animations`.
- **Зеркало в фехтовальном зале**: половина правой стены, 5,5 × 3 м — видно себя со стороны при ударах по манекенам.

## 2026-12-20
- **Dungeon Test: четыре комнаты с мобами** — Колосс, Зиккурат, Четыре палаты, Кузница (`_testRooms`, стадия `work` в атласе). Мобы в этих четырёх макетах расставлены заново (30 мобов и паучий горшок, живых статуй нет): Колосс 7, Зиккурат 7, Четыре палаты 8 + горшок, Кузница 8. В Dungeon Test комнатные мобы теперь появляются сами (все маркеры, без броска 80 %, независимо от `DungeonConfig.IsMonstersEnabled`); безопасная зона 18 м считается только от точек старта. F2 остаётся.
- **Зиккурат собран в Unity** (префаб, свет запечён, в пуле комнат): сборщик читает поле `q` наклонных пропов. `Check Rooms`: Зиккурат и Кузница OK; у Колосса и Четырёх палат недостижимо только то, куда ведут прыжки и лифт.
- **Маркер мага ставил лучника** — кит-маркер `Monster Mage` был сохранён до появления `SkeletonMage` и держал старую ссылку. Исправлено: `Marker` перенаправляет сохранённый маркер на названный префаб; маги стоят во всех комнатах, где задуманы.
- **Новый макет модуля — Зиккурат** (`Ziggurat`) по видео-референсу: кольцевой обход вокруг ступенчатой пирамиды 19,5 × 19,5 × 4 м с наклонными рёбрами, глыбы (кучи стоячих столбов), каменная сень над пирамидой на четырёх столпах (два кольца из глыб, замковый камень, сосульки), рычаг сдвигает плиту в полу — марш в камеру под пирамидой. Только макет в [атласе](#/mockups/atlas#room/Ziggurat), ждёт утверждения; префаба нет. Наклонные блоки макета — поле `q` (см. `Atlas/tools/README.md`).
- **Dungeon Test: в списке только Колосс и Зиккурат** (`_testRooms`), остальные комнаты из теста убраны. Старт теперь в Колоссе, ряд тестовых сундуков перенесён к его северной стене (`_testChestRow`). В игре не проверено.

## 2026-12-17
- **Iron Juggernaut удалён целиком** — его делать не будем: пак модели `Models/Monsters/IronJuggernaut`, материалы, контроллер и маска, конфиги `Juggernaut` / `JuggernautFist`, префаб, `DungeonJuggernautBuilder`, `BuildJuggernaut` / `BuildFist`, карточка на странице PvE, запись в метриках объектов. Кандидата в минибоссы CBT больше нет. Idle торговцев (`MM_Idle` из пака) перенесён в `Animations/Dungeon/MannequinIdle.FBX` со своим аватаром. Серверную сборку нужно пересобрать.
- Вики: **Макеты → [Метрики объектов](#/mockups/metrics)** — 3D-сцена с реальными моделями игры (персонажи, двери, сундуки, порталы, алтари, оружие, расходники), размеры и анализ. Выгрузка из Unity — `ObjectMetricsExporter`, меню `Tools/Game/Docs/Export Object Metrics`.

## 2026-12-16
- **Хальвард Рик на своей модели** (`Models/Characters/QuartermasterHalvard`, 1.86 м): первый торговец хаба без болванки. Скелет и веса делает `Tools/NpcRig/rig_halvard.py` (левая рука — культя, предплечье и кисть — пустые кости ради humanoid-аватара), стоит в спокойном `MM_Idle`. Префаб собирает `MerchantFigureBuilder`, на станцию его ставит `Hub/Place Merchant Figures` (и Apply Mockup).
- **Skeleton Mage на своей модели Tripo** (`Models/Monsters/SkeletonMage`): скелет в рваной робе с капюшоном вместо общего скелета с процедурной накидкой. Накидка-болванка удалена (`AddMageCloak`, `Mage*.asset`, `MageCloth.mat`). Тело моба теперь задаётся полем `MonsterDef.Model`; пальцы Tripo-ригов с пястными костями (имена как в Unreal) сопоставляются явно — `DungeonSkeletonBuilder.MapFingers`.

## 2026-12-15
- **Франциска, метательный нож и набор для костра на моделях Tripo** (`Models/Items/Francisca`, `ThrowingKnife`, `CampfireKit`): иконки, предмет на полу и в руке. Брошенное оружие летит своей моделью, кувыркаясь (раньше летела стрела), и застревает остриём / лезвием по точке `Tip` — топорище франциски торчит наружу и вниз; поднимается как обычный предмет. См. [Items](#/catalog/items#francisca-axe-throwing-knife).
- **Вывески торговцев в хабе**: из Tripo-ящика `SignCrate` вырезана передняя стенка — плоская доска `MerchantSign` (`MerchantSignBuilder`). Над окнами интенданта, бронника и оценщика, на стене за оружейницей и сестрой Агнетой; на доске выжжено ремесло (Quartermaster, Weaponsmith, Armourer, Cathedral of Repose, Appraiser). Место ищется лучами по блокауту (`Hub/Hang Merchant Signs`, и при Apply Mockup).
- **Арбалет игрока у плеча**: idle снят с видео лобби Dark and Darker (`crossbow_idle_anim_ref.mp4`) — корпус развёрнут вправо, левая нога впереди, правая рука сбоку на ложе, левая держит цевьё снизу, дыхание раз в 94 кадра. Доставание, отдача и перезарядка возвращаются в эту позу. Блок прежний. Скелет-арбалетчик держит арбалет как раньше.

## 2026-12-12
- Вики: в раздел **Макеты** добавлен макет хаба — [Хаб «Копёр Ствола»](#/mockups/hub) (`02_Gameplay/HubMockup`, встроен так же, как атлас).
- Вики: раздел **Макеты → [Модули катакомб](#/mockups/atlas)** — атлас встроен в сайт, адрес вики повторяет адрес атласа (`#/mockups/atlas#room/<Name>`). Страница вики с полем `frame` в `manifest.json` показывает встроенный инструмент. При запущенном сервере оценки и заметки атласа пишутся в `LevelMockups/Atlas/notes.json` (первый запуск переносит туда заметки браузера), без сервера — как раньше в браузере.
- **Детали модулей сняты** (DD-041): одевание атласа удалено целиком (декор, looks, код dress/detail/kits/sets), из блокаутов убраны мелкие пропсы (кости, черепа, табуреты, брошенное оружие, знамёна, лужи). Остались укрытия, мебель, сундуки, ловушки, механизмы, свет, монстры. 41 комната атласа собрана без ошибок; в Unity пересобраны 24 префаба и запечён их свет, `.catdetail` семи комнат удалены. Новая страница [Пайплайн уровня](#/pipelines/level-pipeline) — предложение, по каким шагам дальше делать уровни.
- **Хаб «Устье» стал закрытым: «Копёр Ствола»** (DD-040) — выбран четвёртый из концептов без неба. Макет `HubMockup` переписан (итерация 7): восьмигранный зал 28 м вокруг провала Ствола под гранёным сводом, на гранях привратная, каптёрка, кузня, бронная, фехтовальный зал, келья, капелла с лазаретом и счётная; станции и торговцы с прежними ID. Выгрузка `hub.json` обновлена, билдеры хаба переведены на закрытый зал (свет как в подземелье, огни макета, зеркало по месту из макета, поверхности кита). Лор дополнен: Печать — крышка Ствола, спуск якорями. Сцена пересобирается в Unity командой `Hub/Rebuild Hub From Mockup` — до этого в игре прежний двор.
- Хаб «Устье»: под вопросом открытая локация с небом. Собрана страница [Хаб без неба — варианты](../Tasks/HubIndoor/index.html) с четырьмя концептами закрытого хаба: «Застава Печати» (один зал с приделами), «Стан в гроте» (посёлок под каменным сводом), «Палаты замка» (набор комнат, Печать в подклете), «Копёр Ствола» (восьмигранный зал вокруг провала). Во всех те же станции и торговцы с теми же ID; у каждого план, 3D-разрез, прогулка и длины маршрутов. Концепт не выбран, игра и макет не менялись.

## 2026-12-11
- Макет хаба «Устье», итерация 6 (быстрые задачи 1–6): гора обнимает стан с севера и востока, у замка и церкви склон пологий, над штольней отвес и вершина; туман выше 18 м. Каменная гряда заменена частоколом, застава — срубные башни и бревенчатые ворота. Звонница церкви достроена ярусом звона под шатром, кровли без щелей. Замок больше, часть его на склоне горы. У палатки жильщика ограда с одной стороны отсутствует, с другой разломана. Вокруг конторы C1 двор и обстановка. Ждёт просмотра, игра собрана по итерации 4.
- Макет хаба «Устье» собран заново (итерация 5): церковь на холме спиной к горе, вход в зал Печати через штольню с поворотом на 30°, стена только у замка (замок — декорация за ней), дом жильщика в пяти ступенях от палатки до пристройки к стене, бедный квартал с палатками; слой мелкой детализации удалён. Ждёт просмотра, игра собрана по итерации 4.
- **План CBT и roadmap написаны с нуля** (DD-039) по опросу пользователя; прежний скоуп и этапы 0–4 удалены. CBT — июнь 2027, сообщество 20–50 человек, билд архивом через Discord, арендованный выделенный сервер, аккаунты и серверные сохранения. Скоуп: соло и трио, до 15 игроков, этаж 5×5 в базовом арте, 4 класса с подклассами (Mercenary, Archivist, Confessor, Huntsman), всё имеющееся оружие плюс древковое, фальшион и боевой посох, комплект одежды на класс, редкость, стэш и торговцы, уровни, порталы и рой, обучающий уровень. Порядок — по системам: бой и классы → мобы → уровни и хаб → сервер и аккаунты → мета → обучение → предтест. См. [Closed Beta Test](#/plan/cbt), [Рабочий roadmap](#/plan/roadmap). Реестр комнат переехал в [Дизайн карты](#/world/map#реестр-комнат).

## 2026-12-10
- **Атрибуты классов: сумма 50** вместо 64. Mercenary 12 / 12 / 5 / 3 / 10 / 8, Archivist 5 / 5 / 10 / 12 / 10 / 8, Alchemist 8 / 9 / 7 / 10 / 8 / 8, Confessor 8 / 10 / 10 / 7 / 7 / 8, Huntsman 7 / 7 / 4 / 8 / 12 / 12, Knave 6 / 6 / 4 / 8 / 13 / 13 (Сила / Живучесть / Дух / Знание / Ловкость / Проворство). См. [Атрибуты](#/gameplay/attributes#классы-голые).
- **«Любимое оружие» убрано** как параметр класса: его больше нет ни в каталоге, ни в правилах, ни в roadmap.
- **Librarian переименован в Archivist (Архивариус)**: хранил архив Коллегии, а не библиотеку. Страница класса — [Archivist](#/catalog/class-archivist).
- **Mercenary**: оружие — мечи, топоры, булавы, щиты, факел, арбалет (копья и кинжалы убраны); стартовый набор — Arming Sword, Écu, Torch и одежда (без Round Shield, Battle Axe и бинтов). Перк **Used to Wounds** пока убран из игры (запись в коде сохранена ради индексов билдов). **Long Breath** растягивает и Second Wind: то же лечение за 15 с вместо 12 — Buff Duration теперь растягивает лечение во времени от своих навыков. **Fury**: −10 п. снижения физического урона, пока действует. **Charge!**: +10% скорости действий (было 15%). **Set the Example**: +2,5% скорости бега себе и союзникам в 6 м (было 5%, только союзникам). **Battle Order**: союзникам в 6 м +5 физической и +5 магической силы (было +5% урона).
- **Archivist**: стартовый набор без бинтов. **Spell Memory** разделён на два навыка: Spell Memory I открывает первое колесо, Spell Memory II — второе; для двух колёс их ставят в разные слоты, колесо привязано к навыку, а не к слоту (Prayer Memory у Confessor — по-прежнему один навык в оба слота). **Frugal Word**: шанс 10% (было 15%). Перк **Long Hours** убран, замена не выбрана.
- **Archivist: три новых общих заклинания** — теперь общих 5, полное колесо до подкласса: **Warding Word** (щит на союзника под прицелом или на себя, поглощает 25 урона, 12 с, 3 заряда), **Short Step** (рывок на 6 м по взгляду до первого препятствия, 2 заряда), **Shoving Word** (волна вокруг себя 3 м: 8 магического урона и отбрасывание, 3 заряда). Стоят в конце списка заклинаний (раскладка колёс хранит индексы). Числа не утверждены.
- **Колесо заклинаний в бою** всегда рисует все 5 секторов, заклинание стоит в том же секторе, что и на странице колёс в хабе; свободный слот — пустой сектор, он ничего не выбирает. Раньше колесо с 1–2 заклинаниями (Archivist без подкласса: Lantern и Prickly Word) не рисовалось, а ячейки ложились друг на друга в центре.
- **Bandage**: Mercenary и Archivist начинают без бинтов, у остальных классов по-прежнему ×2.
- **Иконки классов, подклассов, навыков, заклинаний и перков** перерисованы плоскими векторными эмблемами: исходники SVG — `Docs/ArtSource/Icons`, `render.py` рендерит их в `Assets/Game/Textures/Icons/Painted`. Временные — до замены сгенерированным артом.

## 2026-12-09
- **Leather Coif**: кожаный чепец (Tripo) — шлем на кости головы, лямки симулируются тканью (`Cloth`). Предмет 86, `ArmorVisual.LeatherCoif`, в Equipment Fit для настройки посадки. См. [Items](#/catalog/items#leather-coif).
- **Карточка предмета из плашек**: тултип больше не один текст — шапка на фоне цвета редкости, статы и аффиксы на своих плашках, описание в рамке, цена золотом; высота точно по содержимому, без пустых полей сверху и снизу. `ItemCardView`, `DungeonUiBuilder.BuildItemCard`; в `DungeonScene`/`HubScene` старый тултип заменён на новую карточку.
- **Перетаскивание и карточка предмета**: призрак при перетаскивании больше не съезжает — держится за курсор ровно той точкой, за которую взяли. Тултип предмета теперь вертикальная карточка высотой по тексту, не уходит за край экрана (справа от предмета, иначе слева, с прижатием); блоки через отступы: шапка, базовые статы белым, случайные аффиксы — каждый стат своим цветом, описание, цена; порядок статов везде один (`StatType`). См. [Inventory](#/gameplay/inventory#перетаскивание-и-карточка-предмета). `DungeonScene`/`HubScene` поправлены точечно (размер, рамка, выравнивание тултипа), билдер обновлён.
- **Комплект «Голытьба» в игре**: Pauper's Shirt, Pauper's Breeches, Rawhide Bracers, Bast Shoes (id 82–85; броня 5 / 4 / 3 / 2, скорость −3 / −3 / −2 / +5). Модели Tripo доведены руками в Blender (в T-позе ничего не пробивает, петля наруча обведена вокруг большого пальца; правый наруч построен зеркалом левого), срезаны с 46 до 25 тыс. треугольников и привязаны к скелету персонажа. Продаёт бронник в хабе; выпадает из обычных сундуков, гробов, бочек и ящиков. Сборка без полного ребилда — `Tools/Game/Dungeon/Build Pauper Set`. Путь из Blender в игру — [Подгонка одежды в Blender](#/pipelines/clothes-fit#из-blender-в-игру), статы — [Pauper set](#/catalog/items#pauper-set). Серверный билд надо пересобрать (новые предметы и префаб персонажа).

## 2026-12-08
- **Комплект «Голытьба» посажен на тело игрока в Blender** (в игре его ещё нет): `Docs/ArtSource/Blender/PauperSet.blend` — тело и скелет игры, рубаха, портки, два наруча, два лаптя (слитная модель лаптей разделена), веса перенесены с тела, тестовый клип поз на таймлайне. Ручная доводка сдвигами — по новой странице [Подгонка одежды в Blender](#/pipelines/clothes-fit).
- **Карта и кража карты (DD-038).** У каждого персонажа отдельный слот с картой 1×2: её нельзя сдвинуть, выбросить, продать или убрать в тайник. В подземелье карта чертится (сервер помнит пройденное клетками 4 м); из тела погибшего её можно украсть кликом или `Take all` — карта исчезает, а разведанное погибшим (и всеми, кого он обобрал) открывается на карте вора. Воскрешённый забирает свою карту из своего тела. По окончании забега карта снова `Not charted`. Старые сейвы получают карту при загрузке.
- **Воскрешение, как в Dark and Darker** (DD-037): в теле погибшего остаётся «Сердце души» (2×2, берёт только союзник, −10 Move Speed носителю, из подземелья не выносится). Союзник несёт его к **Алтарю воскрешения** и держит F 20 с (магическое взаимодействие, приковывает, цена 15 % макс. здоровья, не убивает) — павший встаёт у алтаря с 20 % здоровья и пустым инвентарём, вещи остаются в трупе. Погибший ждёт на экране смерти с подсказкой и смотрит из-за спины союзника; уход в хаб отменяет воскрешение. На этаже 4 алтаря (от сида), в Dungeon Test один у старта. Модель алтаря процедурная (плита, чаша, парящая белая сфера), звуки — гул, пение ритуала, вспышка (CC0-слои). Трупы игроков теперь убираются при сбросе подземелья. `ResurrectionAltarComponent`, `DungeonDirector.Revive/SpawnAltars`, `SpectatorCameraView`; меню `Tools/Game/Dungeon/Build Resurrection`; `DungeonScene` пересобрана, серверную сборку нужно пересобрать.
- **Проклятая деревня вырезана окончательно, Запутанные катакомбы — этаж 1** (DD-036): каждый забег начинается в катакомбах, этаж один (`MatchComponent.FloorCount` = 1, `EntryFloor` = 1, в сцене один `[Dungeon]/Floor1`). Удалены билдеры деревни (`Village*`, `DungeonVillageKitBuilder`, `DungeonVegetationBuilder`, уличные текстуры `DungeonTextureBuilder.Outdoor`, `FootstepTerrainSurfaceTag`), префаб `HouseDoor`, volume и ночная атмосфера деревни, запекание её NavMesh и ~390 сгенерированных ассетов (префабы, материалы, меши, текстуры, terrain layers, террейн и NavMesh сцены, миникарта). `Textures/Minimap/Floor1.png` — теперь пример карты катакомб. Механика этажей (этаж = отдельная сессия, `FloorTransfer`, `DungeonTicket.Deeper`, префаб портала спуска) оставлена под этажи глубже; путей вниз сейчас нет. Монстры не вырезаны. `DungeonScene` пересобрана, упоминания деревни убраны из документации.
- **Удары мобов не сбивают каст**: попадание монстра по игроку, который кастует (заклинание, канал, скилл), наносит урон, но не даёт стаггер — каст доигрывается. Удары игроков по-прежнему сбивают. `MonsterComponent.ModifyOutgoingHit`.
- **Два кинжала в двух руках**: оружие больше не съезжает в кулаке в начале и в конце удара второй руки (Misericorde + Poniard). Левая рука играет свой удар на своём слое аниматора (`OffArm` теперь держит и удары), правая держит idle до конца перехода, вес слоя гаснет плавно. Причина: после правки хвата Poniard (`PalmDepth` 0.08) клипы двух оружий расходились по глубине сокета второй руки, а слои рук переключались рывком. Траектории оружия в самих клипах Poniard совпадают с прежними (сокет ≤ 1.4 см). `FighterAnimComponent.UpdateArms`, `BattleAnimationBuilder.BuildArms`.

## 2026-12-07
- **Туман войны** на карте M и миникарте, как в Dark and Darker (DD-035): этаж закрыт тёмным туманом и открывается только там, где прошёл сам игрок (12 м вокруг, мягкий край). Туман личный, отряду не передаётся, живёт до конца раскладки этажа. Названия модулей на карте M скрыты под туманом; стрелка игрока, метки порталов и зона роя видны сквозь него. `MapFogView`, слой `Fog` в `DungeonUiBuilder`; `DungeonScene` пересобрана.

## 2026-12-06
- Новый моб **Skeleton Mage** (DD-034): патруль шагом, каст 3 с, затем непрерывный луч тёмной магии в грудь (5 маг. урона / 0.5 с, 12 м); уход из зоны луча — погоня, заход за спину — срыв каста. Эффекты: сгусток на посохе и сигил под ногами во время каста, извивающийся луч с ударом искр и тёмного огня. Звуки каста, старта, петли и обрыва луча (по DaD Skeleton Mage, CC0-слои). Модели — болванки (накидка процедурная, посох общий). Маркеры магов в комнатах ставят мага вместо лучника.

## 2026-12-02
- Атлас катакомб: стадии модулей — черновой / в работе / готов (`Atlas/data/stages.js`). В работе — 6 модулей Dungeon Test (Arena, MinersRow, Aqueduct, SleepersWarren, ColossusWorks, Chapel), готовых пока нет, остальные черновые. Метка на карточке и в панели модуля, фильтры в галерее; правила — `Atlas/tools/README.md` «Стадии модулей».

## 2026-11-17 — v0.3.0
- Версия игры 0.3.0 (`PlayerSettings.bundleVersion`), git tag `v0.3.0`, плейтест-сборка `Builds/Playtest.zip`.
- Arena: столы и койки больше не врезаются в стены — модели стола и кровати разворачиваются по длинной стороне макета (`CatacombRoomBuilder`), мебель галерей переставлена; лавка, стоявшая вплотную к южным воротам арены, и стол перед западной дверью галереи убраны с прохода; стойка с оружием отодвинута от стены.
- Модель кровати (`Medieval/Bed`) стоит на полу: раньше её пивот топил её на 0,8 м в пол и сдвигал на 0,47 м (`DungeonMedievalBuilder`, `s_grounded`).
- Лобби: dev-кнопка **Max Level** — персонаж сразу получает максимальный уровень.

## 2026-11-16
- Confessor, общие перки: **Hair Shirt** (каждый удар наносит на 3 урона меньше, минимум 1) вместо Gravedigger's Back, **Clean Conscience** (+20% Debuff Reduction) вместо Night Vigil. Два новых параметра персонажа на листе: Flat Reduction (`StatType.FlatReduction`) и Debuff Reduction (`StatType.DebuffReduction`, список вредных эффектов — `StatusEffectComponent.IsHarmful`). В `Classes.md` стартовый набор приведён к коду: Round Shield в нём есть.
- Confessor, навыки: **Psalm by Heart** (следующая молитва в течение 10 с читается мгновенно, КД 45 с) вместо Rosary, **Absolution** (снимает Slow, Burn, Poison и Cursed с себя и союзников в 3 м, КД 45 с) вместо Holy Water. Новый `AbilityKind.Cleanse` и `StatusEffectComponent.Cleanse`. Звуки и нарисованные иконки старых навыков переименованы под новые.
- Mercenary / Shieldbearer: **Shield Drill** влит в **Steady Stance** — блок замедляет вдвое меньше (было: не замедляет совсем, как Brace) и поднимается на 20% быстрее. На месте Shield Drill — **Ready Again**: +15% Cooldown Recovery. У перка может быть второй эффект (`PerkDefinition.SecondEffect`); `CombatComponent.SetBlockSlowRelief` принимает долю вместо флага.
- Mercenary, общие перки: **Head Down** (+20% Projectile Reduction) вместо Drill Arms, **Long Breath** (+25% Buff Duration) вместо Field Rations. Два новых параметра персонажа на листе: Projectile Reduction (`StatType.ProjectileReduction` — урон стрел, болтов и метательного) и Buff Duration (`StatType.BuffDuration` — длительность баффов и криков своих навыков).
- Mercenary: **Over Here!** вместо замедления 20% на 4 с вешает на врагов в 8 м −10% физического урона на 6 с. Новый `StatusEffectKind.PhysicalWeakness` (п. п. из бонуса физического урона; у монстров — из множителя урона физических ударов). Провокация монстров по-прежнему 4 с.

## 2026-11-14
- Новая шкала атрибутов: сумма класса 64 вместо 90, нейтраль 10 вместо 15, пороги на 25 вместо 30, заряды памяти на 15 / 25 / 35 Знания. Цена очка прежняя (3%). Mercenary — 12 / 15 / 10 / 5 / 10 / 12 (раскладка пользователя), остальные классы пересчитаны пропорционально.
- Mercenary / Shieldbearer: Shield Bash is now a shield strike in place with a short knockback (no stun), 16s cooldown; The Wall replaced by Brace: 6s unbreakable, unslowed block that throws back melee attackers.
- Блок как в DaD: удар, попавший только в поднятый щит/оружие, не наносит урона; если лезвие задело и тело — полный урон. Процент поглощения (`BlockConfig.Mitigation`) и `PartialBlock` удалены.
- Fighter perk **Shield Drill**: вместо +20% поглощения блок поднимается на 20% быстрее.
- Mercenary / Captain: **Hold the Line!** даёт +15 п. Physical Reduction и +15 п. Magical Reduction на 8 с вместо −15% любого урона. Новый `StatusEffectKind.MagicalReduction`; `AreaBuff` накладывает и `SecondEffect`.

## 2026-11-13

### Added
- Mercenary: общий навык **Over Here!** — крик-провокация: монстры в 8 м бьют тебя 4 с, все враги в 8 м замедлены на 20% на 4 с, перезарядка 30 с.
- Эффект `StatusEffectKind.PhysicalReduction`: процентные пункты к Physical Reduction поверх кривой брони.
- Прогрессия по уровням (`Progression.md`): слоты перков на 1/5/15/20, слот E на 10, подклассы по одному на 30/40/50, кап 50.

### Changed
- Mercenary: **Second Wind** как в DaD — 40% HP за 12 с, один заряд, возвращается отдыхом у костра 15 с (`AbilityFlags.Campfire`); костёр горит 18 с.
- Mercenary: **Grit Your Teeth** — вместо −20% урона на 5 с теперь +15 п. Physical Reduction на 6 с, перезарядка 60 с вместо 40 с.

## 2026-11-06

### Added
- Poniard: стилет для левой руки (обратный хват) по `D:\stileto_dagger_attack1_2_3.mp4` и `D:\stileto_dagger_block.mp4`: серия из трёх уколов, пауза 1 с после серии, блок над лицом, рипост. Слот левой руки; бьёт и блокирует, только когда он один в руках (двойного оружия нет). Процедурная модель, id предмета 76, лут обычных/богатых сундуков и босса, звуковой набор `poniard` (id 11, свой взмах, остальное от `dagger`).
- Прицел метательного оружия: планки сужаются с силой броска и смыкаются на полной.
- Анимация подбора левой рукой для всех предметов с пола (`D:\throwing_knife_and_pickup.mp4`).

### Changed
- Анимации замаха и броска метательного ножа переделаны по `D:\throwing_knife_and_pickup.mp4`; бросок 40 кадров вместо 27, нож вылетает на 10-м.

## 2026-11-03

### Changed
- Roadmap: new stage 0 "Core mechanics" comes first: each class's main weapon (equip, attacks, block, hit sounds), then class skills, then a two-player playtest. Room blockouts count as done; what is left in stage 1 is polish and no longer blocks later stages.
- Stage 0 also covers the shared consumables (healing and protection potions, bandages, surgical kit, campfire, throwing knives, francisca, torch, ale, invisibility potion; a Molotov-like flask is undecided) and doors and chests, with one playtest at the end; equipment opens stage 4, after the monster pool.
- Favourite weapon per class in `Classes.md`: Mercenary Arming Sword + Écu, Wizard Magic Staff, Alchemist undecided, Confessor Morning Star, Huntsman bows and crossbows, Knave dagger (not made yet). Starting kits on paper: Mercenary takes the Écu instead of the Round Shield, Confessor starts without a shield.
- Wizard renamed Librarian (Библиотекарь): a class name hints at what the prospector did above before the vein; he kept the College library and read the forbidden books of Mornheim from its vault. The class config asset is renamed with its GUID kept.

## 2026-11-02

### Changed
- Catacomb lighting reworked in every module: neighbourhoods of lamps become baked, switchable or dark places (DD-027).
- The generator lays every room once: `Limit` is gone, a pool smaller than the floor logs an error and starts a new round (DD-025).
- 20 new rooms approved and added to the pool, 43 ordinary and 5 corner rooms in all; the atlas uses the same rule.
- Stairs fixed in Fungus Terraces, Anatomy Theatre, Forge and Grave Furrows; the mockup check now tests both ends of every flight and rotated blocks by their real shape.
- 20 catacomb modules redesigned from the atlas review notes; together with Crypt, Ossuary, Pillared Hall and Blade Corridors, 24 room prefabs are now built from their mockups (DD-026).
- All 28 rooms are in the generator's pool, existing limits kept: repeats stay until the 20 new rooms exist.
- Rooms span −10…+24 m; the NavMesh bake and the cell map follow.

### Added
- Lamps anyone can put out or light with F, networked, a part of them starts cold.
- Per-prefab lightmaps for rooms: `Bake Room Lightmaps`, `Balance Room Lighting`, `Let Prefab Lights Reach Baked Stone` menus.
- Mouse sensitivity in Settings, kept between launches.
- Short story of every module in `Lore.md` and in the atlas.
- Doors below the ground level stand on a threshold like the upper ones, the NavMesh passes them.
- `Build Missing Rooms` menu; `Apply Mockups` also writes the room pool to the scene.
- `Apply Mockups` and `Check Rooms` menus, mockup kit in `Docs/LevelMockups/Atlas/tools`.
- Room mechanisms: levers, ordered levers and floor plates, secret slabs, lifts, monsters dropping on a wrong step; interior wooden doors and double doors.

## 2026-11-01

### Changed
- DD-025: the dungeon stays 7×7, with no repeated rooms: 43 regular, 4 corner rooms and the 2-cell Mornheim Shaft. Replaces DD-024 (5×5) — decided, not implemented yet.

### Added
- Working roadmap page added (rewritten from scratch 2026-12-11, DD-039).

## 2026-10-25

### Changed
- DD-024: the dungeon is a 5×5 grid of 25 unique rooms (was 7×7 with repeats) — decided, not implemented yet.

### Added
- Closed beta test scope page added (rewritten from scratch 2026-12-11, DD-039).

## 2026-10-21

### Changed
- DD-023: the game is named **Marrowdeep**.

## Unreleased — 2026-10-09

### Changed
- DD-020: registering for the Dungeon leads straight to the **Tangled Catacombs**.
- Floor clock is 15 minutes (was 12); blue escape portals show up one by one at 7:00, 10:00, 12:00 and 14:30 (four portals, random spots over the whole floor); the HUD shows the time to the next portal.
- Dark Swarm is switched off (`DungeonConfig._isSwarmEnabled`).
- The Great Hall is the key room in the middle of the catacombs: doorways in the middle of all four walls, props moved off them; the floor is darker (ambient ×0.3, denser fog, weaker fill light).
- HUD and map show the floor title instead of "Floor N"; the tavern Dungeon card shows the catacombs.
- Safe starts: on populating a floor the host reserves up to 12 start rooms spread apart (`DungeonDirector._safeStarts`); teams spawn only there and no monster is placed within 18 m (`_spawnSafety`) of them or of `PlayerSpawns`/`Arrivals`, so players are no longer killed while still loading in.
- Load-in protection: a freshly spawned adventurer (`AdventurerComponent.IsLoadingIn`) is ignored by monsters until the player first moves or presses a button, at most 20 s (`DungeonConfig._loadInProtection`) — covers slow loading and monsters that walk up to the start anyway.

### Added
- Tangled Catacombs: 7×7 grid of rooms laid out anew every run from a networked seed (`CatacombGenerator`) — random spanning-tree maze with loops, eight room kinds turned at random: Crypt, Ossuary, Pillared Hall, Blade Corridors, Spike Gallery, Torture Chamber, Guard Room, Scriptorium. Rooms carry markers for monsters, containers, traps and team starts; the host bakes the NavMesh at runtime and spawns them.
- Floor map stitched at runtime from per-room parchment cells, with room names on the map and under the minimap.

## 2026-10-08

### Changed
- One-handed animations are universal across shields (DD-019): any one-handed weapon swings and ripostes with its own series whatever shield is in the off hand; the shield gives the off-arm pose, the block and Stability. Sword/Mace & Shield/Écu now use the Arming Sword / Morning Star footage series; Viking Sword works with the Round Shield and the Écu. Pairs are generated from `DungeonWeaponLibrary.ShieldPairs`.
- Versioning (DD-018): `Major.Minor.Patch.Build` replaced by separate Game Version (`MAJOR.MINOR.PATCH`), Build number, Stage and Steam branch; roadmap phases mapped to stages and version ranges (see [Версии и релиз](#/pipelines/release), [Фазы и стадии](#/plan/phases)).

### Added
- Skeleton Warrior (DD-016): tank with arming sword and écu, blocks, 165 HP, light armour; body from the Zombie Warrior pack; spawns at random points (weight 0.5); drops swords, shields and Ironclad pieces on top of the common monster loot.

### Planned
- Skeleton enemy roster: Swordsman, Archer, Crossbowman, Warrior (sword + shield), Mage (staff + spells), Flying Skull (charging head) — see [PvE](#/world/pve), DD-016.
- Lore-based enemy loot: each enemy drops gear of its own kind (bows and arrows from archers, swords from swordsmen, staffs and spellbooks from mages) plus universal loot — coins, bandages, consumables, gear, jewelry (see [Лут](#/world/loot)).

## v0.8 — 2026-10-07

### Added
- Dedicated server topology: matchmaking for Solo (up to 8) and Trio (up to 12) queues, server allocation, Host fallback without a server build (see [Матчмейкинг](#/multiplayer/matchmaking), DD-011).
- Parties: tavern party by four-digit code (up to 3), the leader registers everyone; a party of two may queue for Trio.
- Late-join window: 180 s after the first player the dungeon closes for new registrations.
- Team spawns: every team starts at its own spot, teammates together.
- Dedicated server build (`Tools/Game/Network/Build Dedicated Server`), ParrelSync clone accounts (`clone<N>.` save prefix).
- Huntsman class (Marksman, Trapper, Skirmisher), Stalker outfit, single-use hunting trap.
- Crossbow with manual reload: fires on press, R loads a Crossbow Bolt from the bag.
- Spellbook as its own weapon (open on the palm, shut for block and a two-handed slam); Écu heater shield with Sword & Écu / Mace & Écu combos — the combo is picked by the shield in the off hand; block lowering clip.
- Medieval props and Stylized Skeleton bodies for skeleton enemies.
- Spell marker: ground circle where an area spell will land while it is cast.

### Changed
- Every floor is its own session: descending transfers the adventurer to the next floor's session with health, spell charges, kills and XP (DD-012).
- Portals: escape portal rises on a pedestal at 60 s, is marked on the map and opens after holding F; the descend portal opens by itself at half the clock (360 s); an open portal takes whoever steps in.
- Dark Swarm starts in the second half of the floor clock (360 s), 3 dmg/s instead of 6, drawn on the map and minimap (DD-013).
- One set of animations for first and third person; generated clips keep arms within human joint ranges (DD-014).
- Charge-based spells no longer start a cooldown after a cast.

### Removed
- Every weapon except eight: Arming Sword, Morning Star, Battle Axe, Crossbow, Spellbook, Magic Staff, Round Shield, Écu (Halberd included); saved item ids migrated.
- Skeleton Champion boss.

## v0.7 — 2026-10-06

### Added
- First dungeon structure (see [Дизайн карты](#/world/map), DD-010): "Tangled Tombs" — 5×5 grid of premade square rooms placed at random (Forgotten Castle analogue), two doorways per side near the corners.

## v0.6 — 2026-10-05

### Added
- Sellsword class (Fighter analogue): every weapon but the magical ones, shields, skills Rally and Onslaught, perks Bulwark, Weapon Drill, Fleet Footwork, Quick Hands.
- Chaplain class (Cleric analogue): blunt weapons, shields, one wheel of five prayers (Mending Prayer, Aegis, Benediction, Sunlance, Circle of Dawn), skills Prayer Memory, Hallow Weapon, Rebuke, perks Devotion, Litany, Zealot, Iron Vow.
- Plate armor type and the Ironclad outfit (Sellsword; the Chaplain wears its cuirass, greaves and sabatons); Devout cloth outfit (Chaplain).
- Heal, Shield and Buff spells target the adventurer under the crosshair, the caster on a miss.

### Changed
- Magic Staff is limited to Wizard and Chaplain.

## v0.5 — 2026-10-05

### Changed
- Hexagram attributes renamed and reworked: Strength, Vitality, Spirit, Knowledge, Agility, Dexterity (see [Атрибуты (Гексаграмма)](#/gameplay/attributes)).
- Move Speed comes only from Agility, Action Speed only from Dexterity.
- Mending split into Physical Healing (bandages, surgical kits, campfires, resting) and Magical Healing (potions, spells).
- Interaction Speed (doors, levers, portals) and new Magical Interaction (altars).
- Barbarian, Wizard, outfits, jewelry, affixes and perks moved to the new attributes.

- Character sheet: minor stats are dots on the hexagram sides, a Dark and Darker style list of all stats below; power → damage % and armor/resistance → reduction pairs are linked.
- Physical / magical damage % grows only from Physical / Magical Power (plus gear % bonuses); the Strength and Spirit thresholds give +5 power instead of +10% damage.
- Perception no longer changes how loud footsteps are; it only speeds up searching.

### Removed
- Weakpoint: head damage depends only on hit zone and gear.
- Control Resistance and Toughness: debuffs last their full duration, slows are ignored at Agility 30.
- Cooldown Recovery no longer grows from Knowledge; it comes from gear and perks only (`StatType.CooldownRecovery`).

## v0.4 — 2026-10-04

### Added
- Dark and Darker-style prototype on top of the battle system (Fusion host): three scenes — `LobbyScene` → `DungeonScene` / `BattleScene` (test ground) with loading screen.
- Lobby tabs: Home, Skills, Stash, Merchants (wares bought for coins, dev "Quartermaster" stall).
- Stats view with hexagram chart and hover tooltips; item tooltip; generated ability/perk icons.
- Hexagram attribute system, Barbarian class, item affixes rolled from item seed.
- Loot search: loot is hidden until searched item by item (speed = Perception); monster corpses are containers.
- Holster toggle: gear in weapon/shield/belt slots counts in stats only while in hands.
- Generated weapon meshes with PBR textures, synthesized multi-take audio.
- `AnimationEditor`: offline browser of every fighter controller state with any catalog weapon (scrub, frame step, orbit / first-person camera), see [Animation Test Scene](#/pipelines/anim-test-scene).

### Changed
- Swing peak of every melee attack lies on the screen crosshair (aimed hit always registers).
- Melee swings rework: blade edge follows the cut trajectory, elbow path is planned per clip, no arm/weapon shake.
- Round shields use disc block hitboxes.

### Removed
- Zombie monster; all classes from the original clone except Barbarian.

## v0.3 — 2026-10-02

### Added
- First-person body/aim model.
- Camera at eye level between the eyes.
- Full-body yaw and independent upper-body pitch.
- ±90° vertical look limit.
- Independent crouch for legs/lower body.
- Visible first-person hands.
- Weapon-driven attack animations.
- Weapon categories: one-handed, two-handed, shield, ranged/two-handed.
- Hand-dependent attack input.
- Weapon-specific 2–3 hit chains.
- Combo continuation timing window.
- Directional shield/weapon blocking.
- Partial block behavior.
- Shield block impact and temporary recovery/lockout.
- Network state requirements for attack/block validation.

### Left as TBD
- Exact damage formula.
- Exact block angle thresholds.
- Exact block mitigation and stamina costs.
- Hit detection implementation and Fusion authority model.
- Early/late combo input behavior.
- Detailed ranged combat rules.
