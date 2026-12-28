# Хаб «Копёр Ствола»

Страница встраивает макет хаба `Docs/02_Gameplay/HubMockup/index.html` (итерация 8, DD-040): план с ID станций, 3D-разрез, прогулка от первого лица, проверка маршрутов. Параметры макета идут после id страницы: `#/mockups/hub#m=walk&at=x,z,yaw,pitch`, `#/mockups/hub#check`, `#/mockups/hub#m=tour` (облёт), `&raw` — чистый блокаут без слоя оживления. Хеш макет читает при загрузке страницы.

Данные — `hub.js`, движок — `engine.js`; выгрузка в игру (итерация 8 ещё не выгружена) `node tools/export.js` → `export/hub.json`, дальше `Hub/Rebuild Hub From Mockup` в Unity — см. [Макеты → комнаты](#/pipelines/mockups).
