// Weapons of the comparison player. Videos: <id>/<motion>_new.webm (captured from the footage) and <id>/<motion>_old.webm
// (the animation that is in the game now); 60 fps, one video frame = one footage frame. hit = hitbox on [from, to).
const WEAPONS = [
  {
    id: 'flanged_mace', title: 'Flanged Mace', status: 'ждёт проверки',
    notes: [
      'Референс: видео 1, 9:11–9:50 (фронт, бок, верх с кадра 0 движения).',
      'Пропорции золотого скелета и нашего персонажа разные: сверять направления костей и положение в кадре, не длины.',
      '«До» — клипы, которые сейчас в игре (решатель руки, ноги из общей стойки, таз неподвижен).',
      'Атаки 2 и 3 в референсе начинаются с конечной позы предыдущего удара комбо, атака 1 и рипост — из стойки.',
      'Проходы камер в референсе расходятся до половины кадра: на самых быстрых кадрах удара оружие в одном из видов может опережать на полкадра.'
    ],
    motions: [
      { id: 'a1', title: 'Attack 1', frames: 100, hit: [43, 52], notes: ['Замах 717 мс (кадр 43), удар 150 мс — совпадает с карточкой из видео 2.'] },
      { id: 'a2', title: 'Attack 2', frames: 100, hit: [43, 54], notes: [] },
      { id: 'a3', title: 'Attack 3', frames: 112, hit: [44, 60], notes: [] },
      { id: 'rip', title: 'Riposte', frames: 87, hit: [27, 37], notes: [] }
    ]
  }
];
