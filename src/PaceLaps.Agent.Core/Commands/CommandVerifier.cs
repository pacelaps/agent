using PaceLaps.Agent.Core.Sim;
using PaceLaps.Agent.Core.Snapshots;

namespace PaceLaps.Agent.Core.Commands;

/// <summary>A telemetry condition that shows a command took effect, and how long to wait for it.</summary>
public sealed record VerificationPlan(string Description, TimeSpan Timeout, Func<SimFrame, bool> Effect);

/// <summary>
/// Which telemetry signal verifies each command (spec: Command catalogue, "Verified by"; spike 3). Commands
/// without a signal end at the result "sent".
/// </summary>
public static class CommandVerifier
{
    /// <summary>How long to wait for a quick effect. Spike 3 saw them within one 0.1 s sample.</summary>
    public static readonly TimeSpan QuickTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// The restart type showed in PaceMode only minutes later (spike 3); check briefly, else report sent. Under
    /// green it cannot show at all (full agent test): then the result is "sent" at once.
    /// </summary>
    public static readonly TimeSpan RestartTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Null when the command's effect cannot be seen in telemetry.</summary>
    public static VerificationPlan? For(RenderedCommand command, SimSession? session, SimFrame before)
    {
        int? carIdx = command.Car is null ? null : session?.CarByNumber(command.Car)?.CarIdx;
        bool CarHas(SimFrame f, Func<SimCarState, bool> test) => carIdx is { } i && f.Car(i) is { } s && test(s);

        switch (command.Type)
        {
            case "yellow":
                return new VerificationPlan("caution flag", QuickTimeout, f => FlagNormalizer.IsCaution(f.SessionFlags));
            case "black_flag" when carIdx is not null:
                return new VerificationPlan($"black flag on #{command.Car}", QuickTimeout, f => CarHas(f, s => (s.SessionFlags & SimValues.FlagBlack) != 0));
            case "clear" when carIdx is not null && CarHas(before, s => (s.SessionFlags & SimValues.FlagBlack) != 0):
                return new VerificationPlan($"black flag cleared on #{command.Car}", QuickTimeout, f => CarHas(f, s => (s.SessionFlags & SimValues.FlagBlack) == 0));
            case "wave_by" when carIdx is not null:
                return new VerificationPlan($"#{command.Car} waved around", QuickTimeout, f => CarHas(f, s => (s.PaceFlags & SimValues.PaceWavedAround) != 0));
            case "eol" when carIdx is not null:
                return new VerificationPlan($"#{command.Car} at end of line", QuickTimeout, f => CarHas(f, s => (s.PaceFlags & SimValues.PaceEndOfLine) != 0));
            case "restart_single" when FlagNormalizer.IsCaution(before.SessionFlags):
                return new VerificationPlan("pace mode single file restart", RestartTimeout, f => f.PaceMode == SimValues.PaceModeSingleFileRestart);
            case "advance" when command.FromSession is { } from:
                // Spike 17: checkered within 0.4 s of the line, the next session 20 s later.
                return new VerificationPlan($"session {from} ended", QuickTimeout,
                    f => f.SessionNum > from || (f.SessionNum == from && f.SessionState >= SimValues.StateCheckered));
            case "restart_double" when FlagNormalizer.IsCaution(before.SessionFlags):
                return new VerificationPlan("pace mode double file restart", RestartTimeout, f => f.PaceMode == SimValues.PaceModeDoubleFileRestart);
            default:
                return null;
        }
    }

    /// <summary>
    /// A command whose effect is already in place and that the catalogue marks idempotent is not sent again:
    /// yellow "only throws if not already active".
    /// </summary>
    public static string? AlreadyInEffect(RenderedCommand command, SimFrame now) => command switch
    {
        { Type: "yellow" } when FlagNormalizer.IsCaution(now.SessionFlags) => "caution already active, not thrown again",
        // advance names the session it ends: once the sim is past it (or it is ending), sending again would skip the next.
        { Type: "advance", FromSession: { } from } when now.SessionNum > from => $"already past session {from}, not advanced again",
        { Type: "advance", FromSession: { } from } when now.SessionNum == from && now.SessionState >= SimValues.StateCheckered
            => $"session {from} is already ending, not advanced again",
        _ => null,
    };

    /// <summary>
    /// Why a command must not be sent now, or null. advance: only on live telemetry (<paramref name="now"/> a fresh frame,
    /// the sim connected), only in the event it names (if it names one), from the session it names, and only to a later one. Past that session it is not refused
    /// here: <see cref="AlreadyInEffect"/> reports it done.
    /// </summary>
    public static string? Refused(RenderedCommand command, SimSession? session, SimFrame? now, bool connected)
    {
        if (command is not { Type: "advance", FromSession: { } from })
        {
            return null;
        }

        if (!connected || now is null)
        {
            return "no live telemetry from the sim";
        }

        // A late command from an earlier event must not end a session of this one (it would look like "already past").
        if (command.SubSessionId is { } subSession && session?.SubSessionId != subSession)
        {
            return session is null ? "the event is unknown" : $"the sim is in another event ({session.SubSessionId}, not {subSession})";
        }

        if (now.SessionNum > from)
        {
            return null;
        }

        if (now.SessionNum < from)
        {
            return $"the sim is in session {now.SessionNum}, not {from}";
        }

        if (session is null || session.SessionTypes.Count == 0)
        {
            return "the event's session list is unknown";
        }

        return session.SessionTypes.Keys.Any(n => n > now.SessionNum) ? null : "no later session to advance to";
    }
}
