using System;
using HarmonyLib;
using UnityEngine;

namespace FastLoad;

internal static class FastUiFactory
{
    private static Action<TreeNodeRender, TreeNodeRender> setParentProperty;
    private static Action<TreeNodeRender> applyLocaleFont;
    private static bool initialized;

    internal static int Replacements;
    internal static bool PatchFound => Replacements > 0;

    internal static void Initialize()
    {
        if (initialized)
        {
            return;
        }

        initialized = true;
        try
        {
            setParentProperty = (Action<TreeNodeRender, TreeNodeRender>)Delegate.CreateDelegate(
                typeof(Action<TreeNodeRender, TreeNodeRender>),
                AccessTools.PropertySetter(typeof(TreeNodeRender), "parent"));
        }
        catch (Exception ex)
        {
            setParentProperty = null;
            Debug.LogWarning("[FastLoad] Could not bind TreeNodeRender.parent; fast UI construction will fall back to the vanilla path. " + ex.GetType().Name + ": " + ex.Message);
        }

        try
        {
            applyLocaleFont = (Action<TreeNodeRender>)Delegate.CreateDelegate(
                typeof(Action<TreeNodeRender>),
                AccessTools.Method(typeof(TreeNodeRender), "ApplyLocaleFont"));
        }
        catch
        {
            applyLocaleFont = null;
        }
    }

    internal static TreeNodeRender InstantiateDirect(TreeNodeRender parent, bool isText)
    {
        if (!initialized)
        {
            Initialize();
        }

        bool useFastPath = LoadGuard.FastUi
            && Settings.FastUi != null
            && Settings.FastUi.Value
            && setParentProperty != null
            && parent != null
            && parent.rectTransform != null;

        TreeNodeRender node;
        if (useFastPath)
        {
            node = TreeNodeRender.InstantiateAsRoot(parent.rectTransform, isText);
            if (node != null)
            {
                try
                {
                    setParentProperty(node, parent);
                }
                catch
                {
                    node = null;
                }
            }

            if (node == null)
            {
                useFastPath = false;
            }
        }
        else
        {
            node = null;
        }

        if (!useFastPath)
        {
            node = TreeNodeRender.InstantiateAsRoot(RenderHandler.current.tempRoot.transform, isText);
            if (node != null)
            {
                node.SetParent(parent);
            }
        }

        if (isText && node != null && applyLocaleFont != null)
        {
            try
            {
                applyLocaleFont(node);
            }
            catch
            {
                // Font application is cosmetic; never fail item construction over it.
            }
        }

        return node;
    }
}
