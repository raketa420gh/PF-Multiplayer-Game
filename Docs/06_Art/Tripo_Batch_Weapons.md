# Tripo-пачка: оружие из видеореференсов

Оружие из двух видео Dark and Darker, которого не было в игре (ночная задача «новые оружия из видеореференсов», `plan/sleeping-tasks`). Пока Tripo-модели нет, в игре стоит сгенерированный меш (`NewWeaponMeshes`, исходники и сверка с кадрами — `Docs/Tasks/NewWeapons/<Weapon>/`); строка ниже — на его замену.

## Как генерировать
- **Имя задания в студии = `Имя` из таблицы** (PascalCase). Бридж кладёт `Assets/TripoModels/<Имя>/`, приёмку делаю я (`Assets/Game/Models/Weapons/<Имя>/`, `BattleWeaponPrefabBuilder.BuildTripo`, толстое древко — `SlimHaft`).
- Сначала картинка, потом 3D по трём видам. Промпт картинки = промпт из таблицы + общий хвост:
  `, weapon asset for a realistic dark fantasy dungeon game, character sheet of one object in three orthographic views side by side: front view, left side view, back view, the weapon standing straight up, point or head at the top, same scale and alignment in every view, for 3D modeling, realistic PBR materials, worn and used, neutral grey background, even soft lighting, no shadows, no base, no hands, no text`
- 3D: multiview → 3D, текстура PBR 2K, рига нет. Стоя, остриём/головой вверх (+Y), лезвие/полотно — в плоскости фронтального вида.
- Топология — **Quad**, Face limit по колонке «Quads» строго. Прошлые модели оружия пришли 8–12k треугольников при просьбе 4–6k.
- «Размер» — реальная длина и ширина головы/клинка в метрах (по триангуляции видео 1); масштаб ставлю по длине, пропорции должны совпадать. Древко у кулака — не толще 3.5–4 см (иначе `SlimHaft`).

## Осталось сделать

| Имя | Промпт | Размер | Quads |
|---|---|---|---|
| Spear | long infantry spear, plain straight ash wood shaft, narrow leaf-shaped steel spearhead with a central ridge, two short lugs at the base of the blade swept back like barbs, iron socket with a collar ring and two nailed langets, small iron butt cap, worn leather grip wraps near the butt and at the middle | 2.40 длина, наконечник 0.41 до упоров, упоры 0.12, древко Ø3 см | 2k |
| Halberd | swiss halberd, long eight-sided wooden shaft clad in long iron langets on its upper half, iron butt cap, slender axe blade with a hollow cutting edge slanting up to a swept upper horn, short downward hooked back spike, long square top spike, square iron socket, a rivet in the blade | 1.98 длина, верхний шип 0.28, лезвие 0.14 по кромке, вынос 0.18, древко Ø3.2 см | 2.5k |
| Falchion | medieval falchion, broad single-edged straight-backed blade widening toward the end, the edge sweeping up in a hollow clip to a point on the line of the spine, simple iron cross guard with arms curved toward the blade, leather wrapped grip, flat disc wheel pommel | 1.0 длина, клинок 0.79, ширина 5→7 см, гарда 0.19 | 2k |
| Quarterstaff | plain wooden quarterstaff, a long natural pole of dark hardwood with gentle bends and knots, rounded ends, leather strap wound round it at two hand places, no metal | 1.80 длина, Ø4.2 см | 1.5k |
| FellingAxe | two-handed woodsman's felling axe, ONE broad single bit with a long curved cutting edge, a straight top with a slightly upturned toe and a long beard sweeping back to the eye, short flat block poll behind the eye, plain straight ash haft widening into a hooked flared butt, no wraps, worn steel | 1.21 длина, лезвие 0.26 по кромке, вынос 0.21, обух 0.06, древко Ø3.3 см | 2k |
