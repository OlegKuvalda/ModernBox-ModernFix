// Fixed by Oleg Kuvalda for WorldBox 0.51.2+
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ModernBox
{
    [HarmonyPatch(typeof(WindowPreloader), "instantiateWindow")]
    public static class Patch_WindowPreloader
    {
        private static readonly FieldInfo PreloadingOpsField =
            AccessTools.Field(typeof(WindowPreloader), "_windows_preloading_operations");

        static bool Prefix(string pWindowID)
        {
            if (PreloadingOpsField == null) return true;
            var ops = PreloadingOpsField.GetValue(null) as Dictionary<string, AsyncInstantiateOperation<ScrollWindow>>;
            return ops == null || !ops.ContainsKey(pWindowID);
        }
    }

    [HarmonyPatch(typeof(PlayerControl), "isPointerOverUIObject")]
    public static class Patch_isPointerOverUIObject
    {
        public static bool Prefix(PlayerControl __instance, ref bool __result)
        {
            if (PlayerControl._is_pointer_over_ui_object.HasValue)
            {
                __result = PlayerControl._is_pointer_over_ui_object.Value;
                return false;
            }

            if (EventSystem.current == null)
            {
                __result = false;
                return false;
            }

            __instance.updateCurrentPosition();

            if (__instance._event_data_current_position == null)
            {
                __result = false;
                return false;
            }

            List<RaycastResult> results = __instance._results ?? new List<RaycastResult>();
            results.Clear();
            EventSystem.current.RaycastAll(__instance._event_data_current_position, results);

            bool isOverUI = results.Count > 0;
            PlayerControl._is_pointer_over_ui_object = isOverUI;
            __result = isOverUI;
            return false;
        }
    }

    [HarmonyPatch(typeof(Actor), "calculateColoredSprite")]
    public static class Patch_Actor_calculateColoredSprite
    {
        static Exception Finalizer(Actor __instance, Sprite pMainSprite, Exception __exception, ref Sprite __result)
        {
            if (__exception != null) __result = pMainSprite;
            return null;
        }
    }

    [HarmonyPatch(typeof(Actor), "calculateMainSprite")]
    // Runs after Vehicles' Patch_Actor_BomberHumanLandedSprite: Harmony always runs finalizers after postfixes.
    public static class Patch_Actor_calculateMainSprite
    {
        static Exception Finalizer(Actor __instance, Exception __exception, ref Sprite __result)
        {
            if (__exception != null) __result = FallbackIdleSprite(__instance);
            return null;
        }

        static Sprite FallbackIdleSprite(Actor actor)
        {
            var frames = actor?.animation_container?.idle?.frames;
            return frames != null && frames.Length > 0 ? frames[0] : null;
        }
    }

    [HarmonyPatch(typeof(BaseAssetLibrary), nameof(BaseAssetLibrary.logAssetError))]
    public static class Patch_SuppressAssetSpam
    {
        static bool Prefix(string pMessage, string pRightPart)
        {
            if (string.IsNullOrEmpty(pMessage))
                return true;

            return !(pMessage.Contains("duplicate asset") ||
                     pMessage.Contains("animation") ||
                     pMessage.Contains("Shadow size is too small") ||
                     pMessage.Contains("Egg shadow size is too small") ||
                     pMessage.Contains("Baby shadow size is too small"));
        }
    }

    [HarmonyPatch(typeof(PixelBag), MethodType.Constructor, new Type[] { typeof(Sprite), typeof(bool), typeof(bool) })]
    public static class Patch_PixelBagBounds
    {
        public static bool Prefix(Sprite pSpriteSource, bool pCheckPhenotypes, bool pCheckLights)
        {
            if (pSpriteSource == null || pSpriteSource.texture == null) return true;

            try
            {
                Texture2D texture = pSpriteSource.texture;
                Rect rect = pSpriteSource.rect;

                int maxX = (int)rect.x + (int)rect.width - 1;
                int maxY = (int)rect.y + (int)rect.height - 1;

                if (maxX >= texture.width || maxY >= texture.height || (int)rect.x < 0 || (int)rect.y < 0)
                {
                    Debug.LogWarning($"ModernBox: Caught potential IndexOutOfRange in PixelBag for sprite {pSpriteSource.name}. Skipping pixel processing to prevent crash.");
                    return false;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"ModernBox: Error during PixelBag safety check: {e.Message}");
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch]
    public static class Patch_DisableSortButtons
    {
        private static readonly FieldInfo AssetField = AccessTools.Field(typeof(PowersTab), "_asset");

        static MethodBase TargetMethod() => AccessTools.Method(typeof(PowersTab), "sortButtons");

        static bool Prefix(object __instance)
        {
            var asset = AssetField?.GetValue(__instance) as PowerTabAsset;
            return asset == null || (asset.id != "ModernBoxTab" && asset.id != "ModernBoxEras");
        }
    }
}
