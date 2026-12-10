"""Quarters of a map: land cut along streets, railways and water into blocks, each with an estimate of residents.
One quarter is one community in the game, so crowded blocks are split along their inner roads.

Usage:  python tools/quarters.py maps/<map-id>     (rewrites the quarters of map.json in place, needs shapely)
"""
import json, math, sys
from pathlib import Path

from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import polygonize, unary_union
from shapely.strtree import STRtree

# what quarters are cut along first
CUT_ROADS = ('arterial', 'main', 'street')
# what crowded quarters are split along, tried in this order
INNER_ROADS = (('driveway',), ('driveway', 'footway', 'steps'))
# a quarter holds about this many residents; a little over is fine, forcing the exact number looks unnatural
RESIDENTS = 1000
RESIDENTS_MAX = 1100
# a quarter is the land around the buildings of a neighbourhood (not garages or industry):
# this far from them, m; gaps up to twice JOIN are closed
NEIGHBOURHOOD = ('residential', 'house', 'school', 'kindergarten', 'public', 'commercial', 'kiosk')
MARGIN = 90
JOIN = 150
MIN_AREA = 2500          # smaller slivers (between carriageways, at junctions) are dropped
# living space: gross floor area per resident, m2 (calibrated: Left Bank of Kyiv is about 1.0 M people)
FLOOR_PER_PERSON = 48
HOUSE_PEOPLE = 2.5       # a private house


def polygons(geom):
    return [g for g in getattr(geom, 'geoms', [geom]) if g.geom_type == 'Polygon' and not g.is_empty]


def blocks(m):
    """The first cut: along main streets, railways, water and the map edge."""
    w, h = m['size']['w'], m['size']['h']
    lines = [LineString(r['line']) for r in m['roads'] if r['class'] in CUT_ROADS and not r.get('tunnel') and len(r['line']) > 1]
    lines += [LineString(r['line']) for r in m['rails'] if r['kind'] == 'rail' and not r.get('service') and len(r['line']) > 1]
    lost = unary_union([Polygon(a['outer']).buffer(0) for a in m['areas'] if a['kind'] in ('water', 'offmap')])
    lines.append(box(0, 0, w, h).exterior)
    lines += [g.exterior for g in polygons(lost)]
    return [g for c in polygonize(unary_union(lines)) for g in polygons(c.difference(lost)) if g.area >= MIN_AREA]


def settled(buildings):
    """The land that counts as built up around these buildings."""
    return unary_union([b.buffer(JOIN, quad_segs=2) for b in buildings]).buffer(MARGIN - JOIN, quad_segs=2)


def around(shape, homes, land):
    """Cut a quarter down to the built up land. Separate clusters become separate quarters."""
    if not homes:
        return []
    parts = polygons(shape.intersection(land))
    return share(parts, homes) if parts else []


def residents(b, area):
    """Rough number of people living in a building."""
    floor = area * b['levels']
    if b['class'] == 'residential':
        return floor / FLOOR_PER_PERSON
    if b['class'] == 'house':
        return HOUSE_PEOPLE
    if b['osmType'] == 'yes' and b['levels'] >= 5:
        return floor / FLOOR_PER_PERSON * 0.8
    return 0


def merge(atoms, homes):
    """Glue neighbouring pieces back together while they stay small enough. Returns [(polygon, homes)]."""
    groups = {i: {'shape': a, 'homes': homes[i], 'pop': sum(p for _, p in homes[i])} for i, a in enumerate(atoms)}
    tree = STRtree(atoms)
    border = {i: {} for i in groups}     # neighbour -> length of the shared border
    for i, a in enumerate(atoms):
        for j in tree.query(a, predicate='intersects'):
            j = int(j)
            if j <= i:
                continue
            length = a.boundary.intersection(atoms[j].boundary).length
            if length > 1:
                border[i][j] = border[j][i] = length

    while True:
        # the least populated piece that can still grow, joined to the neighbour it shares the most border with
        for i in sorted(groups, key=lambda k: (groups[k]['pop'], groups[k]['shape'].area)):
            fits = [j for j in border[i] if groups[i]['pop'] + groups[j]['pop'] <= RESIDENTS_MAX]
            if fits:
                j = max(fits, key=lambda k: border[i][k])
                break
        else:
            return [(g['shape'], g['homes']) for g in groups.values()]
        a, b = groups[i], groups.pop(j)
        a['shape'] = unary_union([a['shape'], b['shape']])
        a['homes'] += b['homes']
        a['pop'] += b['pop']
        for k, length in border.pop(j).items():
            border[k].pop(j, None)
            if k != i:
                border[i][k] = border[k][i] = border[i].get(k, 0) + length


