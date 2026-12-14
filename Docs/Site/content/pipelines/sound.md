# Звук

Пользователь выбрал настоящие CC0-записи (в основном OpenGameArt) вместо процедурного синтеза и fal.ai: звуки должны быть «максимально реалистичными». Звук, похожий на звук Dark and Darker, собирается слоями из CC0-записей по рецепту. Сами файлы DaD используются только как референс и в игру не попадают.

## Источники и обработка

- Лучшие сырые источники: Medieval SFX Weapon Textures (взмахи 192 кГц) и Medieval SFX weapon-on-weapon (~340 нарезанных клэшей), Deep Bone Crack, Bones Rattle, qubodup Impact Meat, Wet Squish Impacts, Fantozzi stone steps, metal_steps, footsteps leather/cloth/armor, hits_and_punches, wood_crack_hit, rpg_sound_pack. Голоса монстров: growls16, snarls, ghoul, undead/zombie moans, voice_zsm, ghostmonster, ghost_breath (нарезка в `voice_slices/`).
- Все исходники лежат в `D:\DaD_Sounds\_sources\<pack>\`. Таблица паков: `.claude/skills/dad-sound-alike/references/sourcing.md`.
- Взмахи 192 кГц резать по пикам энергии в полосах, а не по тишине.
- Перед сведением обрезать тишину в начале каждого слоя, иначе слои разъедутся.
- Длинные хвосты сворачивать через `fftconvolve` (`np.convolve` зависал на 700 мс хвостах).
- Python: `py` с numpy, scipy, soundfile, py7zr. ffmpeg и 7z в PATH нет.
- Пак с непонятной лицензией не брать (fire_staff пропущен по этой причине).
- Атрибуция: `Docs/07_Audio/AbilitySoundSources.csv`, `Docs/07_Audio/ItemSoundSources.csv`.
- Агент звуки не слышит. Проверка численная (peak, rms, DC, спектральный центроид, огибающая), прослушивание делает пользователь. Невыбранные пользователем дубли считаются неудачными и повторно не используются.

## Skill `dad-sound-alike`

Проектный скилл: `.claude/skills/dad-sound-alike` (`SKILL.md`, `scripts/`, `recipes/`, `references/`). Он вызывается, когда пользователь называет звук или событие DaD.

```bash
py -I scripts/dad_audio.py search <часть имени>      # имена событий/ассетов
py -I scripts/dad_audio.py extract <EventName>       # → D:/DaD_Sounds/<EventName>/*.wav
py -I scripts/analyze.py D:/DaD_Sounds/<EventName>   # длина, пик, 6 полос, онсеты, огибающая
# recipes/<name>.json  (пример: recipes/skeleton_step.json)
# layer_build.py → D:/DaD_Sounds/Generated/<name>/  (10–12 дублей)
```

- Рецепт описывает длину, число вариантов, сид (тот же рецепт даёт те же файлы), целевой спектр и слои (`src` glob, `at_ms`, `gain_db`, `pitch`, `hp/lp`, `snap`).
- `D:\DaD_Sounds\`: `<Event>/` референсы, `_sources/` CC0, `Generated/` дубли, `_tools/` (Oodle, vgmstream, индексы pak, декодеры HIRC).
- Обновление DaD 2026-11-19 встраивает аудио внутрь uasset событий. `dad_audio.py extract` на таких событиях не работает (bank None, media []). Запасные экстракторы жили в scratch (`extract_embedded.py`, `_tools/flanged/emb.py`), в `dad_audio.py` их ещё нужно перенести.
- **Скопированный review/gen-скрипт:** перед первым запуском сменить папку вывода. Копия скрипта дубинки однажды стёрла `D:\DaD_Sounds\Club_Review`.
- Футстепы DaD: событие `Footsteps_1p` = switch `<Bare|Leather|Plate>_<surface>`. Удары по поверхностям: `FX_Hit` = switch `<Weapon>_<Surface>`.

## Раскладка в проекте

| Что | Путь |
|---|---|
| Наборы оружия | `Assets/Game/Audio/Battle/Weapons/<set>/<category>_NN.wav` (swing, flesh, bone, plate, shield, clash, stone, wood, head, handle, grass, snow, woodhard, drop, pickup, drag, place, equip…) |
| Шаги игрока | `Assets/Game/Audio/Dungeon/Steps/<footwear>_NN.wav` |
| Звуки предметов | `Assets/Game/Audio/Dungeon/Items/<family>/<drop|pickup|drag|place|use|…>_NN.wav` |
| Монстры | `Assets/Game/Audio/Dungeon/Monsters/<Kind>/<AttackVoice|AttackWhoosh|Pain|Death|BoneDrop|Idle|Alert|Foley|Step>_NN.wav` |
| Пропсы | `Assets/Game/Audio/Dungeon/Props/<Prop>/…` |
| Способности | `Assets/Game/Audio/Dungeon/Abilities/<Name>_cast|_impact.wav` |
| Синтезированные (старые) | генерирует `BattleAudioBuilder` / `AudioSynth`. Стрелы, когти, часть заклинаний пока на них |

## Подключение: `CombatSoundBuilder`

Меню `Tools/Game/Battle/Build Combat Sounds` (входит и в Build All):

- `Configs/Battle/Sounds/<set>.asset` (`WeaponSoundConfig`). id набора = порядок в `s_sets`, передаётся по сети в `HitEventData.Sound`. **Только добавление в конец.**
- Пустые категории заимствуются: `s_fallbacks` (по категориям) и `s_parents` (набор целиком, например `poniard ← dagger`, `flanged ← morning`). Fallback категорий поверхностей внутри: `WeaponSoundConfig.Or`.
- `HandleShare`: удар рукоятью определяется по доле досягаемости трейса (morning 0.6, flanged 0.64).
- Шаги: `Configs/Dungeon/Footsteps.asset`. Поверхности мира берутся из `FootstepSurfaceTag`.
- **Предметы:** `ItemDef.Sounds` = семейство → `LoadItemSet(family)` → `Configs/Battle/Sounds/Items/<family>.asset`. Семейства: treasure_s, treasure_l, gem, necklace, fabric, leather, ore, potion, ale, bandage, serum (equip/use/release; остальное ← potion), campfire, francisca, throwknife, lockpick, torch, coinpurse, coinchest. Недостающие категории идут через `s_itemParents` (ale ← potion, bandage ← fabric…).
- **Монстры:** `MonsterSoundConfig` (`MonsterConfig._sounds`) из таблицы `s_monsterSounds`, наследование через `s_monsterParents` (SkeletonMage ← Skeleton voice). Проигрывает `MonsterVisualComponent` по сетевому состоянию.
- Пропсы: например `CampfireComponent._sounds` назначает `ApplyToPrefabs`.
- `Tools/Game/Battle/Apply Combat Sounds To Scenes` (`ApplyToScenes`) прописывает наборы в `_weaponSounds` сцен. **Без этого новый набор в игре не звучит.** Пункт открывает все build-сцены: после него переоткрыть сцену пользователя и вернуть две строки `repeatInterval` в DungeonScene.

## Порядок работы над новым звуком

1. Пользователь называет референс DaD (или категорию). Извлечь, измерить.
2. Рецепт(ы) → 10–12 дублей в `D:\DaD_Sounds\Generated\…`.
3. Локальная страница-подборщик для прослушивания (не artifact, см. [Правила работы](#/pipelines/workflow)). Пользователь выбирает.
4. Импорт выбранного в нужную папку `Assets/Game/Audio/…` по схеме имён `<category>_NN.wav`.
5. Запись в `s_sets` / `s_monsterSounds` / семейство `ItemDef.Sounds` → Build Combat Sounds → Apply Combat Sounds To Scenes.
6. Плей-тест.

Иногда пользователь разрешает «импорт без прослушивания». Тогда это явно пишется в отчёте.

**Источники:** memory: `sound-pipeline.md`, `footage-reference.md`, `new-weapon-pipeline-quirks.md`, `class-system.md`, `skeleton-mage-task.md`, `coin-purses.md` (index), `no-artifacts.md`; `.claude/skills/dad-sound-alike/SKILL.md`; `Assets/Game/Scripts/Editor/Battle/CombatSoundBuilder.cs` (меню); `Docs/07_Audio/`.
