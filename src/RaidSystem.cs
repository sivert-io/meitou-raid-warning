using System.Numerics;
using Meitou.Data.Gameplay;
using Meitou.Data.World;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Factions;
using Meitou.Simulation.Population;

namespace RaidWarning;

enum Stage { Planned, Coming, Here }

// One raid or visit. At: where they are, once the camera can get there. Hours: until they get there. LeavesIn: until they set off, 0 once they have.
// Held: they're near but getting nowhere, so Hours is only a guess
sealed record Visit(string Key, string Name, string Faction, bool Hostile, Stage Stage, int People, string From, string Town, Vector3? At, double LeavesIn, double Hours, bool Held = false);

sealed record RaidView(IReadOnlyList<Visit> Visits, bool ManyTowns)
{
    public static readonly RaidView Empty = new([], false);
}

// One simulation side for each clan
sealed class RaidClans(Func<RaidSystem> make) : PerClan<RaidView>(make)
{
    protected override object Send(List<(int Clan, RaidView View)> all) => Coop<RaidView>.Send(all);
}

// Reads who is on the way to the player's towns and works out when they get there. It only looks, and changes nothing in the world
sealed class RaidSystem(PopulationSystem? population, string folder) : IClanBrain<RaidView>
{
    const int LookEveryTicks = 30;
    const double PaceHours = 0.5;       // how far back their pace is measured once they walk for real
    const float NearRange = 4000;       // about where they start to walk for real when your base is in the world
    const double SlowestPace = 0.8;     // a detour round a cliff looks like standing still, and must not turn 2 hours into 5
    const double HeldPace = 0.35;       // they make camp or walk in circles: this share of a walk or less is no headway
    const float CameraReach = 2250;     // how far from your people the game lets the camera go
    const double NearPace = 15 * World.SecondsPerGameHour;      // a walk, however fast they came
    static readonly string[] Winds = ["north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west"];

    internal static volatile RaidView Published = RaidView.Empty;

    readonly Dictionary<string, Queue<(double Hour, float Left)>> _pace = [];
    readonly Dictionary<string, Queue<(double Hour, float Away, bool Near)>> _headway = [];
    readonly Dictionary<string, float> _trips = [];     // the road length of a planned raid, found once
    long _next;
    bool _failed;

    public RaidView Shown => Published;

    object IClanBrain<RaidView>.Blank => RaidView.Empty;

    object IClanBrain<RaidView>.Screen
    {
        get => Shown;
        set => Put((RaidView)value);
    }

    // On a player's side of a shared game
    internal static void Receive(WorldSnapshot snapshot) => Coop<RaidView>.Receive(snapshot, Put);

    static void Put(RaidView got) => Published = got;

    public void Ready(World world, bool fromSave)
    {
        _next = 0;
        _pace.Clear();
        _headway.Clear();
        _trips.Clear();
        Published = RaidView.Empty;
    }

    public void SlowWorld(World world)
    {
        if (TestCampaign is not null) Test(world);
        if (_failed || population is null || world.Tick < _next) return;
        _next = world.Tick + LookEveryTicks;
        try { Published = Look(world, population); }
        catch (Exception e) when (e is MissingMemberException or TypeLoadException)
        {
            _failed = true;     // a Meitou version that changed how raids work: show nothing instead of something wrong
            Published = RaidView.Empty;
        }
    }

