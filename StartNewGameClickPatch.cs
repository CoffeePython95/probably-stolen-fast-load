using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace FastLoad;

[HarmonyPatch(typeof(MainMenuUIController), nameof(MainMenuUIController.StartNewGameClick))]
internal static class StartNewGameClickPatch
{
    private static bool Prefix(MainMenuUIController __instance)
    {
        // Only take over save loads. New games keep the vanilla single-scene
        // load path, which also discards any inactive preloaded scene.
        if (NewGameData.Instance == null || NewGameData.Instance.saveSlot == -1)
        {
            return true;
        }

        if (Settings.PreloadScene == null
            || !Settings.PreloadScene.Value
            || ScenePreloader.Instance == null
            || !ScenePreloader.Instance.HasPreload)
        {
            return true;
        }

        try
        {
            NewGameData.Instance.skipIntro = NewGameData.Instance.skipIntro
                || (__instance.skipIntroLock != null && __instance.skipIntroLock.activeSelf)
                || (__instance.skipToggle != null && __instance.skipToggle.isOn);
        }
        catch (Exception ex)
        {
            LoadGuard.Log("skip-intro read failed: " + ex.GetType().Name);
        }

        __instance.OnAnyButtonClick();
        LoadingOverlay.Show();
        LoadingOverlay.SetProgress(0.03f, "Preparing save...");
        EmporiumEntry.sceneLoadStartTime = Time.realtimeSinceStartup;
        ScenePreloader.Instance.ActivatePreloaded();
        return false;
    }
}
