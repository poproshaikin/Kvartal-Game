# API сервера

Состояние на **2026-12-12**, коммит `0bb917e`. Источник правды — код: команды в `Server/JsonCommandReader.cs`,
снимки в `Sim/Snapshots/Snapshot.cs`. Если они разошлись с этим файлом, прав код; файл надо обновить.

## Подключение

- Сервер слушает порт 5080 (в тестах — 5099 или 5098, параметр `Urls=http://localhost:PORT`).
- `GET /map` — карта (JSON), `GET /areas` — районы (JSON).
- `ws://localhost:5080/ws` — WebSocket, всё остальное. Сообщения — JSON, имена полей в `camelCase`.
- Клиент шлёт **команды**, сервер шлёт **снимки**. Общего состояния нет.
- Игрок пока один (id 1); команды применяются от его имени. Банда (игрок 2) — компьютерный мозг внутри сервера.

## Команды (клиент → сервер)

Каждое сообщение — объект с полем `type` и полями команды. Неверные или лишние поля молча отбрасываются: если
команда «ничего не делает», сначала проверь имена полей.

| `type` | Поля | Что делает |
|---|---|---|
| `setSpeed` | `speed` | Скорость игры. Допустимы **0, 1, 3, 10, 30, 300**; любое другое значение молча игнорируется |
| `assign` | `person`, `route`, `resource`, `priority` | Назначить стоячую работу «носить по маршруту» |
| `deliver` | `person`, `to`, `resource`, `amount`, `priority`, `from`* | Разовая доставка; без `from` берёт из ближайшего подходящего |
| `repair` | `person`, `site`, `priority` | Чинить пункт, пока не заработает |
| `take` | `person`, `vehicle`, `priority` | Пойти и взять стоящую машину |
| `drive` | `person`, `vehicle`, `site`, `priority` | Отвезти машину к пункту и оставить в ~8 м от него; груз не трогает |
| `carry` | `person`, `resource`, `amount`, `priority`, `from` или `fromVehicle`, `to` или `toVehicle` | Перенести руками между пунктом и стоящей машиной |
| `leave` | `person` | Отпустить машину, как только она опустеет |
| `guard` | `person`, `site`, `priority` | Стоять на посту (стоячая работа) |
| `unassign` | `person`, `assignment` | Снять назначение по его id |
| `reaction` | `person`, `reaction` | Поведение при угрозе: `Give`, `Flee`, `Fight` |
| `move` | `people`, `x`, `y` | Приказ: идти в точку и стоять, пока не отпустят |
| `attack` | `people`, `target` | Приказ: бить этого человека (только чужого) |
| `run` | `people` | Приказ: бежать в штаб |
| `release` | `people` | Снять приказы |
| `placePost` | `x`, `y` | Поставить пост |
| `removePost` | `site` | Убрать пост (снимает и назначения на него) |
| `keep` | `site`, `keep` | Сколько человек должны оставаться на посту |

`*` — необязательное поле. `priority` — от 1, где 1 важнее всего. `people` — массив id (`[0, 1, 2]`), а у остальных
команд `person` — одно число; перепутать эти два поля легко, и команда тогда не сработает.

Приказы и реакция действуют только на своих людей (чужой id игнорируется).

## Снимок (сервер → клиент)

Один объект на тик (около 10 раз в секунду). Видно только то, что видит этот игрок.

| Поле | Что внутри |
|---|---|
| `tick`, `speed`, `actualSpeed`, `areaVersion` | Номер тика, заданная и фактическая скорость, версия районов |
| `people` | Все люди на карте: `id`, `x`, `y` (метры) |
| `sites` | Пункты: `id`, `kind`, `x`, `y`, `headquarters`, `produces`, `stock`, `capacity`, `daysLeft`, `residents`, `repair`, `needs`, `lit`, и у своих постов `guarding`, `keep` |
| `routes` | Маршруты: `id`, `from`, `to` |
| `workers` | Только **свои** люди, подробнее (см. ниже) |
| `communities` | Кварталы: `quarter`, `supplyPoint`, `influence`, `deeds` |
| `vehicles` | Машины: `id`, `kind`, `x`, `y`, `holder` (id водителя или `null`) |
| `hostiles` | Id людей других игроков (чтобы их рисовать по-другому) |

Поле `workers[]`: `id`, `cargo` (литры на человеке или в его машине), `idle` (причина простоя или `null`),
`repairing`, `onThreat`, `health`, `assignments[]`, и `danger`:
`threatened`, `fleeing`, `fighting`, `recovering`, `moving`, `holding`, `attacking`, `intercepting`, `toPost`,
`onPost`; `null`, когда всё спокойно.

`assignments[]`: `id`, `priority`, `resource`, и один из: `route` (носить), `from`/`to`/`amount` (разовая доставка),
`repair`, `vehicle` (с `to` — отвезти, без — взять), `post`, `fromVehicle`/`toVehicle` (вместо `from`/`to`, когда
конец переноса — машина). Склад машины в снимке пока не передаётся.

Скорости и позиции не сглаживаются: клиент сам интерполирует между снимками.

## Пример: подключиться из node

```js
const ws = new WebSocket('ws://localhost:5080/ws');
let last;
ws.onopen = () => {
  ws.send(JSON.stringify({ type: 'setSpeed', speed: 10 }));
  ws.send(JSON.stringify({ type: 'move', people: [0, 1], x: 100, y: 200 }));
};
ws.onmessage = (e) => { last = JSON.parse(e.data); };
setInterval(() => console.log(last?.tick, last?.workers.map(w => w.danger)), 5000);
```
