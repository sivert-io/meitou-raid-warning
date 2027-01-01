using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Population;

namespace RaidWarning;

// Raid warning: a small list of who is on the way to your base, how many they are and when they get there
public sealed class RaidWarningMod : IMod
{
    internal static readonly RaidWarningSettings Settings = new();

    public void Initialize(ModContext context)
    {
        Look.Warm();
        context.AddSettings(Settings);
        context.RegisterSnapshotExtra("raidwarning.view", new SharedCodec<RaidView>());
        context.AddSystem("raidwarning", build =>
        {
            var population = build.Find<PopulationSystem>();
            return new RaidClans(() => new RaidSystem(population, context.Folder));
        }, SystemAnchor.End);
        context.AddFrame(frame => RaidSystem.Receive(frame.Snapshot));
        var panel = new RaidPanel(context);
        context.AddFrame(panel.Frame);
        panel.Register();
    }
}

// Shown in the game under Settings, Mods
public sealed class RaidWarningSettings
{
    [Setting("Show plans this early (hours)", Hint = "Raids that haven't set off yet show up this many in-game hours before they do. 0: only once they're on their way",
        Min = 0, Max = 72, Step = 6)]
    public int PlansAhead { get; set; } = 24;

    [Setting("Close warning (hours)", Hint = "You get a second warning when a raid is this many in-game hours away", Min = 1, Max = 12, Step = 1)]
    public int CloseHours { get; set; } = 2;

    [Setting("Slow down when a raid is close", Hint = "Puts the game back to normal speed at the second warning")]
    public bool SlowDown { get; set; } = false;

    [Setting("Show visitors too", Hint = "Also lists those who come in peace, like traders and people collecting tribute. They never make a sound")]
    public bool Visitors { get; set; } = true;

    [Setting("Horn sound", Hint = "Blow a horn when a raid sets off, and again when it's close")]
    public bool Sound { get; set; } = true;
}
