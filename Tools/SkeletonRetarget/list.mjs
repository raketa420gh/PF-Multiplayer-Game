// id | source | file | clip | category | title | weapon | flags(l loop, w walk ground, u under ground, p pose) | note
const K='KK',M='M2M',U1='UAL1',U2='UAL2',O='OUT';
export const L=[];
const a=(src,file,clip,cat,title,w='',f='',note='')=>L.push({src,file,clip,cat,title,w,f,note});
const sp=(c,...r)=>a(K,'Medium_Special',c,...r),me=(c,...r)=>a(K,'Medium_CombatMelee','Melee_'+c,...r),ra=(c,...r)=>a(K,'Medium_CombatRanged','Ranged_'+c,...r),
 ge=(c,...r)=>a(K,'Medium_General',c,...r),mb=(c,...r)=>a(K,'Medium_MovementBasic',c,...r),ma=(c,...r)=>a(K,'Medium_MovementAdvanced',c,...r),lg=(f,c,...r)=>a(K,'Large_'+f,c,...r),
 m=(c,...r)=>a(M,c,'',...r),u1=(c,...r)=>a(U1,'',c,...r),u2=(c,...r)=>a(U2,'',c,...r),o=(c,...r)=>a(O,c,'',...r);
// покой
sp('Skeletons_Idle','idle','Скелет стоит, покачивается','s','l','Сделана автором именно для скелетов');
o('Idle00','idle','Стойка скелета 1','s','l','Сделана для скелета');o('Idle01','idle','Стойка скелета 2','s','l','Сделана для скелета');o('Idle02','idle','Стойка скелета 3','s','l','Сделана для скелета');
u2('Zombie_Idle_Loop','idle','Зомби: стоит, руки висят','','l');m('zombie-idle-2','idle','Зомби: вторая стойка','','l');
m('idle-hurt','idle','Раненый, держится за бок','','l');m('tired-hunched','idle','Сгорбленный, тяжело дышит','','l');m('one-hand-weapon-idle','idle','Стойка с оружием в одной руке','s','l');
u1('Sword_Idle','idle','Боевая стойка с мечом','s','l');u2('Idle_Shield_Loop','idle','Стойка за щитом','ss','l');m('polearm-idle','idle','Стойка с древковым','spear','l');
me('2H_Idle','idle','Стойка с двуручным','2h','l');lg('CombatMelee','Melee_2H_Idle','idle','Тяжёлый: стойка с двуручным','2h','l','Риг крупного персонажа');lg('General','Idle_B','idle','Тяжёлый: осматривается','','l','Риг крупного персонажа');
ge('Idle_B','idle','Осматривается','','l');m('idle-shakeoff','idle','Встряхивается','','l');m('shiver','idle','Дрожь','','l','Можно наложить поверх других клипов');
ra('Bow_Idle','idle','Стойка с луком','bow','l');
// передвижение
sp('Skeletons_Walking','move','Походка скелета','s','lw','Сделана автором именно для скелетов');o('Walk00','move','Шаг скелета','s','lw','Сделан для скелета');o('Run00','move','Бег скелета','s','lw','Сделан для скелета');
u2('Zombie_Walk_Fwd_Loop','move','Зомби: шаг','','lw');m('zombie-walk-2','move','Зомби: шаг 2','','lw');m('zombie-walk-3','move','Зомби: шаг 3','','lw');m('zombie-run','move','Зомби: бег','','lw');
m('walk-injured','move','Хромает','','lw');m('drunk-walk','move','Шатается','','lw');m('walk-large','move','Тяжёлый широкий шаг','','lw');m('walk-stealth','move','Крадётся','','lw');m('walk-cautious','move','Осторожный шаг','','lw');
m('polearm-run','move','Бег с древковым','spear','lw');m('strafe-left','move','Боком влево','s','lw');m('strafe-right','move','Боком вправо','s','lw');
u1('Walk_Loop','move','Обычный шаг','s','lw');u1('Jog_Fwd_Loop','move','Лёгкий бег','s','lw');mb('Walking_B','move','Шаг с оружием','s','lw');mb('Walking_C','move','Медленный тяжёлый шаг','s','lw');mb('Running_B','move','Бег с оружием','s','lw');
ma('Walking_Backwards','move','Шаг назад','s','lw');ma('Running_HoldingBow','move','Бег с луком','bow','lw');ma('Running_HoldingRifle','move','Бег с арбалетом','xbow','lw');ma('Sneaking','move','Крадётся, согнувшись','','lw');ma('Crawling','move','Ползёт','','lw','Для скелета без ног');m('crawl','move','Ползёт на четвереньках','','lw');
lg('MovementBasic','Walking_A','move','Тяжёлый: шаг','2h','lw','Риг крупного персонажа');lg('MovementBasic','Running_A','move','Тяжёлый: бег','2h','lw','Риг крупного персонажа');
m('turn-left-90','move','Поворот на месте влево 90°','');m('turn-right-90','move','Поворот на месте вправо 90°','');m('turn-left-180','move','Разворот влево 180°','');
// одной рукой
o('Attack00','one','Удар скелета 1','s','','Сделан для скелета с топорами');o('Attack01','one','Удар скелета 2','s','','Сделан для скелета с топорами');o('Attack02','one','Удар скелета 3, в прыжке','s','a','Сделан для скелета с топорами');
me('1H_Attack_Chop','one','Рубящий сверху','s');me('1H_Attack_Slice_Diagonal','one','Диагональный','s');me('1H_Attack_Slice_Horizontal','one','Горизонтальный','s');me('1H_Attack_Stab','one','Укол','s');me('1H_Attack_Jump_Chop','one','Рубящий в прыжке','s','a','Высота прыжка уменьшена вдвое');
u1('Sword_Attack','one','Удар мечом с шагом','s');u2('Sword_Regular_A','one','Серия, удар A','s');u2('Sword_Regular_B','one','Серия, удар B','s');u2('Sword_Regular_C','one','Серия, удар C','s');u2('Sword_Regular_Combo','one','Серия A–B–C целиком','s');u2('Sword_Heavy_Combo','one','Тяжёлая серия','s');
m('one-hand-slash-combo','one','Серия из двух взмахов','s');m('dagger-stab','one','Тычок кинжалом','s');m('jump-attack','one','Удар в прыжке','s','a');m('weapon-draw','one','Достаёт оружие','s');
me('Dualwield_Attack_Chop','one','Два клинка: рубящий','dd');me('Dualwield_Attack_Slice','one','Два клинка: взмах','dd');me('Dualwield_Attack_Stab','one','Два клинка: укол','dd');m('dual-wield-combo','one','Два клинка: серия','dd');m('dual-wield-cross-slash','one','Два клинка: крест-накрест','dd');
lg('CombatMelee','Melee_1H_Slash','one','Тяжёлый: взмах','s','','Риг крупного персонажа');lg('CombatMelee','Melee_1H_Stab','one','Тяжёлый: укол','s','','Риг крупного персонажа');
// двуручные
me('2H_Attack_Chop','two','Двуручный: сверху','2h');me('2H_Attack_Slice','two','Двуручный: взмах','2h');me('2H_Attack_Stab','two','Двуручный: укол','2h');me('2H_Attack_Spin','two','Двуручный: с разворотом','2h');me('2H_Attack_Spinning','two','Двуручный: вращение','2h','l');
m('two-handed-horizontal-swing','two','Двуручный: горизонтальный','2h');m('two-handed-overhead-slam','two','Двуручный: удар в землю','2h');lg('CombatMelee','Melee_2H_Attack','two','Тяжёлый: двуручный удар','2h','','Риг крупного персонажа');lg('CombatMelee','Melee_2H_Slam','two','Тяжёлый: удар в землю','2h','','Риг крупного персонажа');
m('spear-thrust','two','Копьё: укол','spear');m('staff-combo','two','Посох: серия','spear');m('staff-spin','two','Посох: вращение','spear','l');m('spear-throw','two','Бросок копья','spear');
// без оружия
u2('Zombie_Scratch','claw','Зомби: удар когтями','');m('attack-ground-pound','claw','Бьёт кулаками в землю','');u2('Melee_Hook','claw','Крюк рукой','');me('Unarmed_Attack_Punch_A','claw','Удар рукой','');me('Unarmed_Attack_Kick','claw','Пинок','');lg('CombatMelee','Melee_Unarmed_Punch','claw','Тяжёлый: удар рукой','','','Риг крупного персонажа');lg('CombatMelee','Melee_Unarmed_Smash','claw','Тяжёлый: удар двумя руками','','','Риг крупного персонажа');u2('OverhandThrow','claw','Бросок предмета','','','Например, бросает кость');ge('Throw','claw','Бросок с замахом','');
// щит
me('Block','shield','Поднимает щит','ss');me('Blocking','shield','Держит щит','ss','l');me('Block_Hit','shield','Удар в щит','ss');me('Block_Attack','shield','Удар щитом','ss');u2('Shield_OneShot','shield','Толчок щитом','ss');u2('Shield_Dash','shield','Рывок со щитом','ss');u2('Idle_Shield_Break','shield','Щит отбит','ss');u2('Sword_Block','shield','Блок мечом','s');m('defend','shield','Закрывается','ss');m('weapon-block','shield','Блок оружием','s');
lg('CombatMelee','Melee_Block_Hit','shield','Тяжёлый: удар в щит','ss','','Риг крупного персонажа');lg('CombatMelee','Melee_Block_Attack','shield','Тяжёлый: удар щитом','ss','','Риг крупного персонажа');
// лук и арбалет
ra('Bow_Draw','range','Лук: натягивает','bow');ra('Bow_Aiming_Idle','range','Лук: целится','bow','l');ra('Bow_Release','range','Лук: выстрел','bow');ra('Bow_Draw_Up','range','Лук: натягивает вверх','bow');ra('Bow_Release_Up','range','Лук: выстрел вверх','bow');m('bow-pull','range','Лук: натягивает 2','bow');m('bow-pull-hold','range','Лук: держит 2','bow','l');m('bow-release','range','Лук: выстрел 2','bow');
ra('2H_Aiming','range','Арбалет: целится','xbow');ra('2H_Shoot','range','Арбалет: выстрел','xbow');ra('2H_Reload','range','Арбалет: перезарядка','xbow');ra('1H_Aiming','range','Ручной арбалет: целится','xbow');ra('1H_Shoot','range','Ручной арбалет: выстрел','xbow');ra('1H_Reload','range','Ручной арбалет: перезарядка','xbow');
// магия
ra('Magic_Spellcasting','magic','Читает заклинание','staff','l');ra('Magic_Spellcasting_Long','magic','Долгое чтение','staff');ra('Magic_Raise','magic','Поднимает посох','staff');ra('Magic_Shoot','magic','Выпускает заклинание','staff');ra('Magic_Summon','magic','Призыв','staff','','Подходит для призыва скелетов');
u1('Spell_Simple_Enter','magic','Каст рукой: начало','');u1('Spell_Simple_Idle_Loop','magic','Каст рукой: держит','','l');u1('Spell_Simple_Shoot','magic','Каст рукой: выпускает','');m('two-hand-blast','magic','Каст двумя руками','');m('power-burst','magic','Копит силу и взрывается','');m('levitate-entrance','magic','Взлетает','','an');m('levitate-idle','magic','Парит','','lan');
// реакции
o('Damage00','hit','Получил удар 1','s','','Сделана для скелета');o('Damage01','hit','Получил удар 2','s','','Сделана для скелета');ge('Hit_A','hit','Получил удар, лёгкий','s');ge('Hit_B','hit','Получил удар, сильный','s');u1('Hit_Chest','hit','Удар в грудь','');u1('Hit_Head','hit','Удар в голову','');u2('Hit_Knockback','hit','Отброшен назад','');m('dizzy','hit','Оглушён','','l');lg('General','Hit_A','hit','Тяжёлый: получил удар','2h','','Риг крупного персонажа');
// смерть
sp('Skeletons_Death','death','Скелет рассыпается','','','Сделана автором именно для скелетов');o('Dead00','death','Смерть скелета 1','s','','Сделана для скелета');o('Dead01','death','Смерть скелета 2','s','','Сделана для скелета');ge('Death_A','death','Падает на спину','');ge('Death_B','death','Оседает и падает','');u1('Death01','death','Падение 1','');m('death-a','death','Долгая смерть','');m('death-b','death','Падение 2','');m('death-c','death','Падение 3','');m('death-d','death','Падение 4','');lg('General','Death_A','death','Тяжёлый: падение','','','Риг крупного персонажа');
// пробуждение
sp('Skeletons_Inactive_Floor_Pose','rise','Поза: лежит кучей','','p','Неактивный скелет');sp('Skeletons_Awaken_Floor','rise','Встаёт с пола','','','Сделана автором именно для скелетов');sp('Skeletons_Awaken_Floor_Long','rise','Долго встаёт с пола','','','Сделана автором именно для скелетов');sp('Skeletons_Inactive_Standing_Pose','rise','Поза: стоит неактивный','','p','Неактивный скелет у стены');sp('Skeletons_Awaken_Standing','rise','Оживает стоя, спрыгивает','','a','Для скелетов. Высота прыжка уменьшена вдвое');sp('Skeletons_Death_Resurrect','rise','Собирается после смерти','','','Продолжает клип «Скелет рассыпается»');sp('Skeletons_Spawn_Ground','rise','Вылезает из земли','','u','Сделана автором именно для скелетов');
m('zombie-rise','rise','Зомби: вылезает из земли','','u');u2('LayToIdle','rise','Встаёт из положения лёжа','');m('sit-ground-idle','rise','Сидит на земле','','l','Спящий скелет у стены');
// угроза
sp('Skeletons_Taunt','taunt','Скелет дразнит, подпрыгивает','s','a','Для скелетов. Высота прыжка уменьшена вдвое');sp('Skeletons_Taunt_Longer','taunt','Скелет дразнит, долго','s','a','Для скелетов. Высота прыжка уменьшена вдвое');m('zombie-yell','taunt','Зомби: крик','');m('power-up','taunt','Напрягается','','l');
L.forEach(c=>{const n=(c.clip||c.file).replace(/^(Melee|Ranged)_/,'').toLowerCase().replace(/[^a-z0-9]+/g,'-');c.id=({KK:c.file.startsWith('Large')?'kkl':'kk',M2M:'m2m',UAL1:'ual1',UAL2:'ual2',OUT:'out'})[c.src]+'-'+n;});
if(new Set(L.map(c=>c.id)).size!==L.length)throw Error('dup id');