    RaidView Look(World world, PopulationSystem raids)
    {
        int me = Clan.Faction;
        var visits = new List<Visit>();
        var seen = new HashSet<string>();
        foreach (var war in raids.Wars)
        {
            foreach (var raid in war.Actives)
            {
                if (raid.Phase == 2 || raid.Enemy != me || raids.CampaignOf(raid.CampaignId) is not { } c || !raids.Exists(world, raid.Target)) continue;
                if (world.Platoons.Find(raid.Leader) is not { } leader) continue;
                string key = $"{war.Faction}:{raid.Id}";
                seen.Add(key);
                var town = raids.CentreOf(world, raid.Target);
                bool here = raid.Phase == 1 || raid.ArrivedAt >= 0;
                bool held = false;
                double hours = here ? 0 : HoursLeft(raids, key, world.GameHours, leader, town, 0.8f * raids.RadiusOf(world, raid.Target), c, out held);
                visits.Add(new Visit(key, Name(c), FactionName(raids, war.Faction), c.IsHostile, here ? Stage.Here : Stage.Coming,
                    raid.Platoons.Sum(id => world.Platoons.Find(id) is { } p ? raids.LivingOf(world, p) : 0), Wind(town, leader.Position),
                    raids.ShownNameOf(world, raid.Target), Where(world, leader), 0, hours, held));
            }
            foreach (var plan in war.Requests)
            {
                if (!raids.Exists(world, plan.Target) || plan.Target.Owner(world, raids.Data) != me || raids.CampaignOf(plan.CampaignId) is not { } c) continue;
                string key = $"{war.Faction}:{plan.CampaignId}:{plan.Target.Site}:{plan.Target.PlayerTown}";
                seen.Add(key);
                var town = raids.CentreOf(world, plan.Target);
                bool home = !plan.Home.IsNone && raids.Exists(world, plan.Home);
                var from = home ? raids.CentreOf(world, plan.Home) : town;
                if (!_trips.TryGetValue(key, out float trip))
                    _trips[key] = trip = home ? Length(from, raids.Data.Roads?.Route(from, town, raids.Data.FactionRecord(war.Faction).RoadPreference), 0, town) : 0;
                double leaves = Math.Max(0, plan.Due - world.GameHours);
                visits.Add(new Visit(key, Name(c), FactionName(raids, war.Faction), c.IsHostile, Stage.Planned, 0, home ? Wind(town, from) : "",
                    raids.ShownNameOf(world, plan.Target), null, leaves, leaves + Trip(raids, trip, town, c)));
            }
        }
        foreach (string gone in _pace.Keys.Where(k => !seen.Contains(k)).ToList()) _pace.Remove(gone);
        foreach (string gone in _headway.Keys.Where(k => !seen.Contains(k)).ToList()) _headway.Remove(gone);
        foreach (string gone in _trips.Keys.Where(k => !seen.Contains(k)).ToList()) _trips.Remove(gone);
        visits.Sort((a, b) => a.Hours != b.Hours ? a.Hours.CompareTo(b.Hours) : string.CompareOrdinal(a.Key, b.Key));
        return new RaidView(visits, world.Buildings.Towns.Count(t => t.Owner == me) > 1);
    }

    // Far away they follow a known route at a known speed, so the time is close to exact. Near a player they walk for real, around walls and into
    // fights, and then the pace they've kept lately says more
    double HoursLeft(PopulationSystem raids, string key, double now, Platoon leader, Vector2 town, float edge, CampaignData c, out bool held)
    {
        bool far = leader.State == PlatoonState.Unloaded;
        held = Stuck(key, now, Vector2.Distance(leader.Position, town), !far);
        float left = MathF.Max(0, (far && leader.RouteGoal == town ? Length(leader.Position, leader.Route, leader.RouteStep, town) : Vector2.Distance(leader.Position, town)) - edge);
        if (far)
        {
            _pace.Remove(key);
            return Trip(raids, left, town, c);
        }
        if (!_pace.TryGetValue(key, out var past)) _pace[key] = past = new();
        past.Enqueue((now, left));
        while (past.Count > 1 && now - past.Peek().Hour > PaceHours) past.Dequeue();
        var first = past.Peek();
        double pace = now - first.Hour > PaceHours / 4 ? (first.Left - left) / (now - first.Hour) : NearPace;
        return left / Math.Max(pace, NearPace * SlowestPace);
    }

    // Whether they've been getting nowhere. At the edge of the loaded world the game can switch them between near and far over and over, so this
    // looks at both. A road that winds far away doesn't count
    bool Stuck(string key, double now, float away, bool near)
    {
        if (!_headway.TryGetValue(key, out var past)) _headway[key] = past = new();
        past.Enqueue((now, away, near));
        while (past.Count > 1 && now - past.Peek().Hour > PaceHours) past.Dequeue();
        var first = past.Peek();
        return now - first.Hour > PaceHours * 0.8 && past.Any(p => p.Near) && (first.Away - away) / (now - first.Hour) < NearPace * HeldPace;
    }

    // The last stretch is slower when your base is in the world, since they walk it for real
    static double Trip(PopulationSystem raids, float left, Vector2 town, CampaignData c)
    {
        float near = raids._active.Contains(WorldLayout.ZoneOf(town.X, town.Y)) ? MathF.Min(left, NearRange) : 0;
        return (left - near) / PerHour(c) + near / NearPace;
    }

    static float Length(Vector2 at, List<Vector2>? route, int step, Vector2 goal)
    {
        float sum = 0;
        for (int i = step; route is not null && i < route.Count; i++)
        {
            sum += Vector2.Distance(at, route[i]);
            at = route[i];
        }
        return sum + Vector2.Distance(at, goal);
    }

    static double PerHour(CampaignData c) => Math.Min(PopulationSystem.CampaignSpeed(c.TravelSpeedUnloaded, true, 0), PopulationSystem.StandInSpeedCap) * World.SecondsPerGameHour;

    static string Name(CampaignData c) => PopulationSystem.Shown(c).Trim() is { Length: > 0 } shown ? shown : c.IsHostile ? "Raid" : "Visit";

    static string FactionName(PopulationSystem raids, int faction) => raids.Data.FactionRecord(faction).Name;

