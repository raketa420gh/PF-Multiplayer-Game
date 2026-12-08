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

## Generation
Source → Loot Table → Rarity Roll → Item Roll → Modifier Roll → Final Item

Как таблицы устроены в коде (`LootTableConfig.Roll`, контейнеры, трупы) — [Предметы и сохранение → лут и контейнеры](#/code/items#лут-и-контейнеры).
