// Fixed by Oleg Kuvalda for WorldBox 0.51.2+
using System;
using System.Collections;
using System.IO;
using HarmonyLib;
using NCMS.Utils;
using UnityEngine;

namespace ModernBox
{
    // Saves the current world to saves/ModernBox_AutoSave and loads it again on the next start.
    public class WorldAutoSave : MonoBehaviour
    {
        internal const string OptionKey = "AutoSaveOption";
        internal const string ToggleId = "mb_autosave_toggle";
        private const string FolderName = "ModernBox_AutoSave";

        // Stays false until the startup load is over, so the game's startup world
        // can never overwrite the existing autosave.
        private static bool canOverwrite;

        // Always on: there is no menu switch any more.
        private static bool Enabled => true;

        // generateMainPath and folderPath both return paths with a trailing separator.
        private static string SaveFolder =>
            SaveManager.folderPath(SaveManager.generateMainPath("saves") + FolderName);

        private static bool WorldReady =>
            Config.game_loaded && World.world != null && !SmoothLoader.isLoading() && MapBox.width > 0;

        internal static void OnToggle() =>
            Main.modifyBoolOption(OptionKey, PowerButtons.GetToggleValue(ToggleId));

        private IEnumerator Start()
        {
            while (!WorldReady) yield return null;
            yield return null;
            while (!WorldReady) yield return null;

            string folder = null;
            try
            {
                folder = SaveFolder;
                if (!Enabled || !SaveManager.doesSaveExist(folder))
                {
                    canOverwrite = true;
                    yield break;
                }
                ModernBoxLogger.Log("[AutoSave] Loading " + folder);
                World.world.save_manager.loadWorld(folder, false);
            }
            catch (Exception e)
            {
                ModernBoxLogger.Error($"[AutoSave] Load failed, autosave is kept untouched this session: {e}");
                yield break;
            }

            yield return null;
            while (!WorldReady) yield return null;

            // The game catches load errors itself and only opens this window.
            ScrollWindow window = ScrollWindow.getCurrentWindow();
            if (window != null && window.screen_id == "error_happened")
            {
                ModernBoxLogger.Error("[AutoSave] The game could not load the autosave, it is kept untouched this session.");
                yield break;
            }
            canOverwrite = true;
            ModernBoxLogger.Log("[AutoSave] World loaded.");
        }

        private void OnApplicationQuit() => Save("quit");

        internal static void Save(string reason)
        {
            try
            {
                if (!Enabled || !canOverwrite || !WorldReady) return;

                string folder = SaveFolder;
                string temp = SaveManager.folderPath(SaveManager.generateMainPath("saves") + FolderName + "_tmp");
                if (Directory.Exists(temp)) Directory.Delete(temp, true);

                // Write first, then replace: a failed save must not destroy the previous one.
                SaveManager.saveWorldToDirectory(temp, true, true);
                if (!SaveManager.doesSaveExist(temp))
                {
                    ModernBoxLogger.Error($"[AutoSave] Save ({reason}) wrote no map file.");
                    return;
                }
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                Directory.Move(temp, folder);
                ModernBoxLogger.Log($"[AutoSave] World saved ({reason}).");
            }
            catch (Exception e)
            {
                ModernBoxLogger.Error($"[AutoSave] Save ({reason}) failed: {e}");
            }
        }
    }

    // Save when Fury Of Tuxia is selected, before the bomb can be dropped.
    [HarmonyPatch(typeof(PowerButtonSelector), "setPower")]
    internal static class FuryAutoSavePatch
    {
        private static void Postfix(PowerButton __0)
        {
            if (__0 != null && __0.godPower != null && __0.godPower.id == "fury_button")
                WorldAutoSave.Save("Fury Of Tuxia selected");
        }
    }
}
