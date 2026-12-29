# Combat Balance

Числа, общие для всего оружия. Урон, тайминги, досягаемость и Impact/Stability каждого оружия — в карточках [Оружия](#/catalog/weapons) (единственный источник, по `DungeonWeaponLibrary.cs`); правила — [Бой](#/gameplay/combat); статы и кривые брони — [Атрибуты](#/gameplay/attributes).

## Time To Kill
Цель не задана.

## Attack Chain
| Параметр | Значение | Где |
|---|---|---|
| Базовая скорость действий | ×0,525: удар и натяжение лука длятся `клип / (0,525 × Action Speed)` — примерно вдвое дольше клипа | `CombatConfig._baseActionSpeed` (`Configs/Battle/Combat.asset`) |
| Темп клипов из футажа DaD | 0,75 с клипа на 1 с футажа (0,0125 с на кадр 60 fps) | `DungeonWeaponLibrary.FootagePace` |
| Окно продолжения серии | от середины активной фазы до `ComboWindow.Close` из DaD × 0,75; у оружия без данных DaD — до 65% восстановления | `DungeonWeaponLibrary.s_chains` |
| Старт следующего удара | конец активной фазы + (`Attack.Transition` из DaD × 0,75), 0,03–0,43 с клипа; бленд 0,25 с | `MeleeAttackConfig._chainDelay`, `FighterAnimComponent.SwingFadeTime` |
| Пауза после последнего удара серии | 1 с | `WeaponConfig._comboCooldown` |
| Блок из удара | после половины восстановления | `CombatComponent.SimulateAttack` |
| Рипост | ×1,5 урона первого удара серии (кинжалы ×1,75, War Maul и Halberd ×1,25), ход ×0,85, Impact 4; ПКМ во время реакции блока, только после блока самим оружием | `Create…` в библиотеке, `CombatComponent.Simulate` |
| Смена оружия | доставание 0,5 с; перезарядка и смена идут по Handling Speed, не по Action Speed | `FighterAnimComponent.EquipDuration` |

## Block
Блок бинарный: 100% урона снято или полный урон, частичного блока нет.

| Параметр | Значение |
|---|---|
| Угол блока | нет, как в DaD: решает только хитбокс оружия или щита |
| Действует | с начала подъёма |
| Атакующий после блока | вне боя 1,267 с (Zweihander, Halberd 1,133 с); от стены — `DeflectDuration` 0,5–0,9 с |
| Подъём блока | 0,15–0,25 с клипа (Écu 0,15; Round Shield 0,18; лук 0,25) |
| Реакция блока Weak / Mid / Heavy (окно рипоста) | 0,45 / 0,90 / 1,30 с реального времени; Round Shield 0,4 / 0,8 / 1,2 |
| Стамина блока | нет — стамины в игре нет |

Скорость хода (`DungeonWeaponLibrary.s_guardMove`, значения из ассетов DaD; связка со щитом ходит как её щит):

| Оружие | В блоке | В реакции блока |
|---|---|---|
| Arming Sword, Falchion | ×0,75 | ×0,97 |
| Club, Morning Star, Flanged Mace | ×0,75 | ×0,90 |
| Zweihander, War Maul, Halberd, Magic Staff | ×0,70 | ×0,85 |
| Misericorde, Poniard | ×0,80 | ×0,99 |
| Spear, Pitchfork, Quarterstaff | ×0,65 | ×0,65 |
| Recurve Bow, Crossbow | ×0,70 | ×0,97 |
| Spellbook | ×0,70 | ×0,90 |
| Round Shield | ×0,75 | ×0,97 |
| Écu | ×0,65 | ×0,97 |

Шкала Impact / Stability — Impact Power / Impact Resistance из DaD (`DungeonWeaponLibrary.s_force`); пара со щитом бьёт Impact оружия и блокирует Stability щита (Round Shield 4, Écu 5).

## Damage
| Параметр | Значение | Где |
|---|---|---|
| Множитель зоны | голова ×1,5; торс ×1; ноги ×0,6 | `Configs/Battle/HitZones.asset` |
| Снижение урона бронёй и сопротивлением | по кривым, потолок 65% | `DungeonFormulas.MaxDamageReduction` |
| Защита головы шлемом | до 50% поверх брони | `AdventurerStats.MaxHeadshotReduction` |
| Падение | урон с 4 м: 8 за метр сверх порога; с 10 м — смерть | `DungeonConfig` |

## Stamina
Стамины нет (решение проекта).

## Test Scenarios
- Vertical attack vs correctly aligned shield.
- Vertical attack vs misaligned shield (blade reaches the body → full damage).
- Attack during block impact lockout.
- Right-hand one-handed weapon input mapping.
- Left-hand one-handed weapon input mapping.
- Two-handed weapon input mapping.
- Combo continuation at the edge of the allowed input window.
- Early/late combo input.
