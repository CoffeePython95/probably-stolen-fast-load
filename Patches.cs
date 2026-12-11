using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace FastLoad;

[HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.PreLoadStore))]
internal static class PreLoadStorePatch
{
    private static bool Prefix(ref PlayerStore __result)
    {
        if (Settings.SkipDuplicatePreload != null && Settings.SkipDuplicatePreload.Value)
        {
            __result = null;
            LoadGuard.PreloadSkipped = true;
            LoadGuard.Log("PreLoadStore skipped");
            return false;
        }

        LoadGuard.PreloadSkipped = false;
        return true;
    }
}

[HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.LoadGame))]
internal static class LoadGamePatch
{
    private static void Prefix()
    {
        LoadGuard.BeginLoad();
        LoadingOverlay.SetProgress(0.45f, "Reading save data...");
    }

    private static void Postfix()
    {
        try
        {
            if (LoadGuard.PreloadSkipped
                && Settings.SkipDuplicatePreload != null
                && Settings.SkipDuplicatePreload.Value
                && !LoadGuard.PostApplyDone)
            {
                LoadGuard.PostApplyDone = true;
                try
                {
                    if (EmporiumEntry.Instance != null && PlayerStore.Instance != null)
                    {
                        long start = LoadGuard.Now();
                        EmporiumEntry.Instance.LoadDisplayCaseUpgrade(PlayerStore.Instance);
                        EmporiumEntry.Instance.LoadFixtureUpgrades(PlayerStore.Instance);
                        LoadGuard.Log("post-load upgrades applied in " + LoadGuard.MsSince(start).ToString("0.0") + " ms");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[FastLoad] Could not re-apply display-case/fixture upgrades: " + ex.GetType().Name + ": " + ex.Message);
                }
            }

            if (Settings.DeferFullValidation != null
                && Settings.DeferFullValidation.Value
                && LoadGuard.DeferredItems.Count > 0)
            {
                ValidationRunner.Schedule(LoadGuard.DeferredItems, LoadGuard.Generation);
                LoadGuard.Log("scheduled deferred validation for " + LoadGuard.DeferredItems.Count + " nested items");
            }
        }
        finally
        {
            LoadingOverlay.SetProgress(0.9f, "Finishing up...");
            LoadGuard.EndLoad();
        }
    }

    private static Exception Finalizer(Exception __exception)
    {
        LoadGuard.EndLoad();
        return __exception;
    }
}

[HarmonyPatch(typeof(PlayerStore), nameof(PlayerStore.DecodeSaveItem))]
internal static class DecodeSaveItemPatch
{
    private static void Prefix()
    {
        if (LoadGuard.TotalSaveChars <= 0 && PlayerStore.Instance != null)
        {
            PlayerStore store = PlayerStore.Instance;
            LoadGuard.TotalSaveChars =
                Length(store.mainInvJSON) + Length(store.backInvJSON) + Length(store.hiddenInvJSON) +
                Length(store.showcaseInvJSON) + Length(store.soldInvJSON) + Length(store.hirelingInvJSON) +
                Length(store.vendingMachineInvJSON) + Length(store.vendingFountainInvJSON) +
                Length(store.trashcanInvJSON) + Length(store.docInvJSON) +
                Length(store.cassettePlayerInvJSON);
        }

        if (LoadGuard.TotalSaveChars > 0)
        {
            float progress = 0.45f + 0.4f * ((float)LoadGuard.DecodedSaveChars / LoadGuard.TotalSaveChars);
            LoadingOverlay.SetProgress(progress, "Restoring items...");
        }

        if (Settings.SkipRedundantValidation != null && Settings.SkipRedundantValidation.Value)
        {
            LoadGuard.SuppressUiValidation = true;
        }
    }

    private static int Length(string value)
    {
        return value == null ? 0 : value.Length;
    }

    private static void Postfix(GameInventory gameInventory, string JSON)
    {
        if (!LoadGuard.SuppressUiValidation)
        {
            return;
        }

        LoadGuard.SuppressUiValidation = false;
        LoadGuard.DecodedSaveChars += Length(JSON);
        if (LoadGuard.TotalSaveChars > 0)
        {
            float progress = 0.45f + 0.4f * ((float)LoadGuard.DecodedSaveChars / LoadGuard.TotalSaveChars);
            LoadingOverlay.SetProgress(progress, "Restoring items...");
        }

        if (gameInventory == null)
        {
            return;
        }

        try
        {
            long start = LoadGuard.Now();
            gameInventory.Validate();

            // Validate every item in the tree, not just the target inventory's
            // direct children. Storage bays, toolbox slots and machine panels
            // hold nested items whose saved sprite was not applied yet.
            // Resolve saved sprites for every nested item (storage bays, toolbox
            // slots, machine panels). Full ValidateSelect is intentionally left
            // to the game when a window is opened; doing it here for every item
            // costs ~1.4 s on a large save.
            List<GameItem> items = GraphUtils.FindAllChildrenType<GameItem>(gameInventory);
            bool deferFull = Settings.DeferFullValidation != null && Settings.DeferFullValidation.Value;
            foreach (GameItem item in items)
            {
                if (!(item is GameItemElement element))
                {
                    continue;
                }

                try
                {
                    // Direct children were fully validated by gameInventory.Validate().
                    // Nested items only need their saved sprite right now; their
                    // full UI validation is spread over the first frames after load.
                    if (item.parentInventory != gameInventory)
                    {
                        element.ValidatePartialSprite();
                        LoadGuard.ValidatedItems++;
                        if (deferFull)
                        {
                            LoadGuard.AddDeferred(element);
                        }
                    }
                }
                catch (Exception itemEx)
                {
                    Debug.LogWarning(
                        "[FastLoad] Partial sprite validation failed for '" + item.identifier + "': " +
                        itemEx.GetType().Name + ": " + itemEx.Message);
                }
            }

            LoadGuard.FinalValidations++;
            LoadGuard.Log(
                "final validation inv=" + gameInventory.identifier +
                " items=" + items.Count +
                " ms=" + LoadGuard.MsSince(start).ToString("0.0"));
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[FastLoad] Final inventory validation failed: " + ex.GetType().Name + ": " + ex.Message);
        }
    }

    private static Exception Finalizer(Exception __exception)
    {
        LoadGuard.SuppressUiValidation = false;
        return __exception;
    }
}

[HarmonyPatch(typeof(GameItemElement), nameof(GameItemElement.ValidateSelect))]
internal static class ValidateSelectPatch
{
    private static bool Prefix()
    {
        return !LoadGuard.SuppressUiValidation;
    }
}