def halve(shape, homes):
    """Last resort where no road divides the houses: a straight cut that leaves half the people on each side."""
    x0, y0, x1, y1 = shape.bounds
    axis = 0 if x1 - x0 >= y1 - y0 else 1
    ordered = sorted(homes, key=lambda h: h[0][axis])
    total, running = sum(p for _, p in homes), 0
    for k, (_, p) in enumerate(ordered):
        running += p
        if running >= total / 2:
            break
    if k + 1 >= len(ordered):
        k -= 1
    at = (ordered[k][0][axis] + ordered[k + 1][0][axis]) / 2
    first = box(x0, y0, at, y1) if axis == 0 else box(x0, y0, x1, at)
    parts = polygons(shape.intersection(first)) + polygons(shape.difference(first))
    return share(parts, homes)


def share(parts, homes):
    """Give every home to the part it is in (or closest to). Returns [(polygon, homes)]."""
    taken = [[] for _ in parts]
    for home in homes:
        point = Point(home[0])
        taken[min(range(len(parts)), key=lambda n: parts[n].distance(point))].append(home)
    return list(zip(parts, taken))


def split(shape, homes, roads, tree, level=0):
    """[(polygon, homes)] with no more than RESIDENTS_MAX people each, where the buildings allow it."""
    if sum(p for _, p in homes) <= RESIDENTS_MAX or len(homes) < 2:
        return [(shape, homes)]
    if level < len(INNER_ROADS):
        inner = [roads[int(i)][1] for i in tree.query(shape, predicate='intersects') if roads[int(i)][0] in INNER_ROADS[level]]
        atoms = [a for a in polygonize(unary_union([shape.boundary] + [l.intersection(shape) for l in inner]))
                 if shape.contains(a.representative_point())]
        if len(atoms) > 1:
            merged = merge(atoms, [h for _, h in share(atoms, homes)])
            return [q
                    for s, h in merged
                    for part, inside in share(polygons(s), h)
                    for q in split(part, inside, roads, tree, level + 1)]
        return split(shape, homes, roads, tree, level + 1)
    parts = halve(shape, homes)
    if len(parts) < 2 or any(len(h) == len(homes) for _, h in parts):
        return [(shape, homes)]
    return [q for s, h in parts for q in split(s, h, roads, tree, level)]


def name_of(cell, labels):
    """The district / quarter label the block lies in (nearest within reason)."""
    c = cell.representative_point()
    best, best_distance = '', 2500.0
    for l in labels:
        if l['kind'] not in ('district', 'quarter', 'locality'):
            continue
        d = math.hypot(l['x'] - c.x, l['y'] - c.y) * (0.6 if l['kind'] == 'quarter' else 1.0)
        if d < best_distance:
            best, best_distance = l['name'], d
    return best


def quarters(m):
    cells = blocks(m)
    cell_tree = STRtree(cells)
    homes = [[] for _ in cells]          # per block: ((x, y), residents)
    built = [[] for _ in cells]          # per block: neighbourhood buildings
    for b in m['buildings']:
        if len(b['outer']) < 3:
            continue
        p = Polygon(b['outer'])
        point = p.representative_point()
        found = cell_tree.query(point, predicate='within')
        people = residents(b, p.area)
        if not len(found):
            continue
        if people > 0:
            homes[int(found[0])].append(((point.x, point.y), people))
        if people > 0 or b['class'] in NEIGHBOURHOOD:
            built[int(found[0])].append(p.buffer(0))

    roads = [(r['class'], LineString(r['line'])) for r in m['roads']
             if r['class'] in INNER_ROADS[-1] and not r.get('tunnel') and len(r['line']) > 1]
    road_tree = STRtree([line for _, line in roads])

    out = []
    for cell, inside, buildings in zip(cells, homes, built):
        if not inside:
            continue
        land = settled(buildings)
        for shape, people in (q for s, h in split(cell, inside, roads, road_tree) for q in around(s, h, land)):
            shape = shape.simplify(2.0)
            if shape.is_empty or shape.geom_type != 'Polygon':
                continue
            p = shape.representative_point()
            q = {'id': len(out) + 1, 'x': round(p.x, 1), 'y': round(p.y, 1), 'area': round(shape.area),
                 'pop': round(sum(n for _, n in people)),
                 'outer': [[round(x, 1), round(y, 1)] for x, y in shape.exterior.coords[:-1]]}
            name = name_of(shape, m.get('labels', []))
            if name:
                q['name'] = name
            out.append(q)
    return out


def main():
    path = Path(sys.argv[1]) / 'map.json'
    m = json.loads(path.read_text(encoding='utf-8'))
    m['quarters'] = quarters(m)
    path.write_text(json.dumps(m, ensure_ascii=False, separators=(',', ':')), encoding='utf-8')
    pops = sorted(q['pop'] for q in m['quarters'])
    lived = [p for p in pops if p >= 50]
    print(f"{len(pops)} quarters, {sum(pops):,} people, inhabited {len(lived)}, median {lived[len(lived) // 2]}, "
          f"max {pops[-1]}, over {RESIDENTS_MAX}: {sum(p > RESIDENTS_MAX for p in pops)}")


if __name__ == '__main__':
    main()
