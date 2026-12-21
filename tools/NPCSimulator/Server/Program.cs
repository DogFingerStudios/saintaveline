using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using SaintAveline.Simulation;

Console.WriteLine("Starting NPC simulator...");
Environment.SetEnvironmentVariable("DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE","false");
var builder = WebApplication.CreateBuilder(args);
Console.WriteLine("Loading Tuesday.json...");
var data = Path.GetFullPath("../../../Assets/NPCSimulation/Data",builder.Environment.ContentRootPath);
builder.Services.AddSignalR();
builder.Services.AddSingleton(new Simulation(data));
builder.Services.AddHostedService<ClockPublisher>();
Console.WriteLine("Building ASP.NET host...");
var app = builder.Build();
app.Use(async (context,next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    if (context.Request.Headers.Origin.Count > 0 &&
        (!Uri.TryCreate(context.Request.Headers.Origin.ToString(),UriKind.Absolute,out var origin) || !origin.IsLoopback))
    {
        context.Response.StatusCode = 403;
        return;
    }
    await next();
});
app.MapHub<ClockHub>("/api/clock");
app.MapGet("/api/simulation",(Simulation sim) => sim.Snapshot());
app.MapGet("/api/plan",(Simulation sim) => sim.Plan());
app.MapGet("/api/maps/{file}", (string file) => file switch
{
    "SaintAveline.png" or "Harbour.png" => Results.File(Path.Combine(data,file),"image/png"),
    "MapDefinition.json" => Results.File(Path.Combine(data,file),"application/json"),
    _ => Results.NotFound()
});
app.MapPost("/api/simulation/{action}",(string action,double? value, Simulation sim) =>
{
    try
    {
        return Results.Ok(sim.Change(action,value));
    }
    catch (Exception ex) when (ex is ArgumentException or JsonException or IOException or NullReferenceException)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});
Console.WriteLine("Starting HTTP...");
app.Run("http://127.0.0.1:5180");

sealed class ClockHub : Hub
{
}

sealed class ClockPublisher(Simulation sim,IHubContext<ClockHub> hub) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
        long sent = -1;
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var state = sim.Snapshot();
            if (sent != state.Sequence)
            {
                await hub.Clients.All.SendAsync("clock",state,stoppingToken);
                sent = state.Sequence;
            }
        }
    }
}

sealed record Clock(double Time, bool Playing, int Speed, long Sequence, int Version);

sealed class Simulation
{
    private readonly string _path;
    private readonly object _gate = new();
    private DayPlan _day;
    private Scenario _scenario;
    private int _version;
    private Clock _clock = new(28200,false,60,0,0);
    private readonly Stopwatch _watch = Stopwatch.StartNew();

    public Simulation(string data)
    {
        _path = Path.Combine(data,"Tuesday.json");
        Load();
    }

    private void Load()
    {
        var scenario = JsonSerializer.Deserialize<Scenario>(File.ReadAllText(_path),new JsonSerializerOptions
        {
            IncludeFields = true
        });
        var plan = new DayPlan(scenario);
        _day = plan;
        _scenario = scenario;
        _version++;
        _clock = new Clock(28200,false,60,_clock.Sequence+1,_version);
        _watch.Restart();
    }

    public object Plan()
    {
        lock (_gate)
        {
            return new
            {
                version = _version,
                places = _scenario.places.Select(p => new { p.id,p.name,p.x,p.y,p.z }),
                people = _scenario.residents.Select(r => new { r.name,r.role }),
                events = _day.Events.Select(e => new
                {
                    who = e.Person.name, e.Start, e.Finish, e.Activity, from = e.From.id, to = e.To.id
                })
            };
        }
    }

    public Clock Snapshot()
    {
        lock (_gate)
        {
            if (_clock.Playing)
            {
                double t = Math.Min(DayPlan.End,_clock.Time+_watch.Elapsed.TotalSeconds*_clock.Speed);
                _clock = new Clock(t,t<DayPlan.End,_clock.Speed,_clock.Sequence+1,_version);
                _watch.Restart();
            }
            return _clock;
        }
    }

    public Clock Change(string action,double? value)
    {
        lock (_gate)
        {
            var c = Snapshot();
            if (action == "reload")
            {
                Load();
                return _clock;
            }
            var updated = action switch
            {
                "play" => c with { Playing=true,Time=c.Time>=DayPlan.End ? 0 : c.Time },
                "pause" => c with { Playing=false },
                "reset" => c with { Playing=false,Time=0 },
                "next-event" => c with { Playing=false,Time=_day.Next(c.Time) },
                "seek" when value is >= 0 and <= DayPlan.End => c with { Playing=false,Time=value.Value },
                "speed" when value is 1 or 10 or 60 or 600 or 3600 or 86400 => c with { Speed=(int)value.Value },
                _ => throw new ArgumentException("Invalid simulation control or value.")
            };
            _watch.Restart();
            return _clock = updated with { Sequence=c.Sequence+1 };
        }
    }
}
