using UnityEngine;

namespace FastLoad;

public sealed class ModEntry : IMod
{
    internal const string ModId = "fast_load";

    internal static bool Enabled { get; private set; }

    public void Init(ModManifest manifest)
    {
        Settings.Initialize();
        FastUiFactory.Initialize();

        if (!FastUiFactory.PatchFound && Settings.FastUi.Value)
        {
            Debug.LogWarning("[FastLoad] The item constructor pattern was not found; fast UI construction is disabled for this game version.");
        }

        Debug.Log(
            "[FastLoad] initialized; fastUiPatch=" + FastUiFactory.Replacements +
            " fastUi=" + Settings.FastUi.Value +
            " skipValidation=" + Settings.SkipRedundantValidation.Value +
            " skipPreload=" + Settings.SkipDuplicatePreload.Value +
            " preloadScene=" + Settings.PreloadScene.Value);
    }

    public void OnEnable()
    {
        if (Enabled)
        {
            return;
        }

        Enabled = true;
        if (ValidationRunner.Instance == null)
        {
            GameObject runner = new GameObject("FastLoadValidationRunner");
            Object.DontDestroyOnLoad(runner);
            runner.AddComponent<ValidationRunner>();
        }
        if (ScenePreloader.Instance == null)
        {
            GameObject preloader = new GameObject("FastLoadScenePreloader");
            Object.DontDestroyOnLoad(preloader);
            preloader.AddComponent<ScenePreloader>();
        }
        LoadingOverlay.EnsureCreated();
        Debug.Log("[FastLoad] enabled");
    }

    public void OnDisable()
    {
        Enabled = false;
        LoadingOverlay.Hide();
        LoadGuard.Reset();
        Debug.Log("[FastLoad] disabled");
    }
}
