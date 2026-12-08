# Multiplayer / Photon Fusion 2

Критический раздел проекта. Как сеть устроена в коде (запуск сессии, authority, RPC, приёмы репликации) — [Код → Сеть и сессии](#/code/network).

Нужно отдельно зафиксировать:
- topology;
- authority;
- simulation;
- input;
- prediction;
- replication;
- interest management;
- matchmaking;
- persistence boundary;
- security/anti-cheat.

Никакие экономические и inventory-critical решения не должны полагаться на недоверенный клиент.
