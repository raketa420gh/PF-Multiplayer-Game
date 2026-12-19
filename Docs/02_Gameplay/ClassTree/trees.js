'use strict';
// Class trees of the mockup. Only what the game already has (catalog/class-*.md), re-laid as one tree per class.
// Node: [id, type, x, y, parent, branch, icon, English name, Russian name, text, ranks = 1]
//   type   w = weapon mastery (hexagon), p = perk (diamond), s = skill (square), m = spell / prayer (circle)
//   x, y   grid cell; y = 8 is the root row at the bottom, or, in a tree with `tiers`, the tier index (0 = roots)
//   parent id of the node that must be learned first; '' = root, learned at level 1
//   branch index in `branches`, -1 = root
//   icon   file in Docs/Site/assets/classes without .webp, or a weapon glyph name for type w
//   ranks  points the node takes; each rank is one point (a spell's rank 2 = +1 charge)
// Tree options: gate = ids of the first picks, nothing else opens until all of them are learned;
//   element = the element of every spell that stands outside the element branches;
//   tiers = character level that opens each row, with a point every level (rows are drawn as level bands).
const TREES = {
  archivist: {
    name: 'Archivist', ru: 'Архивариус', icon: 'Class_Archivist', spell: 'Заклинание',
    gate: ['fireball', 'lightning', 'iceshard'], gateText: 'после трёх первых заклинаний',
    element: { name: 'Тайнопись', color: '#d884c8' },
    tiers: [1, 2, 5, 10, 15, 20, 30],
    branches: [
      { name: 'Огонь', title: 'Пламенник', color: '#e0723a' },
      { name: 'Буря', title: 'Громовник', color: '#a58bf0' },
      { name: 'Стужа', title: 'Стужник', color: '#6cc3e6' },
      { name: 'Канон', title: '', color: '#cdbf96', common: true },
    ],
    nodes: [
      ['magic', 'w', 5, 0, '', -1, 'magic', 'Magic Implements', 'Магическое оружие', 'Книга заклинаний и магический посох. «Магическое» — отдельный признак предмета, а не тип оружия: боевой посох без магии сюда не входит, а любой новый магический предмет войдёт сразу.'],
      ['sm1', 's', 6, 0, '', -1, 'SpellMemoryI', 'Spell Memory I', '', 'Колесо на 5 заклинаний. Удерживай, чтобы выбрать слово; читается с книгой или посохом в руке.'],
      ['prickly', 'm', 7, 0, '', -1, 'PricklyWord', 'Prickly Word', 'Колючее слово', 'Колючий знак тайнописи: 18 магического урона. 6 зарядов.'],

      ['fireball', 'm', 1, 1, 'sm1', 0, 'Fireball', 'Fireball', 'Огненный шар', 'Взрыв в 2 м: 26 магического урона и горение на 3 с. 4 заряда.', 2],
      ['hotflame', 'p', 1, 2, 'fireball', 0, 'HotFlame', 'Hot Flame', 'Жаркое пламя', '+5% урона огнём за ранг (до +15%).', 3],
      ['wall', 'm', 1, 3, 'hotflame', 0, 'WallofFire', 'Wall of Fire', 'Огненная стена', 'Полоса огня 4 м на 6 с: 10 урона в секунду и горение тому, кто её пересечёт. 2 заряда.', 2],
      ['burnt', 'p', 0, 4, 'wall', 0, 'BurntHands', 'Burnt Hands', 'Обожжённые руки', 'Собственный огонь ранит тебя на 25% слабее за ранг (до 50%).', 2],
      ['smoulder', 'p', 2, 4, 'wall', 0, 'LongSmoulder', 'Long Smoulder', 'Долгое тление', 'Твоё горение длится на 1 с дольше за ранг (до +2 с).', 2],
      ['pyre', 'm', 1, 5, 'wall', 0, 'FuneralPyre', 'Funeral Pyre', 'Погребальный костёр', 'Метка 3 м под прицелом; через 1,5 с в неё бьёт столб огня на 50 магического урона. 1 заряд.'],
      ['fheat', 'p', 1, 6, 'pyre', 0, 'FuneralHeat', 'Funeral Heat', 'Погребальный жар', 'Враг, убитый твоим огнём, вспыхивает: 8 урона всем в 2 м.'],

      ['lightning', 'm', 6, 1, 'sm1', 1, 'Lightning', 'Lightning', 'Молния', 'Мгновенный разряд до 15 м: 24 магического урона. 5 зарядов.', 2],
      ['dryair', 'p', 6, 2, 'lightning', 1, 'DryAir', 'Dry Air', 'Сухой воздух', '+5% урона молнией за ранг (до +15%).', 3],
      ['chain', 'm', 6, 3, 'dryair', 1, 'ChainLightning', 'Chain Lightning', 'Цепная молния', 'Бьёт цель и перескакивает на 2 ближайших в 5 м, союзников тоже: 20 урона, слабее с каждым прыжком. 3 заряда.', 2],
      ['ironcalls', 'p', 5, 4, 'chain', 1, 'IronCalls', 'Iron Calls', 'Железо зовёт', '+10% урона молнией по целям в латах за ранг (до +20%).', 2],
      ['quickword', 'p', 7, 4, 'chain', 1, 'QuickWord', 'Quick Word', 'Быстрое слово', 'Заклинания молнии читаются на 5% быстрее за ранг (до 15%).', 3],
      ['thunder', 'm', 6, 5, 'chain', 1, 'Thunderstorm', 'Thunderstorm', 'Гроза', '4 м под прицелом: за 4 с четыре разряда по 22 урона в случайные точки. 1 заряд.'],
      ['longchain', 'p', 6, 6, 'thunder', 1, 'LongChain', 'Long Chain', 'Длинная цепь', 'Цепная молния прыгает ещё на одну цель.'],

      ['iceshard', 'm', 11, 1, 'sm1', 2, 'IceShard', 'Ice Shard', 'Ледяной осколок', '18 магического урона и замедление на 30% на 2 с. 6 зарядов.', 2],
      ['piercing', 'p', 11, 2, 'iceshard', 2, 'PiercingCold', 'Piercing Cold', 'Пробирающий холод', 'Твои замедления на 5% сильнее за ранг (до 15%).', 3],
      ['rime', 'm', 11, 3, 'piercing', 2, 'Rime', 'Rime', 'Изморозь', '3 м изморози под прицелом на 6 с: все в ней замедлены на 40%. 2 заряда.', 2],
      ['rimeskin', 'p', 10, 4, 'rime', 2, 'RimeontheSkin', 'Rime on the Skin', 'Иней на коже', '+5% к рейтингу брони за ранг (до +10%).', 2],
      ['brittle', 'p', 12, 4, 'rime', 2, 'Brittleness', 'Brittleness', 'Хрупкость', 'Замедленные тобой враги получают на 5% больше урона от всех за ранг (до 10%).', 2],
      ['shackles', 'm', 11, 5, 'rime', 2, 'FrozenShackles', 'Frozen Shackles', 'Стылые оковы', 'Цель под прицелом не может двигаться 1,5 с. 2 заряда.'],
      ['winter', 'p', 11, 6, 'shackles', 2, 'WinterMemory', 'Winter Memory', 'Зимняя память', '+1 заряд каждому заклинанию стужи.'],

      ['lantern', 'm', 3, 2, 'magic', 3, 'Lantern', 'Lantern', 'Светоч', 'Ставишь перед собой призрачный фонарь: 60 с он стоит на месте и светит вокруг магическим светом, как факел. 3 заряда.', 2],
      ['copyist', 'p', 3, 3, 'lantern', 3, 'NightCopyist', 'Night Copyist', '', 'Пока стоишь в свете своего Светоча, читаешь заклинания на 5% быстрее за ранг (до 10%).', 2],
      ['firmword', 'p', 4, 2, 'sm1', 3, 'FirmWord', 'Firm Word', 'Твёрдое слово', '+1 Духа за ранг (до +3).', 3],
      ['shoving', 'm', 4, 3, 'firmword', 3, 'ShovingWord', 'Shoving Word', 'Толкающее слово', 'Толчок вокруг себя: 8 урона всем в 3 м и отброс. 3 заряда.', 2],
      ['warding', 'm', 4, 4, 'shoving', 3, 'WardingWord', 'Warding Word', 'Ограждающее слово', 'Оберег на союзника под прицелом или на себя: поглощает 25 урона 12 с. 3 заряда.', 2],
      ['sm2', 's', 4, 5, 'warding', 3, 'SpellMemoryII', 'Spell Memory II', '', 'Второе колесо на 5 заклинаний. Занимает второй слот навыка (открывается на 10 уровне).'],
      ['wellread', 'p', 8, 2, 'sm1', 3, 'Well-Read', 'Well-Read', 'Начитанный', '+1 Знания за ранг (до +3).', 3],
      ['frugal', 'p', 8, 3, 'wellread', 3, 'FrugalWord', 'Frugal Word', 'Скупое слово', '5% шанс за ранг (до 10%), что заклинание не потратит заряд.', 2],
      ['recall', 's', 8, 5, 'frugal', 3, 'Reread', 'Recall', 'Припомнить', '5 с стоишь на месте и вспоминаешь слова — каждое заклинание получает один заряд. Книга не нужна: работает с любым магическим предметом и с пустыми руками. Откат 120 с.'],
      ['concentration', 's', 9, 3, 'magic', 3, 'Concentration', 'Concentration', 'Сосредоточение', 'Заклинания читаются на 20% быстрее 10 с. Откат 60 с. Слот навыка E открывается на 10 уровне.'],
      ['shortstep', 'm', 9, 4, 'concentration', 3, 'ShortStep', 'Short Step', 'Короткий шаг', 'Мгновенный шаг на 6 м по взгляду, до первой преграды. 2 заряда.', 2],
    ],
  },

  mercenary: {
    name: 'Mercenary', ru: 'Наёмник', icon: 'Class_Mercenary', spell: 'Навык',
    branches: [
      { name: 'Щит', title: 'Щитоносец', color: '#6cc3e6' },
      { name: 'Клинок', title: 'Рубака', color: '#e0723a' },
      { name: 'Знамя', title: 'Командир', color: '#8fcf7a' },
    ],
    nodes: [
      ['shield', 'w', 6.5, 8, '', -1, 'shield', 'Shields', 'Щиты', 'Владение щитами: Écu, Round Shield.'],
      ['sword', 'w', 8, 8, '', -1, 'sword', 'Swords', 'Мечи', 'Владение мечами: Arming Sword, Viking Sword, Zweihander.'],
      ['secondwind', 's', 9.5, 8, '', -1, 'SecondWind', 'Second Wind', 'Второе дыхание', 'Восстанавливает 40% здоровья за 12 с. Один заряд, возвращается отдыхом у костра.'],

      ['hardened', 'p', 5.6, 7, 'shield', 0, 'Hardened', 'Hardened', 'Закалённый', '+10% к максимальному здоровью.'],
      ['steady', 'p', 4.7, 6, 'hardened', 0, 'SteadyStance', 'Steady Stance', 'Твёрдая стойка', 'Блок замедляет вдвое меньше и поднимается на 20% быстрее.'],
      ['headdown', 'p', 5.85, 5.3, 'steady', 0, 'HeadDown', 'Head Down', '', '+20% к снижению урона от стрел, болтов и метательного оружия.'],
      ['bash', 's', 3.8, 5, 'steady', 0, 'ShieldBash', 'Shield Bash', 'Удар щитом', 'Удар щитом на месте: 8 урона всем перед тобой и короткий отброс. Нужен щит. Откат 16 с.'],
      ['readyagain', 'p', 4.95, 4.3, 'bash', 0, 'ReadyAgain', 'Ready Again', '', '+15% к восстановлению перезарядки: навыки возвращаются раньше.'],
      ['counter', 'p', 2.9, 4, 'bash', 0, 'Counterblow', 'Counterblow', 'Ответный удар', 'После заблокированного удара 2 с атакуешь на 25% быстрее.'],
      ['brace', 's', 2, 3, 'counter', 0, 'Brace', 'Brace', '', '6 с ни один удар не пробивает блок, блок не замедляет, а заблокированный удар отбрасывает атакующего. Нужен щит. Откат 30 с.'],
      ['heavybones', 'p', 1.1, 2, 'brace', 0, 'HeavyBones', 'Heavy Bones', 'Тяжёлая кость', 'Тебя ничто не может отбросить.'],
      ['platehabit', 'p', 5, 8, 'shield', 0, 'PlateHabit', 'Plate Habit', 'Привычка к латам', 'Тяжёлая броня замедляет вдвое меньше.'],
      ['grit', 's', 3.5, 8, 'platehabit', 0, 'GritYourTeeth', 'Grit Your Teeth', 'Стиснуть зубы', '+15 п. к снижению физического урона на 6 с. Откат 60 с.'],

      ['quick', 'p', 8, 7, 'sword', 1, 'QuickHands', 'Quick Hands', 'Быстрые руки', '+5% к скорости действий.'],
      ['axe', 'w', 6.85, 6.35, 'quick', 1, 'axe', 'Axes', 'Топоры', 'Владение топорами: Battle Axe.'],
      ['shoulder', 's', 8, 6, 'quick', 1, 'ShoulderBlow', 'Shoulder Blow', 'Удар с плеча', 'Следующий удар оружием в течение 10 с получает +40% к бонусу физического урона. Откат 20 с.'],
      ['mace', 'w', 9.15, 5.35, 'shoulder', 1, 'mace', 'Maces', 'Булавы', 'Владение булавами: Morning Star, Flanged Mace, War Maul.'],
      ['onslaught', 'p', 8, 5, 'shoulder', 1, 'Onslaught', 'Onslaught', 'Натиск', 'Каждый удар подряд по одному врагу ускоряет атаки на 5%, до 25%.'],
      ['crossbow', 'w', 6.85, 4.35, 'onslaught', 1, 'crossbow', 'Crossbows', 'Арбалеты', 'Владение арбалетами.'],
      ['fury', 's', 8, 4, 'onslaught', 1, 'Fury', 'Fury', 'Ярость', '8 с атакуешь на 20% быстрее и двигаешься на 5% быстрее, но теряешь 10 п. снижения физического урона. Откат 45 с.'],
      ['lightstep', 'p', 8, 3, 'fury', 1, 'LightStep', 'Light Step', 'Лёгкий шаг', '+15 к скорости передвижения, пока на тебе нет лат.'],
      ['anysharp', 'p', 8, 2, 'lightstep', 1, 'AnythingSharp', 'Anything Sharp', 'Чем попало', 'Можешь сражаться любым оружием: ограничение класса снято.'],

      ['overhere', 's', 10.4, 7, 'secondwind', 2, 'OverHere', 'Over Here!', '', 'Монстры в 8 м идут на тебя 4 с; все враги в 8 м 6 с наносят на 10% меньше физического урона. Откат 30 с.'],
      ['longbreath', 'p', 11.3, 6, 'overhere', 2, 'LongBreath', 'Long Breath', '', '+25% к длительности усилений и боевых кличей.'],
      ['hold', 's', 12.2, 5, 'longbreath', 2, 'HoldtheLine', 'Hold the Line!', '«Держать строй!»', 'Ты и союзники в 8 м: +15 п. к снижению физического и магического урона на 8 с. Откат 40 с.'],
      ['voice', 'p', 13.1, 4, 'hold', 2, 'Voice', 'Voice', 'Голос', 'Боевые кличи достают на 50% дальше.'],
      ['charge', 's', 14, 3, 'voice', 2, 'Charge', 'Charge!', '«В атаку!»', 'Ты и союзники в 8 м 8 с атакуете на 10% быстрее. Откат 40 с.'],
      ['banner', 's', 14.9, 2, 'charge', 2, 'Banner', 'Banner', 'Знамя', 'Втыкаешь знамя на 20 с: союзники в 5 м получают +3 ко всем атрибутам. Откат 60 с.'],
      ['underbanner', 'p', 11, 8, 'secondwind', 2, 'UndertheBanner', 'Under the Banner', 'Под знаменем', 'Союзники в 6 м получают +15 брони.'],
      ['example', 'p', 12.5, 8, 'underbanner', 2, 'SettheExample', 'Set the Example', 'Пример для отряда', 'Ты и союзники в 6 м двигаетесь на 2,5% быстрее.'],
      ['order', 'p', 14, 8, 'example', 2, 'BattleOrder', 'Battle Order', 'Боевой порядок', 'Союзники в 6 м получают +5 физической и +5 магической силы.'],
    ],
  },

  confessor: {
    name: 'Confessor', ru: 'Духовник', icon: 'Class_Confessor', spell: 'Молитва',
    branches: [
      { name: 'Лазарет', title: 'Лазаретник', color: '#8fcf7a' },
      { name: 'Кара', title: 'Каратель', color: '#e6c55a' },
      { name: 'Тьма', title: 'Безбожник', color: '#a58bf0' },
    ],
    nodes: [
      ['minor', 'm', 5.2, 8, '', -1, 'MinorHealing', 'Minor Healing', 'Малое исцеление', 'Союзник под прицелом до 10 м или ты: сразу 15 здоровья. 4 заряда.'],
      ['pmem', 's', 6.6, 8, '', -1, 'PrayerMemory', 'Prayer Memory', '', 'Колесо на 5 молитв. Удерживай, чтобы выбрать молитву; читается с книгой или посохом в руке.'],
      ['cmace', 'w', 8, 8, '', -1, 'mace', 'Maces', 'Булавы', 'Владение булавами: Morning Star, Flanged Mace.'],
      ['cshield', 'w', 9.4, 8, '', -1, 'shield', 'Shields', 'Щиты', 'Владение щитами: Round Shield.'],
      ['cmagic', 'w', 10.8, 8, '', -1, 'magic', 'Magic Implements', 'Магическое оружие', 'Книга и магический посох: без них молитвы не читаются. «Магическое» — признак предмета, а не тип оружия.'],

      ['warm', 'p', 4.5, 7, 'minor', 0, 'WarmHands', 'Warm Hands', 'Тёплые руки', '+5 к бонусному лечению каждой лечащей молитвы.'],
      ['htouch', 'm', 3.8, 6, 'warm', 0, 'HealingTouch', 'Healing Touch', 'Целебное касание', 'Держи ПКМ: кладёшь руки на союзника в 1,5 м и лечишь его на 2% здоровья в секунду, стоя на месте. 2 заряда.'],
      ['blessing', 'm', 4.95, 5.3, 'htouch', 0, 'Blessing', 'Blessing', 'Благословение', 'Союзник под прицелом или ты: +2 ко всем атрибутам на 30 с. 2 заряда.'],
      ['patience', 'p', 3.1, 5, 'htouch', 0, 'Patience', 'Patience', 'Терпение', '+1 заряд лечащим молитвам.'],
      ['transf', 'm', 2.4, 4, 'patience', 0, 'Transfusion', 'Transfusion', 'Переливание', 'Союзник в 10 м получает 30 здоровья, ты отдаёшь 15 своего. 3 заряда.'],
      ['splint', 'm', 3.55, 3.3, 'transf', 0, 'Splint', 'Splint', 'Шина', 'С союзника или с тебя спадают замедления и обездвиживание, 8 с новые не действуют. 2 заряда.'],
      ['shared', 'p', 1.7, 3, 'transf', 0, 'SharedLight', 'Shared Light', '', 'Когда лечишь союзника, лечишь и себя на своё бонусное лечение.'],
      ['circle', 'm', 1, 2, 'shared', 0, 'CircleofIntercession', 'Circle of Intercession', 'Круг заступничества', 'Круг 3 м вокруг тебя на 6 с: союзники в нём лечат 4 здоровья в секунду. 2 заряда.'],
      ['lastrites', 'p', 0.3, 1, 'circle', 0, 'LastRites', 'Last Rites', 'Последний обряд', '+5 к бонусному лечению по целям ниже 25% здоровья.'],
      ['cleanc', 'p', 3.7, 8, 'minor', 0, 'CleanConscience', 'Clean Conscience', '', '+20% к сопротивлению дебаффам: вредные эффекты на тебе кончаются раньше.'],
      ['absol', 's', 2.3, 8, 'cleanc', 0, 'Absolution', 'Absolution', 'Отпущение', 'Снимает замедление, горение, яд и проклятие с тебя и союзников в 3 м. Откат 45 с.'],

      ['rest', 'm', 6.6, 7, 'pmem', 1, 'Rest', 'Rest', 'Упокой', 'Удар светом по цели до 15 м: 11 магического урона, по нежити вдвое больше. 5 зарядов.'],
      ['holylight', 'm', 6.6, 6, 'rest', 1, 'HolyLight', 'Holy Light', '', 'Тёплый шар света висит над точкой под прицелом до 15 м 60 с. 2 заряда.'],
      ['requiem', 'p', 6.6, 5, 'holylight', 1, 'Requiem', 'Requiem', 'Отпевание', 'Нежить наносит тебе на 25% меньше урона.'],
      ['holybolt', 'm', 6.6, 4, 'requiem', 1, 'HolyBolt', 'Holy Bolt', '', 'Снаряд света: 15 магического урона, нежить отбрасывает. 4 заряда.'],
      ['bind', 'm', 6.6, 3, 'holybolt', 1, 'Bind', 'Bind', '', 'Цель под прицелом до 15 м не может сделать шаг 1,5 с. 2 заряда.'],
      ['heavyhand', 'p', 8, 7, 'cmace', 1, 'HeavyHand', 'Heavy Hand', 'Тяжёлая рука', '+10% урона дробящим оружием.'],
      ['hallowed', 's', 8, 6, 'heavyhand', 1, 'HallowedWeapon', 'Hallowed Weapon', 'Освящённое оружие', '7 с удары оружием наносят ещё 6 магического урона светом, по нежити вдвое больше. Откат 28 с.'],
      ['strength', 'p', 8, 5, 'hallowed', 1, 'StrengthofFaith', 'Strength of Faith', 'Крепость веры', '+5 Силы, −2 Знания.'],
      ['sentence', 'm', 8, 4, 'strength', 1, 'Sentence', 'Sentence', 'Приговор', 'Следующий удар оружием в течение 10 с оглушает на 1 с. 3 заряда.'],
      ['wrath', 'p', 8, 3, 'sentence', 1, 'RighteousWrath', 'Righteous Wrath', 'Праведный гнев', 'После полученного физического урона следующая атака оружием наносит на 15% больше (не чаще раза в 12 с).'],
      ['bonebreaker', 'p', 9.15, 2.3, 'wrath', 1, 'BoneBreaker', 'Bone Breaker', '', 'Удары оружием по нежити наносят на 15% больше физического урона.'],
      ['lightcath', 'm', 8, 2, 'wrath', 1, 'LightoftheCathedral', 'Light of the Cathedral', 'Свет Собора', 'Вспышка 3 м вокруг тебя: 18 урона светом; нежить получает вдвое и замедляется на 20% на 2 с. 2 заряда.'],
      ['vest', 'p', 9.4, 7, 'cshield', 1, 'IronVestments', 'Iron Vestments', '', 'Можешь носить латы.'],
      ['scourge', 'p', 9.4, 6, 'vest', 1, 'Scourge', 'Scourge', 'Бичевание', 'Получаешь на 3 урона меньше от любого источника, но не меньше 1.'],

      ['firmfaith', 'p', 11.6, 7, 'cmagic', 2, 'FirmFaith', 'Firm Faith', 'Твёрдая вера', '+5 Духа, −2 Силы.'],
      ['curse', 'm', 12.3, 6, 'firmfaith', 2, 'Curse', 'Curse', 'Проклятие', 'Цель под прицелом: −3 ко всем атрибутам на 10 с, и она проклята. 2 заряда.'],
      ['lingering', 'p', 13, 5, 'curse', 2, 'LingeringCurse', 'Lingering Curse', '', 'Твои проклятия длятся на 50% дольше.'],
      ['darkbolt', 'm', 13.7, 4, 'lingering', 2, 'DarkBolt', 'Dark Bolt', '', 'Снаряд тьмы: 18 магического урона, по проклятым в полтора раза больше. 3 заряда.'],
      ['louder', 'p', 12.55, 3.3, 'darkbolt', 2, 'LouderintheDark', 'Louder in the Dark', 'Громче во тьме', 'Пока здоровья меньше половины, молитвы наносят на 15% больше урона.'],
      ['rot', 'p', 14.4, 3, 'darkbolt', 2, 'Rot', 'Rot', 'Порча', 'Проклятые тобой враги теряют 10% физического и 10% магического снижения урона.'],
      ['wither', 'm', 15.1, 2, 'rot', 2, 'Wither', 'Wither', 'Иссушение', 'Цель до 15 м теряет 24 здоровья за 6 с; ты лечишься на половину нанесённого. 3 заряда.'],
      ['contagion', 'p', 15.8, 1, 'wither', 2, 'Contagion', 'Contagion', '', 'Когда убиваешь проклятого врага, проклятие перескакивает на ближайшего врага в 6 м.'],
      ['pilgrim', 'p', 12.3, 8, 'cmagic', 2, 'Pilgrim', 'Pilgrim', 'Паломник', 'Книга или посох в руках замедляют ходьбу вдвое меньше.'],
      ['psalm', 's', 13.7, 8, 'pilgrim', 2, 'PsalmbyHeart', 'Psalm by Heart', 'Псалом наизусть', 'Следующая молитва в течение 10 с читается мгновенно. Откат 45 с.'],
    ],
  },

  huntsman: {
    name: 'Huntsman', ru: 'Ловчий', icon: 'Class_Huntsman', spell: 'Навык',
    branches: [
      { name: 'Выстрел', title: 'Стрелок', color: '#e0723a' },
      { name: 'След', title: 'Следопыт', color: '#8fcf7a' },
      { name: 'Капкан', title: 'Капканщик', color: '#6cc3e6' },
    ],
    nodes: [
      ['xbow', 'w', 7.2, 8, '', -1, 'crossbow', 'Crossbows', 'Арбалеты', 'Владение арбалетами.'],
      ['hsword', 'w', 8.8, 8, '', -1, 'sword', 'Swords', 'Мечи', 'Владение мечами: Arming Sword на крайний случай.'],
      ['exhale', 's', 8, 7, '', -1, 'Exhale', 'Exhale', 'Выдох', 'Следующий выстрел в течение 10 с наносит на 50% больше урона. Откат 30 с.'],

      ['knack', 'p', 6.2, 7, 'xbow', 0, 'Knack', 'Knack', 'Сноровка', 'Натягиваешь лук и заряжаешь арбалет на 15% быстрее.'],
      ['taut', 'p', 5.3, 6, 'knack', 0, 'TautString', 'Taut String', 'Тугая тетива', '+15% урона оружием дальнего боя.'],
      ['cleankill', 'p', 6.45, 5.3, 'taut', 0, 'CleanKill', 'Clean Kill', '', '+10% урона дальних попаданий в голову.'],
      ['ap', 's', 4.4, 5, 'taut', 0, 'Armor-Piercing', 'Armor-Piercing', 'Бронебойный', 'Следующий выстрел в течение 10 с игнорирует броню. Откат 40 с.'],
      ['steadyhand', 'p', 5.55, 4.3, 'ap', 0, 'SteadyHand', 'Steady Hand', 'Твёрдая рука', '+3 Проворства.'],
      ['longshot', 'p', 3.5, 4, 'ap', 0, 'LongShot', 'Long Shot', 'Дальний бой', 'Выстрелы бьют сильнее с расстоянием, до +20% на 20 м и дальше.'],
      ['pindown', 's', 2.6, 3, 'longshot', 0, 'PinDown', 'Pin Down', 'Пригвоздить', 'Следующий выстрел в течение 10 с замедляет цель на 40% на 3 с. Откат 30 с.'],
      ['finishing', 'p', 1.7, 2, 'pindown', 0, 'FinishingShot', 'Finishing Shot', 'Добор', '+20% урона по целям ниже 30% здоровья.'],
      ['bow', 'w', 5.7, 8, 'xbow', 0, 'bow', 'Bows', 'Луки', 'Владение луками: Recurve Bow.'],
      ['quiver', 's', 4.2, 8, 'bow', 0, 'FullQuiver', 'Full Quiver', 'Полный колчан', '8 с натягиваешь лук и заряжаешь арбалет на 30% быстрее. Откат 60 с.'],

      ['forest', 'p', 8, 6, 'exhale', 1, 'ForestHardened', 'Forest Hardened', 'Лесная закалка', '+3 Ловкости.'],
      ['beast', 'p', 9.15, 5.3, 'forest', 1, 'BeastHabit', 'Beast Habit', 'Звериная повадка', '+10% урона по монстрам (не по игрокам).'],
      ['catseye', 'p', 8, 5, 'forest', 1, 'CatsEye', "Cat's Eye", 'Кошачий глаз', 'Твой факел светит на 50% дальше.'],
      ['flare', 's', 8, 4, 'catseye', 1, 'FlareArrow', 'Flare Arrow', 'Осветительная стрела', 'Следующий выстрел в течение 10 с горит там, где упал, и светит как факел 15 с. Откат 30 с.'],
      ['trapsense', 'p', 6.85, 3.3, 'flare', 1, 'TrapSense', 'Trap Sense', 'Глаз на ловушки', 'Ловушки ранят тебя на 50% слабее.'],
      ['vein', 'p', 8, 3, 'flare', 1, 'VeinExpert', 'Vein Expert', 'Знаток жилы', 'Обыскиваешь сундуки и тела на 30% быстрее.'],
      ['tracking', 's', 8, 2, 'vein', 1, 'Tracking', 'Tracking', 'Выслеживание', '8 с видишь силуэты врагов сквозь стены в 15 м. Откат 60 с.'],
      ['mark', 'p', 8, 1, 'tracking', 1, 'HuntersMark', "Hunter's Mark", 'Метка', 'Твои попадания метят цель на 5 с: все наносят по ней на 10% больше урона.'],

      ['lean', 'p', 9.8, 7, 'hsword', 2, 'LeanWinters', 'Lean Winters', '', '+3 Живучести.'],
      ['trap', 's', 10.7, 6, 'lean', 2, 'HuntingTrap', 'Hunting Trap', 'Капкан', 'Капкан под ноги: первый наступивший получает 15 урона и не может двигаться 2 с. До 2 сразу. Откат 20 с.'],
      ['jaws', 'p', 11.6, 5, 'trap', 2, 'HeavyJaws', 'Heavy Jaws', 'Тяжёлые челюсти', 'Капкан держит на 1 с дольше.'],
      ['ironstock', 'p', 10.45, 4.3, 'jaws', 2, 'IronStock', 'Iron Stock', 'Запас железа', '+1 капкан на земле одновременно.'],
      ['net', 's', 12.5, 4, 'jaws', 2, 'HuntingNet', 'Hunting Net', 'Ловчая сеть', 'Сеть с грузами: тот, в кого попала, замедлен на 50% на 3 с. Откат 40 с.'],
      ['poison', 'p', 13.4, 3, 'net', 2, 'PoisonedTeeth', 'Poisoned Teeth', 'Отравленные зубья', 'Наступивший в твой капкан отравлен на 4 с.'],
      ['prey', 'p', 14.3, 2, 'poison', 2, 'PreyintheSnare', 'Prey in the Snare', 'Добыча в силке', '+15% урона по обездвиженным и замедленным целям.'],
      ['spear', 'w', 10.3, 8, 'hsword', 2, 'spear', 'Spears', 'Копья', 'Владение копьями.'],
    ],
  },
};
