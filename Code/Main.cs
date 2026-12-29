//========= MODERNBOX 2.1.0.1 ============//
//
// Made by Tuxxego
// 0.51.2+ fixes: Oleg Kuvalda
//
//=============================================================================//
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using NCMS;
using NCMS.Utils;
using NeoModLoader.General;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ModernBox{
    [ModEntry]
    class Main : MonoBehaviour{
        internal static Harmony harmony;
        public Buttonz Buttonz = new Buttonz();
        public AchievementManager AchievementManager;
        public BombUtilities testBombDebugger;
        public StatManager StatManager;
        public UnitTracker UnitTracker;
        private static string correctSettingsVersion = "5.01"; 
        public static SavedSettings savedSettings = new SavedSettings();

        void Awake()
        {
            try
            {
                int firstModernBoxActor = AssetManager.actor_library.list.Count; // Manu-Fix 017: ab hier eigene Einheiten
                int firstModernBoxPower = AssetManager.powers.list.Count; // Manu-Fix 022: ab hier eigene Kraefte
                loadSettings();

                harmony = new Harmony("com.Tuxxego.MX");

                Assembly targetAssembly = Assembly.GetExecutingAssembly();
                harmony.PatchAll(targetAssembly);

                new TabBuilder()
				.SetTabID("ModernBoxTab")
				.SetName("ModernBox")
				.SetDescription("Eras, Politics, and more.")
				.SetPosition(200)
                .SetDarkTheme()
				.SetIcon("ui/icons/tabIconModernWarfare")
				.Build();

                new TabBuilder()
				.SetTabID("ModernBoxUnits")
				.SetName("ModernBox Units")
				.SetDescription("A BUNCH of guys to spawn!")
				.SetPosition(200)
                .SetDarkTheme()
				.SetIcon("ui/icons/warhamma")
				.Build();

                new TabBuilder()
				.SetTabID("ModernBoxBombs")
				.SetName("ModernBox Bombs")
				.SetDescription("A collection of heavy weapons to spawn.")
				.SetPosition(200)
                .SetDarkTheme()
				.SetIcon("ui/icons/Overload")
				.Build();

                new TabBuilder()
				.SetTabID("ModernBoxEras")
				.SetName("ModernBox Eras")
				.SetDescription("Everything related to eras!")
				.SetPosition(200)
                .SetDarkTheme()
				.SetIcon("ui/icons/Industrial")
				.Build();

                new TabBuilder()
				.SetTabID("ModernBoxItems")
				.SetName("ModernBox Items")
				.SetDescription("Toggle specific item types.")
				.SetPosition(200)
                .SetDarkTheme()
				.SetIcon("ui/icons/firearm")
				.Build();

                new TabBuilder()
                    .SetTabID("ModernBoxPlugins")
                    .SetName("Plugins")
                    .SetDescription("Content added by plugins.")
                    .SetPosition(200)
                    .SetDarkTheme()
                    // Put GameResources/ui/Icons/tabIconPlugins.png to replace the fallback icon.
                    .SetIcon(Resources.Load<Sprite>("ui/Icons/tabIconPlugins") != null ? "ui/Icons/tabIconPlugins" : "ui/icons/warhamma")
                    .Build();

                ModernBoxPrefs.Load();

        		AchievementManager = gameObject.AddComponent<AchievementManager>();
        		StatManager = gameObject.AddComponent<StatManager>();
                gameObject.AddComponent<TabThemeController>();
        		UnitTracker = gameObject.AddComponent<UnitTracker>();
                gameObject.AddComponent<WorldAutoSave>();
        		testBombDebugger = gameObject.AddComponent<BombUtilities>();
                ModernBoxLogger.Log("[MX] Initializing Bombs...");
                Bombs.Init();
                ModernBoxLogger.Log("[MX] Bombs loaded!");

                ModernBoxLogger.Log("[MX] Loading AboutWindow...");
                AboutWindow.init();
                ModernBoxLogger.Log("[MX] AboutWindow loaded!");

                ModernBoxLogger.Log("[MX] Loading CreditsWindow...");
                CreditsWindow.init();
                ModernBoxLogger.Log("[MX] CreditsWindow loaded!");

                              ModernBoxLogger.Log("[MX] Loading AchievementsWindow...");
                 AchievementsWindow.init();
                 ModernBoxLogger.Log("[MX] AchievementsWindow loaded!");
                                 Vehicles.init();
                ModernBoxLogger.Log("[MX] Initializing Buttonz...");
                Buttonz.Init();
                ModernBoxLogger.Log("[MX] Buttonz loaded!");

                ModernBoxLogger.Log("[MX] Initializing Zombies...");
                Zombies.create_Zombies();
                ModernBoxLogger.Log("[MX] Zombies loaded!");

                gameObject.AddComponent<PluginManager>();
                InitStep("PluginManager.LoadAll", PluginManager.LoadAll);
                InitStep("PluginsWindow.Init", PluginsWindow.Init);

                // Manu-Fix 016/017: Bildausschnitt und Namen der Einheiten (siehe ActorDisplayFixes.cs)
                AvatarScaleFix.Apply();
                NameLocaleFix.Apply(firstModernBoxActor);
                TextFix.ApplyStatic();
                SpawnPowerLinkFix.Apply(firstModernBoxPower); // Manu-Fix 022: Spawnknoepfe ohne ArgumentNullException

                BombEffects.Init();
                ModernBoxLogger.Log("[MX] Bomb effects initialized!");

                ModernBoxLogger.Log("[MX] Buildings initialized");

			    Windows.ShowWindow("AboutWindow");

                GameObject setupGO = new GameObject("FirstTimeSetupGO");
                setupGO.AddComponent<FirstTimeSetup>();
            }
            catch (Exception ex)
            {
                ModernBoxLogger.Error($"[MX] Exception in Awake: {ex.Message}");
                ModernBoxLogger.Error($"[MX] Stack Trace: {ex.StackTrace}");
            }
        }


        void Start()
        {
            InitializeComponents();

        }

        // One failed step must not stop the others. The line logged before each step also
        // shows where a native crash happened (try/catch cannot catch those).
        private static void InitStep(string name, Action step)
        {
            try
            {
                ModernBoxLogger.Log("[InitStep] " + name);
                step();
            }
            catch (Exception ex)
            {
                ModernBoxLogger.Error($"[InitStep] {name} FAILED: {ex}");
            }
        }

        void InitializeComponents()
        {
            InitStep("Traits.init", () => Traits.init());

            int firstModernBoxItem = -1; // Manu-Fix 017: ab hier eigene Gegenstaende
            InitStep("count items", () => firstModernBoxItem = AssetManager.items.list.Count);
            InitStep("Itemz.init", () => Itemz.init());
            InitStep("WeaponsProjectilesEffects.init", () => WeaponsProjectilesEffects.init());
            InitStep("WeaponsProjectilesEffects.FixAllWeapons", () => WeaponsProjectilesEffects.FixAllWeapons());
            InitStep("TextFix.ApplyItems", () =>
            {
                if (firstModernBoxItem >= 0) TextFix.ApplyItems(firstModernBoxItem); // Manu-Fix 017: Namen der Gegenstaende
            });

            InitStep("Development.CaptureBeforeBuildings", () => Development.CaptureBeforeBuildings());
            InitStep("Buildings.init", () => Buildings.init());
            InitStep("Development.Install", () => Development.Install(gameObject));

            InitStep("PreloadHelpers.preloadBuildingSprites", () => PreloadHelpers.preloadBuildingSprites());

            InitStep("hide WorldBoxConsole", () =>
            {
                var worldBoxConsole = FindObjectOfType<WorldBoxConsole.Console>();
                if (worldBoxConsole != null)
                {
                    worldBoxConsole.gameObject.SetActive(false);
                }
            });

            ModernBoxLogger.Log("[InitStep] InitializeComponents done");
        }

        public static void PreloadItemAtlas()
        {
            WeaponsProjectilesEffects.FixAllWeapons();
            typeof(DynamicSprites).Assembly.GetType("HandRendererTexturePreloader")
                .GetMethod("preloadItemsIntoAtlas", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                .Invoke(null, null);
        }

        public static void resetToDefaults()
        {
            SavedSettings defaultSettings = new SavedSettings(); 
            // Manu-Fix 029: the former target window did not exist. Restore the
            // existing switches and their runtime callbacks before confirming.
            foreach (var option in defaultSettings.boolOptions)
            {
                savedSettings.boolOptions[option.Key] = option.Value;
            }

            ModernBox.Buttonz.ApplySavedSettings();
            global::StatManager.Instance.SetEra(null); // Same neutral state as Automatic research.
            saveSettings();
            DevelopmentWindow.Refresh(true);
            WorldTip.showNow(Development.T("ModernBox-Einstellungen zurueckgesetzt.", "ModernBox settings restored to defaults."), false, "top", 3f);
        }

        public static void saveSettings(SavedSettings previousSettings = null)
        {
            if (previousSettings != null && savedSettings.Equals(previousSettings))
            {
                ModernBoxLogger.Log("ModernBox: No changes to settings, skipping saving!");
                return; 
            }

            ModernBoxLogger.Log("===============================");
            ModernBoxLogger.Log("ModernBox 5.01");
            ModernBoxLogger.Log("Changes were made, saving!");
            ModernBoxLogger.Log("===============================");

            foreach (var option in savedSettings.boolOptions)
            {
                PlayerPrefs.SetInt(option.Key, option.Value ? 1 : 0);
            }

            PlayerPrefs.SetString("SettingVersion", correctSettingsVersion);
            PlayerPrefs.Save();
        }
        public static bool loadSettings()
        {
            if (!PlayerPrefs.HasKey("SettingVersion"))
            {
                saveSettings();
                return false;
            }

            string loadedVersion = PlayerPrefs.GetString("SettingVersion");
            
            if (loadedVersion != correctSettingsVersion)
            {
                saveSettings();
                return false;
            }

            // Manu-Fix 028: preserve the old toggle's saved choice once, then use
            // the canonical key everywhere. A stale alias must not win on later starts.
            if (PlayerPrefs.HasKey("SpaceMarinesOption"))
            {
                PlayerPrefs.SetInt("SpaceMarineOption", PlayerPrefs.GetInt("SpaceMarinesOption"));
                PlayerPrefs.DeleteKey("SpaceMarinesOption");
                PlayerPrefs.Save();
            }
            var defaults = new SavedSettings().boolOptions;
            var keys = savedSettings.boolOptions.Keys.ToList();

            foreach (var key in keys)
            {
                savedSettings.boolOptions[key] = PlayerPrefs.GetInt(key, defaults.TryGetValue(key, out bool fallback) && fallback ? 1 : 0) == 1;
            }

            return true;
        }
        public static void modifyBoolOption(string key, bool value, UnityAction call = null)
        {
            if (savedSettings.boolOptions.TryGetValue(key, out bool oldValue) && oldValue == value)
            {
                return; 
            }

            Main.savedSettings.boolOptions[key] = value;

            saveSettings();

            if (call != null)
            {
                call.Invoke();
            }

        }
    }





      [HarmonyPatch(typeof(ItemLibrary), "loadSprites")]
    public static class LoadSpritesPatch
    {

        static void Postfix(object __instance)
        {
            ModernBoxLogger.Log("[loadSprites] Method completed");
            Main.PreloadItemAtlas();
        }
    }

}


