# SkeletonRetarget

Собирает `Docs/Tasks/SkeletonAnimations/data/*.js`: переносит клипы CC0 на `Models/Monsters/Skeleton/Skeleton.fbx`.

- `list.mjs` — список клипов; `src.mjs` — чтение glb и FBX 6.1; `orig.mjs` — родные болванки паков;
- `rig.mjs` — исправленный риг скелета: веса, суставы, ровные стопы, кисти (`hands()`: костяшки, фаланги, жёсткая ладонь);
- `build.mjs` — перенос, постановка стоп через IK, выгрузка.

Запуск: `npm i`, затем `node build.mjs <папка> <корень репозитория>`. В `<папка>/dl` должны лежать распакованные паки из `D:\GameDevelopment\Content Packs`: `kkanim`, `outlaw`, `m2m/static/assets/human` (`animations`, `model.glb`).
