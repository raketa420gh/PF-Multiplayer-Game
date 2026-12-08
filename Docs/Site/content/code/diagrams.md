# Как рисовать схемы

Схемы раздела — обычный текст внутри markdown-страницы: блок кода (три обратных апострофа) с языком `diagram` или `sequence`. Ниже у каждого примера сначала текст, который пишется внутри такого блока, затем результат. Его рисует `Docs/Site/diagram.js` (подключён в `index.html` перед `md.js`, вызывается из разбора fence-блоков в `md.js`), цвета лежат в `style.css` в блоке `/* diagrams */`. Библиотек и сети не нужно, работает и по `file://`. В редакторе страницы схема перерисовывается на лету в правой панели; при ошибке вместо схемы показывается её текст и причина.

## diagram — блоки и стрелки

Блоки стоят в строках `row`, колонки у всех строк общие. Стрелки сами обходят блоки: соседи в строке соединяются прямой, соседние строки — прямой вниз или коленом через просвет между строками, всё остальное — по просветам и вдоль правого края.

```text
input = BattleInputPolling | Update: копит кнопки @cyan
fighter = FighterComponent | FixedUpdateNetwork @ember
move = FighterMoveComponent
combat = CombatComponent | State + StateTick
view = FighterAnimComponent | Render @violet

row Клиент: input
row Тик: fighter*2
row: move, combat
row Кадр: ., view

input -> fighter : PlayerInputData
fighter -> move : Simulate
fighter -> combat : Simulate
combat --> view : [Networked]
```

```diagram
input = BattleInputPolling | Update: копит кнопки @cyan
fighter = FighterComponent | FixedUpdateNetwork @ember
move = FighterMoveComponent
combat = CombatComponent | State + StateTick
view = FighterAnimComponent | Render @violet

row Клиент: input
row Тик: fighter*2
row: move, combat
row Кадр: ., view

input -> fighter : PlayerInputData
fighter -> move : Simulate
fighter -> combat : Simulate
combat --> view : [Networked]
```

| Строка | Что делает |
|---|---|
| `id = Заголовок \| строка \| строка @цвет` | Блок. `id` — латиница, цифры, `_`, `.`. Первая строка жирная, остальные приглушены. Цвет необязателен |
| `row: a, b, c` | Строка блоков слева направо. `.` — пустая ячейка, `a*2` — блок на две колонки |
| `row Хост: a, b` | То же с подписью: строка становится полосой с названием слева |
| `a -> b : подпись` | Стрелка. `-->` пунктир, `<->` в обе стороны, `--` линия без наконечника. Подпись и `@цвет` необязательны, `\|` в подписи — перенос строки |
| `gap 50 60` | Минимальный просвет между колонками и между строками (по умолчанию 34 и 46) |
| `# текст` | Комментарий |

Блок, не описанный строкой `id = …`, рисуется с подписью-идентификатором — удобно для имён классов: `row: MatchComponent, DungeonDirector`.

## sequence — кто кого вызывает по времени

Участники — колонки, шаги идут сверху вниз в порядке записи.

```text
c = Клиент | input authority @cyan
h = Хост / сервер | state authority @ember
all = Все клиенты | Render

c -> h : PlayerInputData | (каждый тик)
h : CombatComponent.Simulate | Trace → ApplyHit
== после тика ==
h --> all : [Networked] State, _events
all : звук, искры, анимация
```

```sequence
c = Клиент | input authority @cyan
h = Хост / сервер | state authority @ember
all = Все клиенты | Render

c -> h : PlayerInputData | (каждый тик)
h : CombatComponent.Simulate | Trace → ApplyHit
== после тика ==
h --> all : [Networked] State, _events
all : звук, искры, анимация
```

| Строка | Что делает |
|---|---|
| `id = Название \| строка @цвет` | Участник (колонка) |
| `a -> b : подпись` | Сообщение или вызов; виды стрелок те же, что в `diagram` |
| `a : текст` | Шаг внутри одного участника — плашка на его линии |
| `== текст ==` | Разделитель фаз |

## Цвета

Палитра сайта: `@ember`, `@cyan`, `@gold`, `@violet`, `@green`, `@blood`, `@muted`. В разделе «Код» они значат одно и то же на всех страницах:

```diagram
a = @ember | хост, state authority @ember
b = @cyan | клиент, input authority @cyan
c = @violet | вид: Render, UI, звук @violet
d = @gold | данные: конфиги, сейв @gold
e = @green | Editor, генераторы @green
f = @muted | внешнее: Fusion, Unity @muted
row: a, b, c
row: d, e, f
```

## Правила, чтобы схема читалась

- Ширина статьи при окне 1280 px — около 690 px. Текст в схемах моноширинный, 6,6 px на символ: три блока в строке — это заголовки до ~22 символов. Схема шире колонки ужимается целиком, и шрифт мельчает.
- Подпись стрелки между соседями в строке раздвигает колонки под себя — держи её короткой или переноси через `|`.
- Стрелка через несколько строк уходит вдоль правого края; больше двух-трёх таких — уже каша, лучше переставить строки.
- Одна схема — одна мысль: 6–10 блоков. Подробности — в тексте и таблицах под схемой.
- Новый цвет: добавь `.dg .c-имя { --c: #цвет; }` в блок `/* diagrams */` файла `style.css`.
