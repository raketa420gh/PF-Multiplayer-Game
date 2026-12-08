# Карта кода

Раздел для программиста: где что лежит в `Assets/Game/Scripts`, кто кого вызывает и что трогать, чтобы добавить новое. Каждая страница — схема, главные классы с путями, поток данных (хост / клиент), точки расширения и грабли. Факты сняты с кода 2026-12-08; если код ушёл вперёд — правь страницу, схемы редактируются прямо в тексте ([Как рисовать схемы](#/code/diagrams)).

Правила геймдизайна здесь не повторяются — они в разделах «Геймплей», «Мультиплеер», «Пайплайны»; отсюда на них стоят ссылки.

## Общая картина

```diagram
lib = Библиотеки | Dungeon*Library, | BattleAnimationLibrary @green
bld = Билдеры | *ContentBuilder, | *SceneBuilder, UI @green
assets = Assets/Game | Configs, Prefabs, | Animations, Scenes @gold
cs = CharacterSelectScene | без сети
hub = HubScene | сессия Single / party
dun = DungeonScene | Server или Host
save = StashService | PlayerPrefs клиента @gold
ses = PlayerSessionComponent | профиль, кит, тайник @ember
dir = DungeonDirector | + MatchComponent: | этаж, часы, рой @ember
ui = UI и звук | *View читают | [Networked] в Render @violet
adv = AdventurerComponent | класс, скиллы, вещи @ember
mon = MonsterComponent | + MonsterBrain @ember
fig = Fighter (слой Battle) | FighterComponent, CombatComponent, | DamageReceiverComponent @ember

row Editor: lib, bld, assets
row Сцены: cs, hub, dun
row Сессия: save, ses, dir
row Тело: ui, adv, mon
row Battle: ., fig*2

lib -> bld
bld -> assets
assets --> dun : сцены, префабы
cs -> hub
hub <-> dun
cs --> save : слоты
hub -> ses
dun -> dir
save <-> ses : RPC
ses -> adv : кит, билд
dir -> mon : Spawn
dir -> adv : Spawn
adv -> fig : ICombatStats, IHitModifier
mon -> fig : IInputSource
adv --> ui
```

Что на схеме главное:

- **Весь контент сгенерирован.** Конфиги, префабы, анимации, UI и сами сцены пишут Editor-билдеры из C#-«библиотек». Руками в `Assets/Game` правятся только комнаты катакомб и клипы через редактор анимаций. Подробно: [Генерация контента](#/code/editor).
- **Одна сцена — одна сессия Fusion.** `CharacterSelectScene` без сети, `HubScene` — своя маленькая сессия, `DungeonScene` — сессия этажа на dedicated-сервере (или на хосте-игроке, если серверного билда нет). Между сценами живут только `PlayerPrefs` и несколько статических классов. Подробно: [Структура и сцены](#/code/structure), [Сеть и сессии](#/code/network).
- **Два слоя кода.** `Battle` — боец вообще: движение, машина состояний боя, хитбоксы, урон; про подземелье он не знает. `Dungeon` — всё остальное (классы, предметы, мобы, этаж) и подключается к `Battle` через интерфейсы (`ICombatStats`, `IHitModifier`, `IShotModifier`, `IInputSource`).
- **Игрок — два сетевых объекта.** `PlayerSessionComponent` живёт всю сессию сцены (профиль, кит, тайник, билд), `AdventurerComponent` — тело на этаже, спавнится директором из кита сессии и исчезает при смерти или выходе.
- **Хост решает всё.** Предсказывается на клиенте только слой `Battle` (движение и машина боя). Попадания, урон, способности, инвентарь, лут, ИИ — только на state authority. Клиенты видят результат через `[Networked]`-состояние, которое вью читают в `Render()`.
- **Сохранение — на клиенте.** Кит, тайник и профиль лежат в `PlayerPrefs` и при входе в сцену заливаются на хост по RPC; сервер им верит (прототип).

## С чего начать читать

1. `Battle/System/BattleBootstrapper.cs` и `Dungeon/Network/DungeonTicket.cs` — как стартует сессия сцены.
2. `Dungeon/System/DungeonDirector.cs` — жизнь этажа на сервере, от первого игрока до сброса.
3. `Dungeon/Content/PlayerSessionComponent.cs` — что такое игрок между забегами.
4. `Battle/Content/FighterComponent.cs` → `Battle/Core/CombatComponent.cs` → `Battle/Core/DamageReceiverComponent.cs` — тик бойца, удар, урон.
5. `Dungeon/Content/AdventurerComponent.cs` (+ `.Perks.cs`) — самый большой класс: всё, что делает искатель поверх бойца.
6. `Editor/Dungeon/DungeonBuildMenu.cs` → `DungeonContentBuilder.cs` — откуда берутся ассеты.

## Страницы раздела

| Страница | Что в ней |
|---|---|
| [Структура и сцены](#/code/structure) | Папки и слои, сцены и переходы, сервис-локаторы вместо DI, что переживает смену сцены |
| [Сеть и сессии](#/code/network) | Старт раннера, `LaunchPlan`, dedicated-сервер и хост, матчмейкинг в коде, authority, список RPC, приёмы репликации |
| [Персонаж игрока](#/code/player) | Из чего собран префаб `Adventurer`, порядок тика, движение, вид от первого лица, анимация, оружие в руках, экипировка на теле |
| [Бой](#/code/combat) | Машина состояний `CombatComponent`, трассировка клинка, блок и рипост, конвейер урона, стрельба |
| [Классы, скиллы, эффекты](#/code/abilities) | `ClassConfig` / `AbilityConfig`, каст скилла и заклинания, перки, статус-эффекты, пересчёт статов |
| [Предметы и сохранение](#/code/items) | `ItemConfig`, `ItemStack`, инвентарь и его RPC, лут, торговцы, `StashService` и миграции |
| [Рантайм подземелья](#/code/dungeon) | `MatchComponent`, `DungeonDirector`, генератор катакомб, интерактив, порталы, рой, карта и туман |
| [Мобы и ИИ](#/code/monsters) | Моб как боец с мозгом вместо ввода, режимы `MonsterBrainComponent`, особые мобы, смерть и лут |
| [UI и звук](#/code/ui) | `*UiRoot`, вью, откуда UI берёт данные, курсор и ввод, звуковые компоненты и конфиги |
| [Генерация контента (Editor)](#/code/editor) | Порядок билдеров, библиотеки как источник истины, `RebuildVerify`, комнаты из макетов |
| [Правила кода и данных](#/code/conventions) | Стиль кода, сетевые привычки проекта, стабильность id и индексов |

## Хочу сделать X → смотри Y

| Задача | Куда идти |
|---|---|
| Новое оружие | [Бой → точки расширения](#/code/combat#точки-расширения), порядок сборки — [Контент подземелья](#/pipelines/dungeon-content) |
| Новая атака или тайминги удара | `Editor/Battle/BattleAnimationLibrary.cs`, `Editor/Dungeon/DungeonWeaponLibrary.cs`; как тайминги попадают в бой — [Бой](#/code/combat) |
| Новый скилл, заклинание, перк | [Классы, скиллы, эффекты → точки расширения](#/code/abilities#точки-расширения) |
| Новый статус-эффект | [Классы, скиллы, эффекты → статус-эффекты](#/code/abilities#статус-эффекты) |
| Новый предмет, расходник, слот экипировки | [Предметы и сохранение → точки расширения](#/code/items#точки-расширения) |
| Убрать или переставить предмет | [Предметы и сохранение → сохранение](#/code/items#сохранение-stashservice) — `ItemsVersion` и миграция |
| Новый моб | [Мобы и ИИ → как добавить моба](#/code/monsters#как-добавить-моба) |
| Новая комната | [Рантайм подземелья → что нужно генератору от комнаты](#/code/dungeon#что-нужно-генератору-от-комнаты), сборка — [Макеты → комнаты](#/pipelines/mockups) |
| Новый интерактив, ловушка, механизм | [Рантайм подземелья → интерактив](#/code/dungeon#интерактив-и-механизмы) |
| Правило портала, часы этажа, рой | [Рантайм подземелья → жизнь этажа](#/code/dungeon#жизнь-этажа-на-сервере) |
| Новый экран или элемент HUD | [UI и звук → точки расширения](#/code/ui#точки-расширения) |
| Новый звук | [UI и звук → звук](#/code/ui#звук), подключение наборов — [Звук](#/pipelines/sound) |
| Очередь, пати, новый режим входа | [Сеть и сессии](#/code/network), правила — [Матчмейкинг](#/multiplayer/matchmaking) |
| Новый RPC или сетевое поле | [Сеть и сессии → приёмы репликации](#/code/network#приёмы-репликации) |
| Что пересобрать после правки | [Генерация контента → изменил X — пересобери Y](#/code/editor#изменил-x--пересобери-y), [Сборка и пересборка](#/pipelines/build) |
| Проверить без запуска Unity, плей-тест | [Тестирование и запуск](#/pipelines/testing) |

## См. также

- [Где что лежит](#/pipelines/layout) — карта ассетов и инструментов вне кода.
- [Decision Log](#/decisions/log) — почему сделано так (DD-011 этажи-сессии, DD-027 свет, DD-035 туман карты).
- Воскрешение и предмет-карта игрока добавляются в код в эти же дни — здесь пока не описаны.
