# Правила кода и данных

Что принято в проекте: стиль C#, имена и папки, привычки сетевого кода и — самое дорогое при ошибке — правила стабильности id и индексов. Это единственный список правил кода на сайте; первоисточник стиля — `CLAUDE.md` в корне репозитория, при расхождении прав он. Правила процесса (коммиты, вопросы, уборка за собой) — [Правила работы](#/pipelines/workflow).

## Стиль C#

- Порядок в классе: публичные события и свойства → приватные поля; методы: Unity-методы → публичные → приватные → обработчики событий.
- Модификатор доступа указан **всегда** — у полей, методов, свойств, констант, вложенных типов.
- После `[SerializeField]` и других атрибутов — перенос строки:

```csharp
public sealed class ExampleView : DisplayableView
{
    public event Action Closed;

    public int Count => _count;

    [SerializeField]
    private Button _close;

    private int _count;

    public void SetCount(int count) => _count = count;

    private void Refresh()
    {
        if (_close == null)
        {
            Debug.LogWarning("No close button");

            return;
        }

        _close.interactable = _count > 0;
    }
}
```

- Свойства: `public X Value => _value;` + метод-сеттер (`SetValue`). `{ get; private set; }` не пишем. **Единственное исключение — `[Networked]`-свойства**: Fusion требует автосвойство, и все 80 `get; private set` в коде именно такие.
- Пустая строка перед `return;`.
- Меньше строк — лучше; SOLID, OOP, GRASP, KISS без церемоний: интерфейс появляется, когда у него есть второй реализатор или он разрывает зависимость слоёв (`ICombatStats`, `IHitModifier`, `IInputSource`).
- Булевы — с префиксом `Is / Has / Can`; приватные поля `_camelCase`, статические `s_camelCase`.
- Комментарии — на английском, `///` над типом или членом: **зачем** так сделано и какая грабля обойдена, а не что делает строка. В коде много таких пояснений — читать их до правки.
- Запрещён любой поиск по сцене: `FindObjectOfType`, `FindObjectsByType`, `GameObject.Find`, `FindWithTag` (в коде их нет ни одного). Ссылки приходят сериализованными полями, через локатор или статический реестр.

## Имена и папки

