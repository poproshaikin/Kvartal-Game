# Формат карты kvartal (версия 1)

Каждая карта — папка `maps/<id>/`:

| файл | что это |
|---|---|
| `source.json` | откуда брать карту: границы (lon/lat), отступ, путь к выгрузке OSM. Пишется руками. |
| `map.json` | игровая карта. Генерируется: `python tools/osm_import.py maps/<id>` |
| `preview.png` | картинка для проверки: `python tools/map_preview.py maps/<id>` |

Новая карта = новая папка с `source.json` + запуск импортёра.

## source.json
```json
{ "id": "rusanovka-north", "name": "...", "level": "block",
  "bbox": [lon_min, lat_min, lon_max, lat_max], "margin_m": 30,
  "raw": "data/raw/rusanovka.osm.json",
  "generate": { "trees": { "spacing": 7 } } }
```
`generate` — что дорисовать процедурно, чего нет в OSM (`tools/decorate.py`). Сейчас только деревья:
аллеи вдоль улиц и группы во дворах; детерминированно (одна и та же карта — те же деревья).
`battle` — раскладка режима «Бой» (`tools/battle_layout.py`), всё необязательно:
```json
"battle": { "spawns": {"0": "south", "1": "north"}, "spawnDepth": 60,
            "keyPoints": { "count": 5, "minSpacing": 150, "edgeClearance": 140,
                           "manual": [{"name": "Гаражи у школы", "lon": 30.594, "lat": 50.441, "r": 30}],
                           "manualOnly": false } }
```
Ключевые точки генерируются: перекрёстки названных улиц, школы/детсады/общественные здания, гаражные массивы;
ручные из `manual` добавляются (при `manualOnly` — только они). Итоговое число точек нечётное (при чётном
наименее важная сгенерированная отбрасывается; `"allowEven": true` — отключить), чтобы не было ничьей по точкам.
Точки делятся честно: ближе к спавну каждой стороны — не больше `count // 2`, остальные «посередине» (разница
расстояний до спавнов меньше `midShare` = 5% расстояния между спавнами); `"balance": false` — отключить. Спавны — полосы у краёв того участка суши,
где центр карты (мосты не считаются: остров остаётся островом).

`level` — уровень игры: `block` (микрорайон, каждый боец), позже `district`, `city`.
Если файла `raw` нет, импортёр его получает:
- `"pbf": "data/raw/geofabrik/ukraine.osm.pbf"` — вырезает рамку из региональной выгрузки
  (https://download.geofabrik.de/europe/ukraine.html, скачать один раз; нужен `pip install osmium`);
- без `pbf` — одним запросом к Overpass, только для небольшого участка (до ~25 км²). Большие районы
  кусками из Overpass не качаем: публичный сервер не для этого.
`"clip": "left-of-dnipro"` — оставить только сушу левее Днепра (для карты всего Левого берега).

## map.json
Координаты — **метры**, начало в северо-западном углу, **x на восток, y на юг** (как на экране).
Точность 0,1 м. Полигон — `outer: [[x,y],...]` (без повтора первой точки) и необязательные `holes`.

```
format: "kvartal-map", version: 1, id, name
size: {w, h}               размер карты, м
origin: {lon, lat}         географическая точка (0,0)
attribution                обязательно показывать в игре
buildings[]  id, class, osmType, levels, height (м), levelsSource ("osm" | "default"),
             climbable (можно залезть на крышу), enterable (интерьеры — пока всегда false),
             name?, address?, use? (для чего, если класс не говорит — угадано по тегам, названию, земле и соседям:
             warehouse, shop, mall, canteen, office, admin, bank, post, culture, hotel, factory, workshop, medical,
             school, kindergarten, college, dorm, garage, carservice, station, power, boiler, waterworks, religious,
             sport, unfinished, utility),
             outer, holes?
roads[]      id, class, osmType, width (м), vehicles (может ли ехать техника), line [[x,y],...],
             name?, lanes?, maxSpeed?, oneway?, surface?, bridge?, tunnel?, layer?
barriers[]   id, kind (fence|wall|retaining_wall|hedge|guard_rail), type, height, heightSource ("osm" | "default"),
             blocksSight, cover (none|light|hard), cross (step|climb|push|no), line
areas[]      id, kind, outer, holes?   (отсортированы в порядке отрисовки)
objects[]    kind (entrance|gate|tree), x, y; у деревьев r — радиус кроны, м; generated: true — сгенерировано
rails[]      id, kind (rail | subway | tram), line, service? (siding | yard | spur | crossover), bridge?, embedded?
             — пути: один путь = одна линия; в тоннелях не берутся
labels[]     kind (district | quarter | locality | island | water | park | square | metro | rail | landmark), name, x, y, size?
             — подписи местности из OSM (place=*, станции, водоёмы, парки, больницы/вузы/ТЦ/рынки)
pois[]       kind, x, y, name?, area? (м², если это здание или участок), ref? (id здания/участка OSM)
             — места для экономики кампании: pharmacy, hospital, clinic, fuel, food, market, mall, hardware,
               workshop (автосервис, сварка), water (колонка, скважина), police, fire_station, works (завод),
               power_plant, substation
quarters[]   id, x, y (точка внутри), area (м²), pop (жители), name? (район), outer
             — `tools/quarters.py`: застроенная земля (жильё, школы, больницы, магазины, ~90 м вокруг; без гаражей
               и промки) между крупными улицами, ж/д и водой; людные
               поделены по внутренним проездам до ~1000 жителей (больше — только когда столько живёт в одном
               доме); где никто не живёт, кварталов нет; население — оценка по площади этажей. Один квартал — одна
               община
keyPoints[]  id (буква), name, kind, x, y, r (радиус зоны, м), manual?
spawns[]     team, edge, rect [x0, y0, x1, y1]
```

Классы зданий: `residential` (панельки), `house`, `school`, `kindergarten`, `public`, `commercial`, `kiosk`,
`garage`, `service` (трансформаторные, будки, сараи), `industrial`, `canopy` (навес).
Классы дорог: `arterial`, `main`, `street`, `driveway` (внутриквартальные проезды), `footway`, `steps`.
Виды площадей: `water`, `forest`, `bushes`, `park`, `grass`, `sand`, `pitch`, `playground`, `parking`, `construction`, `offmap` (обрезанный
противоположный берег — за пределами карты).

Типы оград (`type`, из `fence_type` / `material` / `wall:material`): `chain_link` (сетка), `bars` (прутья —
по умолчанию для забора без тегов), `railing`, `sheet` (профнастил), `wood`, `concrete`, `stone`, `brick`, `hedge`.
Из типа и высоты: закрывает ли обзор (сплошная и ≥ 1,5 м), укрытие (бетон/камень/кирпич — твёрдое, профнастил/дерево —
лёгкое, прутья/сетка — нет), как перейти (≤ 1,2 м — перешагнуть, до 2,2–2,5 м — перелезть, кусты — продраться, выше — обход).
Калитки (`gate`-точки на линии забора) — проходы. Таблицы — в `tools/osm_import.py`.

Где в OSM нет данных (этажность, ширина), импортёр ставит значение по классу и пишет `levelsSource: "default"`.
Таблицы классов и значений по умолчанию — в начале `tools/osm_import.py`.