    // North is up on the map, which is -Z
    internal static string Wind(Vector2 town, Vector2 from)
    {
        var d = from - town;
        if (d.LengthSquared() < 1) return "";
        return Winds[((int)MathF.Round(MathF.Atan2(d.X, -d.Y) / (MathF.PI / 4)) + 8) % 8];
    }

    // Where the camera can go to see them. The game keeps it near your own people, so there's no such place until they're close
    static Vector3? Where(World world, Platoon leader)
    {
        if (leader.State != PlatoonState.Loaded || world.Squads.Find(leader.SquadId) is not { } squad) return null;
        foreach (var member in squad.Members)
            if (world.Characters.TryResolveNext(member, out int slot) && world.Characters.Next[slot] is { Alive: true } raider) return InReach(world, raider.Position) ? raider.Position : null;
        return null;
    }

    static bool InReach(World world, Vector3 at)
    {
        var table = world.Characters;
        for (int slot = 0; slot < table.HighWater; slot++)
            if (Clan.Ours(world, slot) is { IsPlayer: true, DiedTick: < 0 } && Vector3.DistanceSquared(table.Next[slot].Position, at) < CameraReach * CameraReach) return true;
        return false;
    }

    // For testing without waiting for a raid: MEITOU_RAID_TEST=<campaign name>,<hours away> starts one, moves it that close and writes what the
    // panel would say to test.txt
    static readonly string[]? TestCampaign = Environment.GetEnvironmentVariable("MEITOU_RAID_TEST")?.Split(',');
    long _started = -1;
    bool _moved;

    void Test(World world)
    {
        if (population is null || world.Buildings.Towns.FirstOrDefault(t => t.Owner == Clan.Faction) is not { } town) return;
        var target = CampaignTown.OfPlayer(town.Number);
        void Say(string line) => File.AppendAllText(Path.Combine(folder, "test.txt"), line + "\n");
        if (_started < 0)
        {
            _started = world.Tick;
            for (int f = 0; f < population.Data.Factions.Count; f++)
                foreach (var link in population.Data.FactionRecord(f).Campaigns)
                    if (population.CampaignOf(link.Id) is { } c && c.Name.Trim() == TestCampaign![0])
                    {
                        Say($"{c.Name}, hostile {c.IsHostile}, speed {c.TravelSpeedUnloaded} then {c.TravelSpeedLoaded}, asked for: {population.RequestCampaign(world, f, c.Id, target, 0.05f)}");
                        return;
                    }
            Say("no such campaign. There are: " + string.Join("; ", Enumerable.Range(0, population.Data.Factions.Count).SelectMany(f => population.Data.FactionRecord(f).Campaigns
                .Select(l => population.CampaignOf(l.Id)).OfType<CampaignData>().Select(c => $"{population.Data.FactionRecord(f).Name}={c.Name.Trim()}={c.DisplayName}={(c.IsHostile ? "raid" : "visit")}"))));
        }
        if (!_moved && population.Wars.SelectMany(w => w.Actives).FirstOrDefault(a => a.Target == target && a.Phase == 0) is { } raid && double.TryParse(TestCampaign![1], out double hours)
            && world.Platoons.Find(raid.Leader) is { RouteGoal: { } goal } leader && goal == population.CentreOf(world, target))
        {
            _moved = true;
            Say($"home {population.ShownNameOf(world, raid.Home)}, whole trip {HoursLeft(population, "t", 0, leader, goal, 0, population.CampaignOf(raid.CampaignId)!, out _):0.00} h, {raid.Platoons.Count} squads");
            if (hours > 0)
            {
                // Along their own route, so many hours from the end
                var points = new List<Vector2> { leader.Position };
                points.AddRange(leader.Route?.Skip(leader.RouteStep) ?? []);
                points.Add(goal);
                double want = hours * PerHour(population.CampaignOf(raid.CampaignId)!) + 0.8 * population.RadiusOf(world, target);
                for (int i = points.Count - 1; i > 0; i--)
                {
                    float step = Vector2.Distance(points[i], points[i - 1]);
                    if (want > step) { want -= step; continue; }
                    var at = Vector2.Lerp(points[i], points[i - 1], (float)(want / Math.Max(step, 1)));
                    foreach (int id in raid.Platoons) if (world.Platoons.Find(id) is { } p) p.Position = at;
                    leader.RouteGoal = null;    // the game finds the route again from here
                    break;
                }
            }
        }
        if ((world.Tick - _started) % 150 != 0) return;
        Say($"tick {world.Tick - _started} hour {world.GameHours:0.000}: " + (Published.Visits.Count == 0 ? "nobody" : string.Join(" | ", Published.Visits.Select(v =>
            $"{RaidPanel.Title(v)} / {RaidPanel.When(v)} / {RaidPanel.Detail(v, Published.ManyTowns)} [{v.Stage} {v.Hours:0.000} h, at {(v.At is { } at ? $"{at.X:0},{at.Z:0}" : "too far")}]"))));
    }
}
