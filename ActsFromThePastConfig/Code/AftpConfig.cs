using ActsFromThePastConfig.ActToggler;
using BaseLib.Config;
using BaseLib.Config.UI;
using BaseLib.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Models;

namespace ActsFromThePastConfig;

public enum ShopMusicChoice
{
    MatchAct,
    Act1,
    Act2,
    Act3,
}

/// <summary>
/// The in-game settings page (Settings > Mod Configuration > "Acts from the Past: Config Sub-Mod").
/// BaseLib builds the UI from these properties; the text for every row comes from <see cref="ModLocalization"/>.
///
/// Slider values are the TOTAL multiplier compared to a single-player enemy. The defaults are the base game's
/// own Act 1 co-op values, so with everything at default the game plays exactly like vanilla.
/// </summary>
[ConfigHoverTipsByDefault]
public class AftpConfig : SimpleModConfig
{
    // ───────────────────────── General ─────────────────────────

    [ConfigSection("GeneralSection")]
    public static bool OnlyInLegacyActs { get; set; } = true;

    public static bool ScaleUpInLaterActs { get; set; } = true;

    public static bool ShopMusicFix { get; set; } = true;

    [ConfigVisibleIf(nameof(ShopMusicFix))]
    public static ShopMusicChoice ShopMusicSource { get; set; } = ShopMusicChoice.MatchAct;

    // ───────────────────────── 2 players ─────────────────────────
    // Base game (Act 1): HP x2.2, Block x2.0, Buffs x2.2, Damage x1.0, Debuffs x1.0

    [ConfigSection("TwoPlayersSection")]
    [ConfigSlider(0.5, 6.0, 0.05, Format = "x{0:0.00}")]
    public static double TwoPlayersHp { get; set; } = 2.2;

    [ConfigSlider(0.25, 3.0, 0.05, Format = "x{0:0.00}")]
    public static double TwoPlayersDamage { get; set; } = 1.0;

    [ConfigSlider(0.5, 6.0, 0.05, Format = "x{0:0.00}")]
    public static double TwoPlayersBlock { get; set; } = 2.0;

    [ConfigSlider(0.5, 6.0, 0.05, Format = "x{0:0.00}")]
    public static double TwoPlayersBuffs { get; set; } = 2.2;

    [ConfigSlider(0.25, 3.0, 0.05, Format = "x{0:0.00}")]
    public static double TwoPlayersDebuffs { get; set; } = 1.0;

    // ───────────────────────── 3 players ─────────────────────────
    // Base game (Act 1): HP x3.3, Block x3.3, Buffs x3.3

    [ConfigSection("ThreePlayersSection")]
    [ConfigSlider(0.5, 8.0, 0.05, Format = "x{0:0.00}")]
    public static double ThreePlayersHp { get; set; } = 3.3;

    [ConfigSlider(0.25, 3.0, 0.05, Format = "x{0:0.00}")]
    public static double ThreePlayersDamage { get; set; } = 1.0;

    [ConfigSlider(0.5, 8.0, 0.05, Format = "x{0:0.00}")]
    public static double ThreePlayersBlock { get; set; } = 3.3;

    [ConfigSlider(0.5, 8.0, 0.05, Format = "x{0:0.00}")]
    public static double ThreePlayersBuffs { get; set; } = 3.3;

    [ConfigSlider(0.25, 3.0, 0.05, Format = "x{0:0.00}")]
    public static double ThreePlayersDebuffs { get; set; } = 1.0;

    // ───────────────────────── 4 players ─────────────────────────
    // Base game (Act 1): HP x4.4, Block x4.4, Buffs x4.4

    [ConfigSection("FourPlayersSection")]
    [ConfigSlider(0.5, 10.0, 0.05, Format = "x{0:0.00}")]
    public static double FourPlayersHp { get; set; } = 4.4;

    [ConfigSlider(0.25, 3.0, 0.05, Format = "x{0:0.00}")]
    public static double FourPlayersDamage { get; set; } = 1.0;

    [ConfigSlider(0.5, 10.0, 0.05, Format = "x{0:0.00}")]
    public static double FourPlayersBlock { get; set; } = 4.4;

    [ConfigSlider(0.5, 10.0, 0.05, Format = "x{0:0.00}")]
    public static double FourPlayersBuffs { get; set; } = 4.4;

    [ConfigSlider(0.25, 3.0, 0.05, Format = "x{0:0.00}")]
    public static double FourPlayersDebuffs { get; set; } = 1.0;

    // ───────────────────────── Solo ─────────────────────────
    // The base game applies no scaling at all in single player; these let you tune solo runs too.

