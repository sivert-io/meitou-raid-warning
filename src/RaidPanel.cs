using System.Numerics;
using System.Runtime.CompilerServices;
using Meitou.Data.Ui;
using Meitou.Game.Ui.Hud;
using Meitou.Modding;
using Meitou.Simulation;

namespace RaidWarning;

// The raid list, the horn and the messages. Runs on the interface thread and reads what the simulation published. All sizes are
// for a normal screen and get multiplied by the canvas scale
sealed class RaidPanel(ModContext context)
{
    const float Width = 370, RowH = 50, HeadH = 25, Pad = 10, Top = 64, Side = 16;
    const int MostRows = 4;

    enum Told { No, Coming, Close }

    readonly Dictionary<string, Told> _told = [];
    readonly HashSet<string> _hidden = [];
    RaidView? _heard;
    int _world = -1;
    Vector3? _goTo;
    List<Visit> _listed = [];      // what the list shows this frame
    bool _manyTowns;

    static bool Close(Visit v) => v.Stage == Stage.Here || v.Stage == Stage.Coming && v.Hours <= RaidWarningMod.Settings.CloseHours;

    static bool Listed(Visit v)
    {
        var set = RaidWarningMod.Settings;
        return (v.Hostile || set.Visitors) && (v.Stage != Stage.Planned || v.LeavesIn < set.PlansAhead);
    }

    public void Frame(ModFrame frame)
    {
        if (_goTo is { } at)
        {
            _goTo = null;
            try { Move(frame, at); }
            catch (Exception e) when (e is MissingMemberException or TypeLoadException) { context.LogError("Can't move the camera in this Meitou version."); }
        }

        var view = RaidSystem.Published;
        if (frame.WorldNumber != _world)
        {
            _world = frame.WorldNumber;
            _heard = null;
            _told.Clear();
            _hidden.Clear();
        }
        if (ReferenceEquals(view, _heard) || ReferenceEquals(view, RaidView.Empty)) return;
        bool first = _heard is null;        // just loaded: what was already on its way shows in the list, without the noise
        _heard = view;
        foreach (string gone in _told.Keys.Where(k => view.Visits.All(v => v.Key != k)).ToList()) _told.Remove(gone);
        _hidden.RemoveWhere(k => view.Visits.All(v => v.Key != k));
        foreach (var v in view.Visits)
        {
            if (!v.Hostile || v.Stage == Stage.Planned) continue;
            var now = Close(v) ? Told.Close : Told.Coming;
            if (now <= _told.GetValueOrDefault(v.Key)) continue;
            _told[v.Key] = now;
            if (!first) Tell(frame, v, now);
        }
    }

    void Tell(ModFrame frame, Visit v, Told what)
    {
        _hidden.Remove(v.Key);
        var set = RaidWarningMod.Settings;
        if (set.Sound) context.PostInterfaceSound(what == Told.Close ? "close.wav" : "coming.wav");
        if (what != Told.Close) return;     // the game says itself that they set off
        if (v.Stage == Stage.Coming) frame.Notify($"{Title(v)}: about {Time(v.Hours)} from {v.Town}.{(HasBell ? " Time to ring the alarm bell." : "")}", error: true);
        if (set.SlowDown && context.Interface.Speed > 1) context.Interface.SetSpeed(1);
    }