Слои и папки — [Структура и сцены](#/code/structure). Суффикс говорит, что это и где лежит:

| Суффикс | Что это | Где |
|---|---|---|
| `*Component` | `MonoBehaviour` / `NetworkBehaviour` на игровом объекте | `Core` (правила), `Content` (объекты мира), `View` (вид), `AI` |
| `*Config` | `ScriptableObject` с данными (суффикс `SO` не используем) | `Config` |
| `*View` | экран или часть UI; переключаемый — наследник `DisplayableView` | `View` |
| `*UiRoot` | корень UI сцены | `View` |
| `*Context` | сервис-локатор слоя (`BattleContext`, `DungeonContext`) | `System` |
| `*Director` | серверная логика сцены (`DungeonDirector`, `HubDirector`) | `System` |
| `*Service` | статический сервис без сцены (`StashService`, `PartyService`) | `System`, `Network` |
| `*Builder`, `*Library`, `*BuildMenu` | генератор ассетов, определения контента, меню | `Editor` |

- Пространство имён — по слою, а не по папке: `Game.Scripts.Battle`, `Game.Scripts.Dungeon`, `Game.Scripts.Editor.Battle`, `Game.Scripts.Editor.Dungeon`, общее — `Game.Scripts`. asmdef нет: всё в `Assembly-CSharp`.
- Зависимости слоёв — в одну сторону: `Dungeon` знает о `Battle`, а `Battle` получает влияние `Dungeon` через интерфейсы и сеттеры. Сейчас `using Game.Scripts.Dungeon` в `Battle` есть в трёх файлах (`BattleBootstrapper`, `WorldSurface`, `ProjectileViewComponent`) — новых не добавлять. `Editor` знает обо всех.
- Большой класс делится `partial`-файлами по теме (`AdventurerComponent.Perks.cs`, `CatacombRoomBuilder.*.cs`), а не выносом состояния.

## Зависимости

`CLAUDE.md` требует для Zenject внедрение только через метод (`[Inject] public void Construct(...)`), поля с `[Inject]` запрещены. **Сейчас Zenject в проекте не используется вовсе** — ни одного `[Inject]`. Фактические способы (сериализованные ссылки от билдера, локаторы `BattleContext` / `DungeonContext`, статические реестры) — [Структура и сцены → зависимости](#/code/structure#зависимости-сервис-локаторы-вместо-di); новые зависимости добавляются одним из них.

## Сетевой код

Подробно и с примерами — [Сеть → приёмы репликации](#/code/network#приёмы-репликации). Коротко:

- Игровое состояние меняет только state authority (хост). Клиент — ввод и RPC-просьбы; RPC объявляются `InputAuthority → StateAuthority` и живут на объектах игрока.
- Предсказывается только слой `Battle`. Всё в `Dungeon` начинается с проверки `HasStateAuthority`.
- Таймер = сетевой тик начала, а не убывающий счётчик; длительное действие = состояние + тик. Поза подвижной геометрии — чистая функция тика.
- Событие для вида = кольцевой буфер или счётчик в `[Networked]`, который вью сравнивает в `Render`. Эффекты, звук, UI — только из `Render` / `Update`, никогда из `FixedUpdateNetwork`.
- Детерминированное (раскладка этажа, аффиксы) не реплицируется: реплицируется зерно.
- Поле без `[Networked]` на клиенте пусто. Перед чтением из вью — проверить атрибут.
- Сервер — тот же билд, что и клиент: после правки сетевого кода или контента пересобрать `Builds/DedicatedServer`.

## Данные: что где лежит

Числа баланса не пишутся в игровую логику:

| Что | Где |
|---|---|
| Оружие, атаки, блок | `DungeonWeaponLibrary`, `BattleAnimationLibrary` → `WeaponConfig` |
| Предметы, лут, торговцы | `DungeonItemLibrary`, таблицы в `DungeonContentBuilder` → `ItemConfig`, `LootTableConfig`, `MerchantConfig` |
| Классы, перки, способности | `DungeonClassLibrary` → `ClassConfig`, `AbilityConfig` |
| Мобы | `MonsterDef` в `DungeonContentBuilder` → `MonsterConfig` |
| Забег: время, рой, порталы, опыт | `DungeonConfig` |
| Кривые атрибутов и общие формулы | `Dungeon/Config/DungeonFormulas.cs` (статический класс) |
| Движение, тело, зоны попадания | `MovementConfig`, `BodyConfig`, `HitZoneConfig` |
| Настройки поведения компонента | `[SerializeField]` на префабе — значение задаёт билдер |

Ассет-конфиг — производное: число меняют в библиотеке или билдере и пересобирают ([что запустить](#/pipelines/build#порядки-пересборки)). Правка в инспекторе пропадёт при следующей сборке.

## Стабильность id и индексов

```diagram
items = DungeonItemLibrary | позиция + 1 @green
cls = DungeonClassLibrary | Skills, Perks, Spells @green
cat = CatalogOrder, s_sets, | перечисления @green
save = Сохранения игроков | ItemId, PerkMask, SkillA/B, | SpellLayout, слоты @gold
net = Сеть, серверный билд | индексы оружия, | id звуков, enum @ember
asset = Ассеты и префабы | _loadout, WeaponIndex, | enum в конфигах @gold

row Код: items, cls, cat
row Где сохранён: save*2, net
row: ., ., asset

items -> save
cls -> save
cat -> net
net -- asset
```

Порядок записей в библиотеках и значения перечислений — это формат данных. Он записан в сохранениях игроков, в ассетах и зашит в серверный билд.

| Что | Где используется | Правило |
|---|---|---|
| Позиция в `DungeonItemLibrary.CreateItems()` | `ItemStack.ItemId` в сохранениях; зерно аффиксов | Только в конец. Удаление — `StashService.ItemsVersion++` и ветка в `Migrate` |
| `DungeonWeaponLibrary.CatalogOrder` | `CombatComponent._loadout`, слоты оружия, `MonsterConfig.WeaponIndex` | Только в конец; после изменения — пересборка контента и сервера |
| Порядок `Skills`, `Perks`, `Spells` в `ClassDef` | `SkillA/B`, `PerkMask` (бит = индекс перка), `SpellLayout` в сохранённом билде | Только в конец; общие скиллы — первыми. Перк заменяется на месте, из середины не удаляется |
| `ClassDef.Id` | `ClassId` в сохранении персонажа | Не менять, не переиспользовать |
| `EquipSlot` | индекс слота в сериализованном инвентаре | Новое — перед `Count`, после существующих |
| `StatusEffectKind`, `AbilityKind`, `PerkEffect`, `ConsumableEffect`, `DungeonSound`, `FootstepSurface`, `Footwear`… | значения сериализованы в ассетах-конфигах и ходят по сети | Только в конец (у `PerkEffect` — перед `Count`). Неиспользуемое значение не удалять: без пересборки сдвинутся сериализованные числа |
| `CombatSoundBuilder.s_sets` | `WeaponSoundConfig.Id` в событии попадания | Только в конец |
| `PlayerInputButtons` | номера битов сетевого ввода | Не переиспользовать занятые |
| Пути ассетов в билдерах | GUID → ссылки из сцен и префабов | Переименование пути = новый ассет и битые ссылки |

Ёмкости, о которые легко удариться: 16 способностей на тело (`AbilityCapacity`), 16 статус-эффектов, 32 перка на класс, 30 заклинаний на класс, 100 стеков в сумке, 4 слота оружия, кольца по 8 событий и снарядов.

## Проверка и коммит

- После правки, затрагивающей Unity: один вызов `Game.Scripts.Editor.RebuildVerify.Run("Verify")` — режимы и чтение отчёта в [Сборке и пересборке](#/pipelines/build#rebuildverify).
- Игровые проверки — [Тестирование](#/pipelines/testing); новый моб обязан вызываться из F2 в Dungeon Test.
- Коммит, шум пересборок, уборка временных файлов — [Правила работы](#/pipelines/workflow).
- Логи: `Debug.Log` в рантайме редок — это события жизненного цикла сессии для лога сервера, обычно с префиксом `[ИмяКласса]`; `Debug.LogError` из билдеров — это провал сборки для `RebuildVerify`.
- Каждый подкласс `ScriptableObject` — в своём файле.
- Документация живёт в этой вики: новая подсистема — страница в разделе «Код», схема — [Как рисовать схемы](#/code/diagrams).

## Грабли

- «Исправил в инспекторе» — самая частая потеря работы: почти всё в `Assets/Game` перезаписывается билдерами.
- Вставка записи в середину библиотеки компилируется, собирается и проходит `RebuildVerify` — а ломается только на чужом сохранении.
- В рантайм-коде нет проверок «я хост?» внутри общих компонентов вроде `InventoryComponent`: дисциплина authority — на вызывающем.
- Клиент и сервер из разных коммитов не падают, а тихо расходятся (раскладка комнат, индексы оружия, таблица префабов).
