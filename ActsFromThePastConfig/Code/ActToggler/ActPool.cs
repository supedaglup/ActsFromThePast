using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Unlocks;

namespace ActsFromThePastConfig.ActToggler;

/// <summary>
/// The Act Toggler: lets the player switch individual acts off so they never get picked for a run.
///
/// The game picks a run's acts in <see cref="ActModel.GetRandomList"/>: for every act slot (Act 1, Act 2, Act 3)
/// it takes all unlocked acts for that slot and picks one at random. We do the same, but leave out the acts that
/// are switched off. If every act of a slot is switched off, the slot falls back to all of its unlocked acts, so a
/// run can always start.
///
/// Co-op: the host's choices decide. The host adds its list of switched-off acts to the "start the run" message,
/// and every client uses that list (instead of its own) when it rolls the same acts from the same seed.
/// </summary>
public static class ActPool
{
    private const char Separator = ',';

    // ───────────────────────── stored setting ─────────────────────────

    /// <summary>The key we store for an act (its model id, e.g. "OVERGROWTH").</summary>
    public static string Key(ActModel act) => act.Id.Entry;

    public static HashSet<string> Parse(string? raw) =>
        new((raw ?? "").Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            StringComparer.OrdinalIgnoreCase);

    public static HashSet<string> LocalDisabled() => Parse(AftpConfig.DisabledActs);

    public static bool IsEnabled(string key) => !LocalDisabled().Contains(key);

    public static void SetEnabled(string key, bool enabled)
    {
        var set = LocalDisabled();
        var changed = enabled ? set.Remove(key) : set.Add(key);
        if (!changed) return;
        AftpConfig.DisabledActs = string.Join(Separator, set.OrderBy(s => s, StringComparer.OrdinalIgnoreCase));
    }

    // ───────────────────────── settings page slots ─────────────────────────

    /// <summary>Which act each tickbox slot (<see cref="ActSlots"/>) currently stands for.</summary>
    public static readonly string?[] SlotActIds = new string?[ActSlots.Count];

    public static bool GetSlot(int i) => SlotActIds[i] is not { } key || IsEnabled(key);

    public static void SetSlot(int i, bool value)
    {
        if (SlotActIds[i] is { } key) SetEnabled(key, value);
    }

    public static PropertyInfo? SlotProperty(int i) =>
        typeof(ActSlots).GetProperty($"S{i:00}", BindingFlags.Public | BindingFlags.Static);

    // ───────────────────────── co-op hand-off ─────────────────────────

    /// <summary>Set on a client when the host's "start the run" message carried the host's switched-off acts.</summary>
    internal static HashSet<string>? HostDisabled;

    /// <summary>True while a client is starting the run the host told it to start.</summary>
    internal static bool ClientStartingRun;

    // ───────────────────────── picking ─────────────────────────

    internal static List<ActModel> PickActs(Rng rng, UnlockState unlockState, bool isMultiplayer, HashSet<string> disabled)
    {
        var groups = ModelDb.ActsByIndex;
        var result = new List<ActModel>(groups.Count);

        for (var index = 0; index < groups.Count; index++)
        {
            var unlocked = groups[index].Where(a => a.IsUnlocked(unlockState)).ToList();
            var allowed = unlocked.Where(a => !disabled.Contains(Key(a))).ToList();
            if (allowed.Count == 0)
            {
                if (unlocked.Count > 0)
                    ModMain.Logger.Warn($"Act Toggler: every act for Act {index + 1} is switched off; allowing all of them.");
                allowed = unlocked;
            }

            // Same rule as the base game: in single player, an act you have never seen is shown first.
            // We only apply it to acts that are switched on.
            ActModel? picked = null;
            foreach (var act in allowed)
            {
                if (!act.IsDefault && !isMultiplayer &&
                    !SaveManager.Instance.Progress.DiscoveredActs.Contains(act.Id) && TestMode.IsOff)
                {
                    picked = act;
                    break;
                }
            }

            picked ??= rng.NextItem(allowed)
                       ?? throw new InvalidOperationException($"No unlocked acts for index {index}!");
            result.Add(picked);
        }

        return result;
    }
}

[HarmonyPatch(typeof(ActModel), nameof(ActModel.GetRandomList))]
public static class ActPoolGetRandomListPatch
{
    public static bool Prefix(Rng rng, UnlockState unlockState, bool isMultiplayer, ref IEnumerable<ActModel> __result)
    {
        HashSet<string> disabled;
        if (ActPool.ClientStartingRun)
        {
            // Co-op client: use the host's list. A host without this mod sends none, so use the base game's pool.
            disabled = ActPool.HostDisabled ?? new HashSet<string>();
            ActPool.HostDisabled = null;
        }
        else
        {
            disabled = ActPool.LocalDisabled();
        }

        if (disabled.Count == 0) return true; // nothing switched off: let the base game do exactly what it always does

        __result = ActPool.PickActs(rng, unlockState, isMultiplayer, disabled);
        ModMain.Logger.Info($"Act Toggler: picked {string.Join(", ", __result.Select(ActPool.Key))} (switched off: {string.Join(", ", disabled)})");
        return false;
    }
}

[HarmonyPatch(typeof(StartRunLobby), "HandleLobbyBeginRunMessage")]
public static class ActPoolClientBeginRunPatch
{
    public static void Prefix() => ActPool.ClientStartingRun = true;

    public static void Finalizer()
    {
        ActPool.ClientStartingRun = false;
        ActPool.HostDisabled = null;
    }
}

/// <summary>Host side: add our list to the end of the "start the run" message.</summary>
[HarmonyPatch(typeof(LobbyBeginRunMessage), nameof(LobbyBeginRunMessage.Serialize))]
public static class ActPoolBeginRunSerializePatch
{
    internal const int Magic = 0x41465441; // "AFTA"

    public static void Postfix(PacketWriter writer)
    {
        writer.WriteInt(Magic, 32);
        writer.WriteString(AftpConfig.DisabledActs ?? "");
    }
}

/// <summary>Client side: read the host's list back, if the host has this mod.</summary>
[HarmonyPatch(typeof(LobbyBeginRunMessage), nameof(LobbyBeginRunMessage.Deserialize))]
public static class ActPoolBeginRunDeserializePatch
{
    private static readonly PropertyInfo? BitPositionProp = AccessTools.Property(typeof(PacketReader), "BitPosition");

    public static void Prefix() => ActPool.HostDisabled = null;

    public static void Postfix(PacketReader reader)
    {
        var start = reader.BitPosition;
        try
        {
            if (reader.Buffer == null || start + 32 > reader.Buffer.Length * 8) return;
            if (reader.ReadInt(32) != ActPoolBeginRunSerializePatch.Magic)
            {
                BitPositionProp?.SetValue(reader, start);
                return;
            }

            ActPool.HostDisabled = ActPool.Parse(reader.ReadString());
        }
        catch (Exception e)
        {
            BitPositionProp?.SetValue(reader, start);
            ModMain.Logger.Warn($"Act Toggler: could not read the host's act list: {e.Message}");
        }
    }
}
