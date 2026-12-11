namespace FastLoad;

internal static class Settings
{
    internal static ConfigEntry<bool> FastUi;
    internal static ConfigEntry<bool> SkipRedundantValidation;
    internal static ConfigEntry<bool> SkipDuplicatePreload;
    internal static ConfigEntry<bool> DeferFullValidation;
    internal static ConfigEntry<bool> PreloadScene;
    internal static ConfigEntry<float> PreloadDelay;
    internal static ConfigEntry<bool> VerboseLog;

    internal static void Initialize()
    {
        ModConfig config = ModHelper.GetConfig(ModEntry.ModId);

        FastUi = config.Define(
            "fast_ui",
            true,
            "Load speed",
            () => "Fast item UI construction",
            () => "Instantiate each item's UI nodes directly under their final parent during save loading. This removes one full hierarchy reparent per node.",
            false);

        SkipRedundantValidation = config.Define(
            "skip_redundant_validation",
            true,
            "Load speed",
            () => "Skip redundant item validation",
            () => "While a save is being decoded, skip the repeated UI refresh that happens every time an item is accepted into an inventory, then run one final validation per inventory.",
            false);

        SkipDuplicatePreload = config.Define(
            "skip_duplicate_preload",
            true,
            "Load speed",
            () => "Skip duplicate save preload",
            () => "Avoid the extra full save deserialize that only reads network upgrades. Display-case and fixture upgrades are applied after the real load instead.",
            false);

        DeferFullValidation = config.Define(
            "defer_full_validation",
            true,
            "Load speed",
            () => "Finish nested validation after load",
            () => "Resolve nested item sprites during the load, then run the remaining full item validation in small batches over the first few frames after the game is playable.",
            false);

        PreloadScene = config.Define(
            "preload_scene",
            false,
            "Load speed",
            () => "Preload the store scene in the menu (experimental)",
            () => "EXPERIMENTAL: starts loading InventoryScene in the background and swaps it with the menu. This caused stuck loading screens and mixed menu/game UI in 0.3.x. Leave this off for the stable path.",
            false);

        PreloadDelay = config.Define(
            "preload_delay",
            0.25f,
            "Load speed",
            () => "Preload delay (seconds)",
            0f,
            30f,
            () => "Wait this long after the main menu appears before starting the background scene load.",
            false);

        VerboseLog = config.Define(
            "verbose_log",
            false,
            "Diagnostics",
            () => "Verbose timing log",
            () => "Log each load phase and timing line to Player.log.",
            false);
    }
}
