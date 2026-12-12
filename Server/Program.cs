using System.Numerics;
using Kvartal.Sandbox;
using Kvartal.Server;
using Kvartal.Sim;
using Kvartal.Sim.Brains;
using Kvartal.Sim.Commands;
using Kvartal.Sim.Model;
using Kvartal.Sim.PathFinding;
using Kvartal.Sim.Power;
using Kvartal.Sim.Quarters;
using Kvartal.Sim.Snapshots;
using Kvartal.Sim.Streets;
using Kvartal.Sim.Systems;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var mapPath = Path.GetFullPath(config["Map"]!, builder.Environment.ContentRootPath);

StreetGraph graph;
using (var map = File.OpenRead(mapPath))
{
    graph = new StreetGraphLoader().Load(map);
}

IReadOnlyList<Quarter> quarters;
using (var map = File.OpenRead(mapPath))
{
    quarters = new QuarterLoader().Load(map);
}

var world = new World();
// Repairing a substation: forty kilograms of materials and twenty minutes of one person's work.
ResourceAmount[] repairNeeds = [new ResourceAmount(WaterDemo.Materials, 40)];
const double repairSeconds = 20 * 60;
using (var map = File.OpenRead(mapPath))
{
    foreach (var substation in new PowerGridLoader().Load(map, quarters, repairNeeds, repairSeconds))
    {
        world.Sites.Add(substation.Id, substation);
    }
}

var connectivity = new StreetConnectivity(graph);
var random = new Random();

// Sandbox: a wandering crowd to load the server and the client.
var sandbox = config.GetSection("Sandbox");
var center = new Vector2(sandbox.GetValue<float>("X"), sandbox.GetValue<float>("Y"));
var area = new AreaPicker(graph, connectivity).Pick(center, sandbox.GetValue<float>("Radius"));
Vector2 Point(string key) => new(sandbox.GetValue<float>($"{key}:X"), sandbox.GetValue<float>($"{key}:Y"));
new WaterDemo(world, graph).Build(Point("Pump"), Point("Headquarters"), sandbox.GetValue<int>("Haulers"), quarters);
new CrowdSpawner(world, graph, random).Spawn(sandbox.GetValue<int>("People"), area);
var wander = new WanderSystem(world, graph, new AStarPathFindingAlgorithm(graph, connectivity), area, random);

var locator = new StreetLocator(graph);
var navigator = new StreetNavigator(graph, locator, new AStarPathFindingAlgorithm(graph, connectivity));

// A headquarters supplies what is within ten minutes' walk.
const float walkingSpeed = 1.4f;
const float supplyWalkSeconds = 10 * 60;
var areas = new JsonAreaPublisher(world, new SupplyAreaBuilder(
    world, graph, new DijkstraReachCalculator(graph, locator, walkingSpeed), supplyWalkSeconds, walkingSpeed));
// Liters per person per day: drinking, cooking and a poor wash.
ResourceAmount[] needs = [new ResourceAmount(WaterDemo.Water, 10)];
var influence = new InfluenceSystem(world, needs);
var loads = new LoadCalculator(world);
var robbery = new RobberyRules(Reach: 3, Alarm: 15, ThreatSeconds: 5, Chase: 150, ChasePace: 1.6f, FleePace: 1.35f);
var fight = new MeleeRules(Reach: 3, Damage: 16, Interval: 1, HitChance: 0.7, Support: 20);
var bases = new Bases(world);
var melee = new Melee(world, fight, random);
var interruptions = new Interruptions();
var orders = new OrderExecutor(world, navigator, bases, melee, interruptions, robbery, fight);
var guard = new GuardSystem(world, navigator, loads, bases, melee, orders, interruptions, robbery, fight);
IWorkExecutor[] executors =
[
    orders,
    guard,
    new CarryExecutor(world, navigator, new Places(world), influence, loads),
    new RepairExecutor(world, navigator, influence, loads),
    new TakeVehicleExecutor(world, navigator),
    new DriveExecutor(world, navigator),
    new GuardPostExecutor(world, navigator),
    new RobExecutor(world, navigator, loads, bases, melee, interruptions, robbery, fight),
    new EscapeExecutor(world, navigator, bases, melee, robbery, fight),
];
var handler = new AssignmentCommandHandler(world, executors, orders);
IBrain[] brains =
[
    new GangBrain(world, handler, bases, new PlayerId(2), new GangRules(Sight: 80, Support: fight.Support, ThinkSeconds: 1)),
];
var commands = new CommandQueue();
var clients = new WebSocketClientHub(new JsonCommandReader(), commands);
var consumption = new ConsumptionSystem(world, needs);
builder.Services.AddHostedService(_ => new GameLoop(
    wander,
    new Simulation(
        handler,
        brains,
        new HealthSystem(world, navigator, bases, interruptions),
        guard,
        new WorkSystem(world, executors),
        new MovementSystem(world),
        new VehicleSystem(world),
        new ProductionSystem(world),
        consumption,
        influence),
    // One player for now.
    new SnapshotBuilder(world, consumption, influence, new PlayerId(1)),
    new JsonSnapshotSerializer(),
    clients,
    commands,
    new GameClock(),
    new SpeedMeter(),
    areas));

var app = builder.Build();
app.UseWebSockets();

app.MapGet("/map", () => Results.File(mapPath, "application/json"));

app.MapGet("/areas", () => Results.Bytes(areas.Json, "application/json"));

app.Map("/ws", async (HttpContext context) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    using var cancel = CancellationTokenSource.CreateLinkedTokenSource(
        context.RequestAborted, app.Lifetime.ApplicationStopping);
    await ((IClientHub)clients).Serve(socket, cancel.Token);
});

app.Run();
