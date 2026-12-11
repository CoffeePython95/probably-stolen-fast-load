using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FastLoad;

public sealed class ValidationRunner : MonoBehaviour
{
    private const int BatchSize = 8;

    internal static ValidationRunner Instance { get; private set; }

    private int runGeneration = -1;
    private List<GameItemElement> queue = new List<GameItemElement>();

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    internal static void Schedule(List<GameItemElement> items, int generation)
    {
        if (Instance == null || items == null || items.Count == 0)
        {
            return;
        }

        Instance.StartRun(items, generation);
    }

    private void StartRun(List<GameItemElement> items, int generation)
    {
        runGeneration = generation;
        queue = new List<GameItemElement>(items);
        StopAllCoroutines();
        StartCoroutine(ValidateInBatches());
    }

    private IEnumerator ValidateInBatches()
    {
        // Let EmporiumEntry.Start finish and the first frame render.
        yield return new WaitForEndOfFrame();

        int index = 0;
        int batch = 0;
        int total = queue.Count;
        while (index < queue.Count)
        {
            if (!ModEntry.Enabled || LoadGuard.Generation != runGeneration)
            {
                yield break;
            }

            batch++;
            for (int i = 0; i < BatchSize && index < queue.Count; i++, index++)
            {
                GameItemElement item = queue[index];
                if (item == null)
                {
                    continue;
                }

                try
                {
                    item.Validate();
                    LoadGuard.DeferredValidated++;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning(
                        "[FastLoad] Deferred validation failed for '" + item.identifier + "': " +
                        ex.GetType().Name + ": " + ex.Message);
                }
            }

            if (Settings.VerboseLog != null && Settings.VerboseLog.Value && batch % 10 == 0)
            {
                Debug.Log("[FastLoad] deferred validation " + index + "/" + total);
            }

            yield return null;
        }

        if (Settings.VerboseLog != null && Settings.VerboseLog.Value)
        {
            Debug.Log("[FastLoad] deferred validation complete; items=" + total);
        }

        queue.Clear();
    }
}
