import { Application, Container } from 'pixi.js';
import { loadMap } from './map/mapData';
import { createMapLayers } from './map/mapLayers';
import { WebSocketSnapshotSource } from './net/webSocketSnapshotSource';
import { theme } from './theme';
import { Camera } from './view/camera';
import { FrameStats } from './view/frameStats';
import { InfluenceView } from './view/influenceView';
import { PeopleView } from './view/peopleView';
import { PersonPanel } from './view/personPanel';
import { PowerView } from './view/powerView';
import { QuartersView } from './view/quartersView';
import { SitesView } from './view/sitesView';
import { SpeedControls } from './view/speedControls';
import { SupplyAreaView } from './view/supplyAreaView';
import { VehiclesView } from './view/vehiclesView';
import type { IView } from './view/view';
import { WorkerList } from './view/workerList';

const app = new Application();
await app.init({
  background: theme.ground,
  resizeTo: window,
  antialias: true,
  autoDensity: true,
  resolution: window.devicePixelRatio,
});
document.body.appendChild(app.canvas);

const stats = document.getElementById('stats')!;
stats.textContent = 'loading map…';
const map = await loadMap('/map');
document.getElementById('attribution')!.textContent = map.attribution;

const source = new WebSocketSnapshotSource(`ws://${location.host}/ws`);
const camera = new Camera(app.canvas);

// Start looking at the headquarters, or wherever the people are.
let centered = false;
let count = 0;
source.subscribe((snapshot) => {
  count = snapshot.people.length;
  if (centered || count === 0) return;
  centered = true;
  const home = snapshot.sites.find((s) => s.headquarters);
  if (home) return camera.lookAt(home.x, home.y);
  camera.lookAt(
    snapshot.people.reduce((sum, p) => sum + p[1], 0) / count,
    snapshot.people.reduce((sum, p) => sum + p[2], 0) / count,
  );
});

const people = new PeopleView(app.renderer, source);
const power = new PowerView(map, source);
const vehicles = new VehiclesView(people, source);
const panel = new PersonPanel(document.getElementById('person')!, people, power, vehicles, camera, source, source);
const views: IView[] = [...createMapLayers(map), new QuartersView(map.quarters, document.getElementById('layers')!), new InfluenceView(map.quarters, source), power, new SupplyAreaView(source, document.getElementById('layers')!), people, new SitesView(source), vehicles, panel];
new WorkerList(document.getElementById('workers')!, source);
new SpeedControls(document.getElementById('speed')!, source, source);
const world = new Container();
world.addChild(...views.map((v) => v.container));
app.stage.addChild(world);

const frameStats = new FrameStats(stats);
app.ticker.add((ticker) => {
  const viewport = camera.apply(world);
  for (const view of views) view.update(viewport);
  frameStats.frame(ticker.elapsedMS, count);
});