    static readonly Lazy<bool> Bell = new(() => AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "AlarmBell"));
    static bool HasBell => Bell.Value;

    public void Register()
    {
        try { AddMovable(); }
        catch (Exception e) when (e is MissingMemberException or TypeLoadException)
        {
            // Before Meitou 0.51 the list can't be moved. It hangs on the row above the Command Dock, where it draws nothing itself
            context.MeitouUi.AddUtilityPill("raids", 99, (hud, canvas, _) => DrawInCorner(hud, canvas));
        }
    }

    // A panel of the game's own, so the player can move, scale and hide it with Edit HUD layout. Until then it's in the top right corner
    [MethodImpl(MethodImplOptions.NoInlining)]
    void AddMovable() => context.MeitouUi.AddHudDock("raids", new MeitouDockOptions("Raid Warning", Width, 2 * RowH, HudAnchor.TopRight, -Side, Top)
    {
        Measure = _ => Height() is > 0 and var h ? new Vector2(Width, h) : null,
    }, (_, canvas, rect) => Rows(canvas, rect));

    // Picks what to list and says how tall that is. 0: nothing to show
    float Height()
    {
        var view = RaidSystem.Published;
        _manyTowns = view.ManyTowns;
        _listed = view.Visits.Count == 0 ? [] : [.. view.Visits.Where(v => Listed(v) && !_hidden.Contains(v.Key))];
        return _listed.Count == 0 ? 0 : HeadH + Math.Min(_listed.Count, MostRows) * RowH + (_listed.Count > MostRows ? 20 : 0);
    }

    void DrawInCorner(MeitouHudContext hud, IMeitouCanvas canvas)
    {
        float s = canvas.Scale, h = Height() * s;
        if (h == 0) return;
        var plate = new UiRect(hud.ViewportWidth - (Width + Side) * s, Top * s, Width * s, h);
        canvas.BeginScrollWell("raids", plate, h);      // takes the clicks on it, so they don't move your people
        try
        {
            canvas.Plate(plate);
            Rows(canvas, plate);
        }
        finally { canvas.EndScrollWell(); }
    }

    void Rows(IMeitouCanvas canvas, UiRect plate)
    {
        float s = canvas.Scale;
        Look.Heading(canvas, "Raids and visitors", plate.X + Pad * s, plate.Y + 8 * s);
        plate = new UiRect(plate.X, plate.Y + HeadH * s, plate.Width, plate.Height - HeadH * s);
        int rows = Math.Min(_listed.Count, MostRows), more = _listed.Count - rows;
        for (int i = 0; i < rows; i++)
        {
            canvas.Rule(plate.X + Pad * s, plate.Y + i * RowH * s, plate.Width - 2 * Pad * s, soft: true);
            Row(canvas, _listed[i], _manyTowns, plate.X + Pad * s, plate.Y + i * RowH * s, plate.Width - 2 * Pad * s);
        }
        if (more > 0) canvas.Text($"and {more} more", plate.X + Pad * s, plate.Y + (rows * RowH + 2) * s, 11, canvas.Tokens.GreyedBright);
    }

    void Row(IMeitouCanvas canvas, Visit v, bool manyTowns, float x, float y, float w)
    {
        float s = canvas.Scale, show = v.At is null ? 0 : 50 * s, hide = 44 * s, gap = 4 * s;
        var t = canvas.Tokens;
        canvas.KeyValue(new UiRect(x, y + 5 * s, w, 18 * s), Title(v), When(v), v.Hostile && (Close(v) || _told.GetValueOrDefault(v.Key) == Told.Close) ? t.BadBright : t.PaperLight, 13, Hint(v));
        canvas.KeyValue(new UiRect(x, y + 25 * s, w - show - hide - 2 * gap, 18 * s), Detail(v, manyTowns), "", null, 11, Detail(v, true));
        if (v.At is { } at && canvas.Button("show" + v.Key, new UiRect(x + w - show - hide - gap, y + 25 * s, show, 19 * s), "Show", tooltip: "Move the camera there")) _goTo = at;
        if (canvas.Button("hide" + v.Key, new UiRect(x + w - hide, y + 25 * s, hide, 19 * s), "Hide",
            tooltip: v.Hostile ? "Hide this one. It comes back when they set off, and when they're close" : "Hide this one")) _hidden.Add(v.Key);
    }

    internal static string Title(Visit v) => v.Name.Contains(v.Faction, StringComparison.OrdinalIgnoreCase) ? v.Name : $"{v.Name}, {v.Faction}";

    internal static string When(Visit v) => v.Stage switch
    {
        Stage.Planned => $"leaves in {Time(v.LeavesIn)}",
        Stage.Here => "here now",
        _ when v.Held => "held up on the way",
        _ => $"here in {Time(v.Hours)}",
    };

    internal static string Detail(Visit v, bool town)
    {
        string text = v.People switch { 0 => "", 1 => "1 person", _ => $"{v.People} people" };
        if (v.From != "" && v.Stage != Stage.Here) text += (text == "" ? "From" : " from") + " the " + v.From;
        if (town && v.Town != "") text += (text == "" ? "To " : " to ") + v.Town;
        return text;
    }

    static string Hint(Visit v)
    {
        if (v.Stage == Stage.Here) return "They've reached " + v.Town;
        if (v.Held) return "They're near, but they've stopped or can't find the way right now. You get a time again when they move on";
        string real = Real(v.Hours);
        return v.Stage == Stage.Planned
            ? $"They get to {v.Town} about {Time(v.Hours)} from now. That's {real} at normal speed"
            : $"In-game time. That's {real} at normal speed. It can shift a little when they get near";
    }

    static string Real(double hours)
    {
        double minutes = hours * World.SecondsPerGameHour / 60;
        return minutes < 1.5 ? "about a minute" : $"about {minutes:0} minutes";
    }

    // Rounded, since it's never exact: 20 min, 1 h 30 min, 7 h, 2 days 4 h
    internal static string Time(double hours)
    {
        int minutes = Math.Max(10, (int)Math.Round(hours * 6) * 10);
        if (minutes < 60) return $"{minutes} min";
        if (minutes < 180) return minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";
        int whole = (int)Math.Round(hours);
        if (whole < 24) return $"{whole} h";
        string days = whole / 24 == 1 ? "1 day" : $"{whole / 24} days";
        return whole % 24 == 0 ? days : $"{days} {whole % 24} h";
    }

    // The game has no call for this for mods, so a version that changed it just doesn't move
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Move(ModFrame frame, Vector3 at)
    {
        var camera = frame._host.Session.Camera;
        var view = camera.Current;
        frame.Ui.Follow = null;
        camera.Place(new Vector2(at.X, at.Z), view.Yaw, view.Pitch, view.Distance, at.Y);
    }
}