    [ConfigSection("SoloSection")]
    [ConfigSlider(0.25, 4.0, 0.05, Format = "x{0:0.00}")]
    public static double SoloHp { get; set; } = 1.0;

    [ConfigSlider(0.25, 3.0, 0.05, Format = "x{0:0.00}")]
    public static double SoloDamage { get; set; } = 1.0;

    [ConfigSlider(0.25, 4.0, 0.05, Format = "x{0:0.00}")]
    public static double SoloBlock { get; set; } = 1.0;

    [ConfigSlider(0.25, 4.0, 0.05, Format = "x{0:0.00}")]
    public static double SoloBuffs { get; set; } = 1.0;

    [ConfigSlider(0.25, 3.0, 0.05, Format = "x{0:0.00}")]
    public static double SoloDebuffs { get; set; } = 1.0;

    // ───────────────────────── Act Toggler ─────────────────────────
    // Acts that are switched off, by id, separated by commas. The tickboxes for this are built by hand in
    // BuildActToggler, because the list of acts (which can include acts from other mods) is only known in game.

    [ConfigHideInUI]
    public static string DisabledActs { get; set; } = "";

    // ───────────────────────── plumbing ─────────────────────────

    private bool _hooked;

    public override void SetupConfigUI(Control optionContainer)
    {
        // Make sure our English strings are in the localization table before BaseLib looks them up.
        ModLocalization.EnsureInjected();

        // Same as SimpleModConfig.SetupConfigUI, with the Act Toggler section added before the reset button.
        GenerateOptionsForAllProperties(optionContainer);
        try
        {
            BuildActToggler(optionContainer);
        }
        catch (Exception e)
        {
            ModMain.Logger.Error($"Could not build the Act Toggler section: {e}");
        }
        AddRestoreDefaultsButton(optionContainer);
        SetupFocusNeighbors(optionContainer);

        if (!_hooked)
        {
            // In co-op the host's settings are what count; re-send them if the host tweaks a slider mid-run.
            ConfigChanged += (_, _) => Scaling.HostSync.OnLocalConfigChanged();
            _hooked = true;
        }
    }

    private void BuildActToggler(Control optionContainer)
    {
        var section = CreateCollapsibleSection("ActTogglerSection");
        optionContainer.AddChild(section);
        var content = section.ContentContainer;

        var help = CreateRawLabelControl(ModLocalization.ActTogglerHelp, 22);
        help.Name = "ActTogglerHelp";
        help.FitContent = true;
        help.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        help.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        help.CustomMinimumSize = new Vector2(0, 0);
        content.AddChild(help);

        var gameAssembly = typeof(ActModel).Assembly;
        var groups = ModelDb.ActsByIndex;
        var slot = 0;

        for (var index = 0; index < groups.Count; index++)
        {
            var header = CreateRawLabelControl(
                "[b]" + string.Format(ModLocalization.ActTogglerSlotHeader, index + 1) + "[/b]", 32);
            header.Name = $"ActTogglerHeader{index + 1}";
            header.CustomMinimumSize = new Vector2(0, 56);
            content.AddChild(header);

            var first = true;
            foreach (var act in groups[index])
            {
                if (slot >= ActSlots.Count)
                {
                    ModMain.Logger.Warn($"Act Toggler: more than {ActSlots.Count} acts installed; the rest are not shown.");
                    return;
                }

                var key = ActPool.Key(act);
                var property = ActPool.SlotProperty(slot);
                if (property == null) return;
                ActPool.SlotActIds[slot] = key;
                slot++;

                if (!first) content.AddChild(CreateDividerControl());
                first = false;

                var tickbox = CreateRawTickboxControl(property);
                var label = CreateRawLabelControl(ActLabel(act, gameAssembly), 28);
                var row = new NConfigOptionRow(ModPrefix, "ActToggle" + key, label, tickbox);
                tickbox.ClearFocusNeighbors();
                content.AddChild(row);
            }
        }

        for (; slot < ActSlots.Count; slot++) ActPool.SlotActIds[slot] = null;
    }

    private static string ActLabel(ActModel act, System.Reflection.Assembly gameAssembly)
    {
        string title;
        try
        {
            title = act.Title.GetFormattedText();
        }
        catch
        {
            title = "";
        }
        if (string.IsNullOrWhiteSpace(title)) title = ActPool.Key(act);

        var assembly = act.GetType().Assembly;
        if (assembly == gameAssembly) return title;

        var source = assembly.GetName().Name ?? "another mod";
        if (source == "ActsFromThePast") source = "Acts from the Past";
        return $"{title} [color=#9a9a9a]({source})[/color]";
    }
}
