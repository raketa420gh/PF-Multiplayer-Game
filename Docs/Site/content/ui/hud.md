# HUD

## Required Information
- HP
- Заряды заклинаний и перезарядки навыков (стамины в игре нет)
- Currently equipped weapon/item
- Active hand / attack input context when needed
- Ammo
- Quest/objective
- Team status
- Interaction prompt
- Extraction state
- Important status effects

## Combat Feedback
HUD itself should remain minimal; combat readability primarily comes from first-person hands, weapon animation, audio and impact feedback.

Optional/contextual feedback:
- current weapon;
- block state;
- temporary block recovery / inability to block;
- combo continuation feedback, if testing shows it is necessary.

## Information Priority
1. Immediate survival
2. Combat state
3. Team state
4. Objectives
5. Navigation

## Навигация (в игре)
- **Миникарта** — справа внизу: окно 70 м вокруг игрока на пергаменте этажа, стрелка игрока в центре, под ней название текущего модуля, над ней часы этажа (`MinimapView`).
- **Карта M** — весь этаж: названия модулей, стрелка игрока, метки появившихся порталов (синие — выход; красные — спуск, их пока нет: этаж один), зона роя (`MapView`). Правила порталов и роя — [Эвакуация](#/world/extraction).
- **Карта — предмет** (DD-038): лежит в своём слоте 1×2, с ней ничего нельзя сделать; карту погибшего игрока можно украсть с трупа — его разведка открывается на вашей карте. [Инвентарь → Карта и кража карты](#/gameplay/inventory#карта-и-кража-карты).
- **Туман войны** (DD-035, `MapFogView`) лежит на обеих картах, как в Dark and Darker: этаж скрыт, пока игрок не прошёл рядом (12 м вокруг, мягкий край 4 м); открытое не закрывается. Туман личный — разведанное союзниками не открывается; сбрасывается с новой раскладкой этажа. Сквозь туман видны стрелка, порталы и зона роя; названия модулей на карте M — под туманом. В хабе карты нет.
