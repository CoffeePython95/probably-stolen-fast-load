using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace FastLoad;

internal static class LoadGuard
{
    internal static bool Loading;
    internal static bool FastUi;
    internal static bool SuppressUiValidation;
    internal static bool PreloadSkipped;
    internal static bool PostApplyDone;
    internal static long LoadStartTicks;
    internal static int FinalValidations;
    internal static int ValidatedItems;
    internal static int DeferredValidated;
    internal static int Generation;
    internal static int TotalSaveChars;
    internal static int DecodedSaveChars;
    internal static readonly List<GameItemElement> DeferredItems = new List<GameItemElement>();

    internal static long Now()
    {
        return Stopwatch.GetTimestamp();
    }

    internal static double MsSince(long startTicks)
    {
        return (Now() - startTicks) * 1000.0 / Stopwatch.Frequency;
    }

    internal static void BeginLoad()
    {
        Loading = true;
        FastUi = Settings.FastUi != null && Settings.FastUi.Value;
        PostApplyDone = false;
        FinalValidations = 0;
        ValidatedItems = 0;
        DeferredValidated = 0;
        TotalSaveChars = 0;
        DecodedSaveChars = 0;
        Generation++;
        DeferredItems.Clear();
        LoadStartTicks = Now();
        if (Settings.VerboseLog != null && Settings.VerboseLog.Value)
        {
            Debug.Log("[FastLoad] LoadGame begin; fastUi=" + FastUi);
        }
    }

    internal static void EndLoad()
    {
        bool wasLoading = Loading;
        Loading = false;
        FastUi = false;
        SuppressUiValidation = false;

        if (wasLoading && Settings.VerboseLog != null && Settings.VerboseLog.Value)
        {
            Debug.Log(
                "[FastLoad] LoadGame end; totalMs=" + MsSince(LoadStartTicks).ToString("0.0") +
                " finalValidations=" + FinalValidations +
                " validatedItems=" + ValidatedItems +
                " deferredItems=" + DeferredItems.Count);
        }

        PreloadSkipped = false;
        PostApplyDone = false;
    }

    internal static void Reset()
    {
        Loading = false;
        FastUi = false;
        SuppressUiValidation = false;
        PreloadSkipped = false;
        PostApplyDone = false;
        FinalValidations = 0;
        ValidatedItems = 0;
        DeferredValidated = 0;
        TotalSaveChars = 0;
        DecodedSaveChars = 0;
        Generation++;
        DeferredItems.Clear();
    }

    internal static void AddDeferred(GameItemElement item)
    {
        if (item != null && !DeferredItems.Contains(item))
        {
            DeferredItems.Add(item);
        }
    }

    internal static void Log(string message)
    {
        if (Settings.VerboseLog != null && Settings.VerboseLog.Value)
        {
            Debug.Log("[FastLoad] " + message);
        }
    }
}
