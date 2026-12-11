using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FastLoad;

public sealed class ScenePreloader : MonoBehaviour
{
    internal static ScenePreloader Instance { get; private set; }

    private AsyncOperation preload;
    private bool consumed;
    private bool readyLogged;
    private float menuSeenAt = -1f;

    internal bool HasPreload => preload != null && !consumed;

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

    private void Update()
    {
        if (!ModEntry.Enabled
            || Settings.PreloadScene == null
            || !Settings.PreloadScene.Value
            || consumed)
        {
            return;
        }

        string activeScene = SceneManager.GetActiveScene().name;
        if (activeScene == "InventoryScene")
        {
            // A vanilla single-scene load (for example a new game) discarded
            // any preloaded copy. Reset so the next menu visit preloads again.
            preload = null;
            consumed = false;
            menuSeenAt = -1f;
            return;
        }

        if (activeScene != "EmporiumMenu")
        {
            menuSeenAt = -1f;
            return;
        }

        if (preload != null)
        {
            if (!readyLogged && preload.progress >= 0.9f)
            {
                readyLogged = true;
                LoadGuard.Log("scene preload ready");
            }
            return;
        }

        if (menuSeenAt < 0f)
        {
            menuSeenAt = Time.realtimeSinceStartup;
            return;
        }

        float delay = Settings.PreloadDelay != null ? Mathf.Max(0f, Settings.PreloadDelay.Value) : 1f;
        if (Time.realtimeSinceStartup - menuSeenAt < delay)
        {
            return;
        }

        if (SceneManager.GetSceneByName("InventoryScene").isLoaded)
        {
            return;
        }

        try
        {
            preload = SceneManager.LoadSceneAsync("InventoryScene", LoadSceneMode.Additive);
            if (preload == null)
            {
                LoadGuard.Log("scene preload could not start");
                return;
            }

            preload.allowSceneActivation = false;
            readyLogged = false;
            LoadGuard.Log("scene preload started");
        }
        catch (Exception ex)
        {
            preload = null;
            Debug.LogWarning("[FastLoad] Could not preload InventoryScene: " + ex.GetType().Name + ": " + ex.Message);
        }
    }

    internal void ActivatePreloaded()
    {
        if (preload == null)
        {
            LoadGuard.Log("no preload available; loading scene normally");
            SceneManager.LoadScene("InventoryScene", LoadSceneMode.Single);
            return;
        }

        consumed = true;
        LoadGuard.Log("activating preload; progress=" + preload.progress.ToString("0.00") + " done=" + preload.isDone);
        StartCoroutine(FinishActivation(preload));
    }

    private IEnumerator FinishActivation(AsyncOperation operation)
    {
        // Let the loading screen render before the first synchronous scene work.
        LoadingOverlay.SetProgress(0.08f, "Loading store scene...");
        yield return null;

        bool isSaveLoad = NewGameData.Instance != null && NewGameData.Instance.saveSlot != -1;
        bool loaded = false;
        Action onLoaded = delegate { loaded = true; };
        if (isSaveLoad)
        {
            ModHook.OnGameLoadedLate += onLoaded;
        }

        // Hide the menu before activating the store scene. The menu scene stays
        // loaded (so cached menu objects are never destroyed), but its cameras
        // and canvases stop rendering during the swap.
        Scene menu = SceneManager.GetSceneByName("EmporiumMenu");
        if (menu.IsValid())
        {
            foreach (GameObject root in menu.GetRootGameObjects())
            {
                if (root != null)
                {
                    root.SetActive(false);
                }
            }
            LoadGuard.Log("menu scene deactivated before activation");
        }

        try
        {
            LoadingOverlay.SetProgress(0.15f, "Loading store scene...");
            operation.allowSceneActivation = true;
            while (!operation.isDone)
            {
                LoadingOverlay.SetProgress(
                    0.15f + 0.28f * Mathf.Clamp01(operation.progress / 0.9f),
                    "Loading store scene...");
                yield return null;
            }

            LoadingOverlay.SetProgress(0.45f, "Reading save data...");

            Scene inventory = SceneManager.GetSceneByName("InventoryScene");
            if (inventory.IsValid())
            {
                SceneManager.SetActiveScene(inventory);
            }

            if (isSaveLoad)
            {
                while (!loaded)
                {
                    yield return null;
                }
            }
            else
            {
                // New-game setup does not fire OnGameLoadedLate.
                yield return new WaitForSecondsRealtime(2.5f);
            }

            // Let EmporiumEntry.Start finish its non-save setup (locale,
            // audio, camera, windows) before revealing the game.
            LoadingOverlay.SetProgress(0.94f, "Finishing up...");
            yield return new WaitForSecondsRealtime(1.5f);
        }
        finally
        {
            if (isSaveLoad)
            {
                ModHook.OnGameLoadedLate -= onLoaded;
            }
        }

        LoadingOverlay.SetProgress(1f, "Ready");

        try
        {
            if (StoreUIManager.Instance != null && StoreUIManager.Instance.blackscreen != null)
            {
                StoreUIManager.Instance.blackscreen.gameObject.SetActive(false);
            }
        }
        catch (Exception ex)
        {
            LoadGuard.Log("blackscreen cleanup failed: " + ex.GetType().Name + ": " + ex.Message);
        }

        LoadingOverlay.Hide();
        LoadGuard.Log("preloaded scene activated; menu deactivated");
        preload = null;
        menuSeenAt = -1f;
        consumed = false;
        readyLogged = false;
    }
}
