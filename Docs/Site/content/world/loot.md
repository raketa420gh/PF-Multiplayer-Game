# Loot

## Categories
- Weapons
- Armor
- Consumables
- Materials
- Quest Items
- Currency
- Keys
- Artifacts
- Rare Items

## Sources
- Containers
- Chests
- Corpses
- NPCs
- Elites
- Mini-bosses
- Bosses
- Secrets
- Quests
- PvP kills

## Enemy Loot
Лут врага соответствует его лору (DD-016): таблица врага = лорная часть + универсальная часть.

**Универсальный лут** (любой враг): монеты, бинты, расходники, экипировка (разная), драгоценности.

| Enemy | Лорный лут (DD-016) | В коде (`DungeonContentBuilder.BuildLootTables`) |
|---|---|---|
| Skeleton Swordsman | Мечи | лута нет (снят 2026-12-02) |
| Skeleton Archer | Луки, стрелы | общий `Monster`, лорной части нет |
| Skeleton Crossbowman | Арбалеты, болты | общий `Monster`, лорной части нет |
| Skeleton Warrior | Мечи, щиты | `Warrior`: общий + мечи, щиты |
| Skeleton Mage | Посохи, книги заклинаний | `Mage`: общий + Magic Staff, Spellbook, Ancient Scroll |
| Flying Skull (в коде Flying Head) | — (только универсальный) | общий `Monster` |

Лут остальных мобов и точные числа — в карточках [PvE и мобы](#/world/pve); предметы — [Предметы](#/catalog/items).

## Rarity
Poor → Common → Uncommon → Rare → Epic → Legendary → Unique (`ItemRarity`)

### Шкала редкости (DD-042, решение пользователя 2026-12-14; в коде ещё не сделано)

| Редкость | Броня | Родной атрибут | Случайных аффиксов |
|---|---|---|---|
| Poor | — не решено | — | — |
| Common (белая) | база | 1 | 0 |
| Uncommon (зелёная) | +2 AR | 1 | 1 |
| Rare (синяя) | +4 AR | 2 | 1 |
| Epic | +6 AR | 3 | 2 |
| Legendary | +8 AR | 3 | 3 |
| Unique | — не решено | — | — |

- **Родной атрибут** — атрибут, присущий предмету (если он у предмета есть); его величина растёт с редкостью по таблице.
- **Урон оружия** растёт с редкостью «как в DaD» (точные шаги не сведены).
- **Украшения:** ожерелье + 4 кольца (`EquipSlot.Necklace`, `Ring1–4`).
- **Разрыв «легендарка против стартового набора»** не решён. Расчёт 2026-12-14 при текущем коде: легендарный латник (BiS Сила/Живучесть, ~350 AR) — урон ×1.5, физ. EHP ×2.8 (стартовый Mercenary умирает от 3 ударов Arming Sword, легендарного бьёт 13); ткань и кожа — EHP ×1.3. Ниже ~18 AR PDR отрицательный (голый −22%, Голытьба 11 AR −8%).

Сейчас в коде (`ItemAffixes`, `AdventurerStats`): аффиксов = редкость − Common (до 5), величина аффикса от редкости не зависит, +2 AR за ступень, урон оружия от редкости не растёт (подсказка это обещает).

## Generation
Source → Loot Table → Rarity Roll → Item Roll → Modifier Roll → Final Item

Как таблицы устроены в коде (`LootTableConfig.Roll`, контейнеры, трупы) — [Предметы и сохранение → лут и контейнеры](#/code/items#лут-и-контейнеры).
