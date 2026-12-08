# UI и звук

UI — uGUI, целиком собранный кодом: `DungeonUiBuilder` создаёт канвас, все экраны и прописывает ссылки в сериализованные поля. В сцене UI руками не правится — правится билдер ([Генерация контента](#/code/editor)). В рантайме экран ничего не решает: он читает сетевое состояние локальной сессии или тела и отправляет RPC. Дизайн — [Экраны](#/ui/screens), [HUD](#/ui/hud), [Аудио](#/ui/audio).

## Как UI связан с сетью

```diagram
ses = PlayerSessionComponent | State, билд, кит @ember
adv = AdventurerComponent | тело, инвентарь @ember
match = MatchComponent | время, рой @gold
ctx = DungeonContext | OnLocalSessionChanged, OnLocalAdventurerChanged, Match, Director, Catacombs
root = DungeonUiRoot | экран по SessionState, клавиши, курсор, открытый контейнер @violet
hud = DungeonHudView | читает в Update @violet
inv = InventoryView | Bind / SetOther @violet
map = MapView, ResultView, | LoadingView, PauseMenuView @violet

row Сеть: ses, adv, match
row Локатор: ctx*3
row Корень: root*3
row Экраны: hud, inv, map

ses -> ctx
adv -> ctx
match -> ctx
ctx -> root : события
root -> hud : Bind
root -> inv
root -> map
```

Обратный путь один: экран вызывает RPC на объекте, которым владеет игрок (`InventoryActionsComponent`, `PlayerSessionComponent`, `AdventurerComponent`), хост меняет `[Networked]`-состояние, экран перерисовывается по нему. Локальных копий «как будто уже применилось» нет.

| Класс | Файл | Роль |
|---|---|---|
| `DisplayableView` | `Common/DisplayableView.cs` | База любого переключаемого экрана: `IsShown`, `Show()`, `Hide()`, `SetShown(bool)` |
| `DungeonContext` | `Dungeon/System/DungeonContext.cs` | Сервис-локатор слоя Dungeon: локальные сессия и тело (+ события их смены), `Match`, `Director`, `Catacombs`, `Battle` |
| `DungeonUiRoot` | `Dungeon/View/DungeonUiRoot.cs` | Корень UI подземелья |
| `HubUiRoot` | `Dungeon/View/HubUiRoot.cs` | Корень UI хаба: станция под прицелом + F → страница `HubPagesView.Open(station, …)`; уведомления из `NetworkLaunch.Notice` |
| `CharacterSelectUiRoot` | `Dungeon/View/CharacterSelectUiRoot.cs` | Экран выбора персонажа — без сети: `StashService` + `SceneTravel.Load` |
| `DungeonUiBuilder` | `Editor/Dungeon/DungeonUiBuilder.cs` | Сборка всех экранов трёх сцен |

### DungeonUiRoot

- Подписан на `DungeonContext.OnLocalSessionChanged / OnLocalAdventurerChanged`; при появлении тела привязывает HUD, инвентарь и колёса заклинаний.
- `ApplyState()` выбирает экран по `session.State`: `Lobby` и `Descending` — загрузка, `InDungeon` — HUD, остальное (Dead, Extracted…) — `ResultView`. Экран смерти ждёт, пока `CorpseComponent.IsDeathCamActive`.
- Клавиши в `Update`: H — помощь, Esc — закрыть верхнее или пауза, Tab / I — инвентарь, M — карта, F2 — список тестовых мобов (только `Match.IsTest`).
- Курсор и блокировка боевого ввода — одна точка: `BattleContext.Input.SetUiOpen(bool)`.
- `UpdateContainer()` следит за `adventurer.OpenedContainer`: открылся — показать инвентарь со второй сеткой (`InventoryView.SetOther`), закрыли инвентарь — `RpcCloseContainer`.
- Колёса заклинаний ведёт `SpellWheelDriver` (не `MonoBehaviour`, обновляется из корня).

### Экраны

Все наследуют `DisplayableView` (`Dungeon/View/`): `DungeonHudView`, `InventoryView`, `MapView`, `ResultView`, `RunDetailsView`, `LoadingView`, `PauseMenuView`, `HelpView`, `SpellWheelView`, `SpellMarkerView`, `AimCrosshairView`, `DungeonTestView` (IMGUI), хаб — `HubPagesView`, `HubBoardView`, `SkillsView`, `MerchantsView`, выбор персонажа — `CharacterSelectView`, `CharacterCreateView`. Части экранов без `Show / Hide`: `ItemGridView`, `ItemView`, `EquipSlotView`, `ItemDropZone`, `StashPagesView`, `SpellsView`, `StatsView`, `MinimapView`, `MapFogView`, `CompassView`, `AbilityIconView`; свои `Graphic` — `WheelGraphic`, `ArcGraphic`, `HexChartGraphic`, `SwarmZoneGraphic`.

| Экран | Что читает | Что отправляет |
|---|---|---|
| `DungeonHudView` | `Health`, `Combat`, кулдауны и заряды способностей, эффекты (`UpdateEffects`), `Match.GetTimeLeft`, подсказка цели | — |
| `InventoryView` (+ `ItemGridView`, `EquipSlotView`) | `InventoryComponent` тела и открытого контейнера; перерисовка по `OnChanged` | `RpcMove`, `RpcSplit`, `RpcEquip`, `RpcUnequip`, `RpcSwapEquipment`, `RpcLoot`, `RpcTakeAll`, `RpcDrop`, `RpcUse`, `RpcSort` |
| `StashPagesView`, `MerchantsView` | кит и страницы тайника сессии, `MerchantConfig` | `RpcStoreAll`, `RpcSell`, `RpcSellEquipped`, `RpcBuy` |
| `SkillsView`, `SpellsView` | `ClassConfig`, билд сессии, уровень | `RpcSelectSkill`, `RpcTogglePerk`, `RpcSelectSubclass`, `RpcToggleSpell`, `RpcPlaceSpell` |
| `HubBoardView` | `PartyService`, сессия | `RpcQueue`; dev-кнопки `RpcResetKit`, `RpcMaxLevel` |
| `SpellWheelDriver` | `SpellLayout`, заряды | `RpcReadySpell`, `RpcShapeshift` |
| `ResultView` | итог забега в сессии | возврат в хаб: `SceneTravel.Load` |

## Как собирается UI

`DungeonUiBuilder` (`Editor/Dungeon/`): три входа — `Build(Inputs)` для DungeonScene, `BuildHubScene`, `BuildCharacterSelectScene` — и по одному приватному `Build*` на экран (`BuildHud`, `BuildInventory`, `BuildSkills`, `BuildSpells`, `BuildMerchants`, `BuildWheel`, `BuildResult`, `BuildPause`, `BuildMap`, `BuildHelp`, `BuildLoading`…). Примитивы: `CreateRect`, `CreateImage`, `CreateText`, `CreateButton`, `CreateInput`. Привязка: `AddComponent<View>()` → `SerializedObject` → `BattleEditorUtility.Set(so, "_field", value)`. Канвас — Screen Space Camera, 1920×1080.

HTML-страница `Docs/Tasks/UI_Screens` (ссылка в [Инструментах](#/pipelines/tools)) повторяет все экраны билдера по ID — на ней удобно согласовать вёрстку до правки билдера.

## Звук

```diagram
ev = DamageReceiver._events | попадания @ember
st = Combat, Adventurer | [Networked] @ember
obj = Двери, сундуки, рычаги | [Networked] @ember
hf = HitFeedbackComponent @violet
ws = WeaponView, Footstep, | AdventurerSound @violet
is = InteractableSound @violet
bf = BattleFeedback | удары, взмахи, 8 голосов @violet
da = DungeonAudioComponent | Play, PlayUi, эмбиент @violet

row Состояние: ev, st, obj
row Render: hf, ws, is
row Плееры: bf, da*2

ev --> hf
st --> ws
obj --> is
hf -> bf
ws -> bf : взмах
ws -> da
is -> da
```

Звук не ходит по сети вообще: каждый клиент сам выводит его из реплицированного состояния в `Render` — сравнивает текущее значение с прошлым кадром и играет на изменение.

| Что | Кто играет | Данные |
|---|---|---|
| Удар по телу, блоку, миру | `HitFeedbackComponent` → `BattleFeedback.PlayHit / PlayWorldHit` (`Battle/View/BattleFeedback.cs`): частицы, звук, цифры урона | `WeaponSoundConfig.Get(ImpactSurface)` с запасными вариантами; набор берётся по `HitEventData.Sound` |
| Взмах, достать оружие, выстрел | `WeaponViewComponent` → `PlaySwing`, `PlayEquip`, `PlayShot` | `WeaponConfig.Sounds` |
| Шаги | `FootstepComponent`: темп по скорости, поверхность — `FootstepSurfaceTag` или луч вниз | `FootstepSoundConfig` (обувь × поверхность) |
| Каст, предмет, смерть, выход, рой | `AdventurerSoundComponent` | `AbilityConfig` (звуки каста и попадания), `ItemConfig.Sounds`, `DungeonSound` |
| Двери, сундуки, рычаги, ловушки | `InteractableSoundComponent` | `DungeonSound` |
| Мобы | `MonsterVisualComponent` | `MonsterSoundConfig` |
| Клики UI, эмбиент, тема | `DungeonAudioComponent.PlayUi`, сам компонент | `DungeonSound` |

- `DungeonAudioComponent` (`Dungeon/View/`) — статический фасад: `Play(DungeonSound | AudioClip, position, volume, pitch, emitter)`, `PlayUi`, `Clip`. Стоит в сцене под `[System]/Audio`.
- `WeaponSoundConfig.Id` — сетевой номер набора (индекс в `BattleFeedback._weaponSounds` + 1): он едет в событии попадания, чтобы клиент знал, чем ударили. Порядок наборов задан в `CombatSoundBuilder.s_sets` — только дописывать в конец.
- Синтезированные звуки (`AudioSynth`, билдеры `BattleAudioBuilder`, `DungeonAudioBuilder`) и записанные дубли (`CombatSoundBuilder` собирает из `Assets/Game/Audio/**`) — [Звук](#/pipelines/sound).
- Громкость и чувствительность мыши — `VolumeSettings`, `MouseSettings` (`Common/`, PlayerPrefs).

## Точки расширения

- **Новый экран:** класс-наследник `DisplayableView` в `Dungeon/View`, метод `Build<Экран>` в `DungeonUiBuilder` (создать объекты, `AddComponent`, прописать поля), ссылка в `DungeonUiRoot` или `HubUiRoot` и показ там же; пересборка сцены (`Build Scene` / `Build Hub Scene`).
- **Новая страница хаба:** значение в `HubStation`, станция в макете хаба, ветка в `HubPagesView.Open` и секция в `BuildHubPages`.
- **Новый элемент HUD:** поле в `DungeonHudView` + создание в `BuildHud`; данные брать из сетевых свойств тела, а не из хост-полей.
- **Новая иконка эффекта или способности:** таблица иконок эффектов в `DungeonUiBuilder`, символ способности — `DungeonAbilityIconBuilder.SymbolFor`.
- **Новый звук события:** значение в `DungeonSound` (в конец) + клип в `DungeonAudioBuilder` или записанный дубль; вызвать из вью в `Render` по изменению сетевого поля.
- **Новый набор звуков оружия:** папка `Audio/Battle/Weapons/<набор>`, строка в конец `CombatSoundBuilder.s_sets`, имя набора в определении оружия.

## Грабли

- Правка UI прямо в сцене живёт до следующего `Build Scene`: билдер пересоздаёт канвас целиком.
- Переключаемый экран — всегда `DisplayableView` и `Show / Hide` (правило проекта): корень проверяет `IsShown`, прямой `SetActive` его обходит.
- Любой экран с курсором обязан пройти через `SetUiOpen`: иначе курсор остаётся захваченным, а клики уходят в атаку.
- HUD и вью исполняются и у хоста, и у клиента: поля без `[Networked]` (хост-только кеши в `AdventurerComponent`) на клиенте пусты — HUD по ним покажет ноль.
- Звук и частицы — только из `Render`: `FixedUpdateNetwork` у владельца повторяется при ресимуляции.
- `DungeonTestView` и `EquipmentFitView` — IMGUI: это инструменты разработчика, а не образец для игровых экранов.
- В билде сервера UI и звук есть (обычный Win64-плеер), просто никем не видимы: логика не должна зависеть от того, что вью «отработали».
