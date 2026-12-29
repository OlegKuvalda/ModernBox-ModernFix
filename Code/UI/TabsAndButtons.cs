// ModernBox by Tuxxego. 0.51.2+ fixes: Oleg Kuvalda
using System.Collections.Generic;
using NCMS;
using NCMS.Utils;
using NeoModLoader.General;
using ReflectionUtility;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ModernBox
{
    public class ButtonBuilder
    {
        private readonly string id;
        private Sprite sprite;
        private string title, description, actorAssetId, godPowerIconPath, godPowerName;
        private Vector2 position;
        private ButtonType type;
        private Transform parent;
        private UnityAction function;
        private bool isUnitSpawner;
        private PowerRank? powerRank;
        private bool? showUnitStatsOverview, unselectWhenWindow, showSpawnEffect, multipleSpawnTip;
        private float? actorSpawnHeight;
        private PowerActionWithID customClickAction;

        public ButtonBuilder(string id) { this.id = id; }

        public ButtonBuilder SetSprite(Sprite value) { sprite = value; return this; }
        public ButtonBuilder SetTitle(string value) { title = value; return this; }
        public ButtonBuilder SetDescription(string value) { description = value; return this; }
        public ButtonBuilder SetPosition(int x, int y) { position = new Vector2(72 + 36 * x, 18 - 36 * y); return this; }
        public ButtonBuilder SetPositionWindow(int x, int y) { position = new Vector2(36 * x, 18 - 36 * y); return this; }
        public ButtonBuilder SetType(ButtonType value) { type = value; return this; }
        public ButtonBuilder SetTransform(Transform value) { parent = value; return this; }
        public ButtonBuilder SetFunction(UnityAction value) { function = value; return this; }
        public ButtonBuilder AsUnitSpawner(string value) { isUnitSpawner = true; actorAssetId = value; return this; }
        public ButtonBuilder SetPowerRank(PowerRank value) { powerRank = value; return this; }
        public ButtonBuilder SetShowUnitStatsOverview(bool value) { showUnitStatsOverview = value; return this; }
        public ButtonBuilder SetUnselectWhenWindow(bool value) { unselectWhenWindow = value; return this; }
        public ButtonBuilder SetShowSpawnEffect(bool value) { showSpawnEffect = value; return this; }
        public ButtonBuilder SetMultipleSpawnTip(bool value) { multipleSpawnTip = value; return this; }
        public ButtonBuilder SetActorSpawnHeight(float value) { actorSpawnHeight = value; return this; }
        public ButtonBuilder SetGodPowerIconPath(string value) { godPowerIconPath = value; return this; }
        public ButtonBuilder SetGodPowerName(string value) { godPowerName = value; return this; }
        public ButtonBuilder SetCustomClickAction(PowerActionWithID value) { customClickAction = value; return this; }

        public void Build()
        {
            if (isUnitSpawner)
            {
                BuildSpawner();
                return;
            }
            ModernBoxLocale.Register(id, title);
            ModernBoxLocale.Register(id + "_description", description);
            if (type != ButtonType.Click && type != ButtonType.Toggle && type != ButtonType.GodPower) return;
            ModernBoxLocale.Button(id, sprite, title, description, position, type, parent, function);
            ModernBoxLogger.Log($"[ButtonBuilder] Created button with: ID={id}, Type={type}, Title={title}, Position={position}, Parent={parent?.name}");
        }

        private void BuildSpawner()
        {
            GodPower power = AssetManager.powers.clone(id, "$template_spawn_actor$");
            power.id = id;
            power.name = godPowerName ?? title ?? id;
            power.type = PowerActionType.PowerSpawnActor;
            power.actor_asset_id = actorAssetId;
            if (powerRank.HasValue) power.rank = powerRank.Value;
            if (showUnitStatsOverview.HasValue) power.show_unit_stats_overview = showUnitStatsOverview.Value;
            if (unselectWhenWindow.HasValue) power.unselect_when_window = unselectWhenWindow.Value;
            if (showSpawnEffect.HasValue) power.show_spawn_effect = showSpawnEffect.Value;
            if (multipleSpawnTip.HasValue) power.multiple_spawn_tip = multipleSpawnTip.Value;
            if (actorSpawnHeight.HasValue) power.actor_spawn_height = actorSpawnHeight.Value;
            if (customClickAction != null) power.click_action = customClickAction;
            AssetManager.powers.add(power);

            Sprite useSprite = sprite;
            if (useSprite == null && !string.IsNullOrEmpty(godPowerIconPath))
                useSprite = Resources.Load<Sprite>(godPowerIconPath);
            if (useSprite == null)
                useSprite = Resources.Load<Sprite>("ui/icons/" + id);

            ModernBoxLocale.Button(id, useSprite, power.name, description ?? power.name, position, ButtonType.GodPower, parent, null);
        }
    }

    // A portion of this class is derived from NCMS (made by Nikon)
    public class TabBuilder
    {
        private string buttonID, tabID, name, description;
        private bool dark;
        private int xPos;
        private Sprite icon;
        // Vanilla templates, looked up once and shared by all tabs.
        private static GameObject otherButtonCache, otherTabCache;

        public TabBuilder SetTabID(string id) { tabID = id; buttonID = id + "_button"; return this; }
        public TabBuilder SetName(string value) { name = value; return this; }
        public TabBuilder SetDarkTheme() { dark = true; return this; }
        public TabBuilder SetDescription(string value) { description = value; return this; }
        public TabBuilder SetPosition(int value) { xPos = value; return this; }
        public TabBuilder SetIcon(string path) { icon = Resources.Load<Sprite>(path); return this; }

        public void Build()
        {
            if (otherButtonCache == null) otherButtonCache = FindInactive("button_other");
            GameObject otherTabButton = otherButtonCache;
            if (otherTabButton == null)
            {
                ModernBoxLogger.Error("Error: Could not find 'Button_Other' to clone for tab creation.");
                return;
            }
            ModernBoxLocale.Register(buttonID, name);
            ModernBoxLocale.Register($"{buttonID} Description", description);
            ModernBoxLocale.Register("Tuxxego_mod_creator", "Mhm. Yes, this mod was made by Tuxxego. 0.51.2+ fixes: Oleg Kuvalda.");
            ModernBoxLocale.Register(tabID, name);

            GameObject newTabButton = Object.Instantiate(otherTabButton);
            newTabButton.transform.SetParent(otherTabButton.transform.parent);
            var drag = newTabButton.GetComponent<DragOrderElement>();
            if (drag != null) Object.Destroy(drag);

            Sprite background = Resources.Load<Sprite>("ui/cool_button");
            Image img = newTabButton.GetComponent<Image>();
            img.sprite = background;
            newTabButton.name = buttonID;
            Button button = newTabButton.GetComponent<Button>();
            button.image = img;
            button.spriteState = new SpriteState
            {
                highlightedSprite = background,
                pressedSprite = background,
                disabledSprite = background
            };
            newTabButton.AddComponent<ForcedSpriteUI>().forcedSprite = background;
            TipButton tip = newTabButton.GetComponent<TipButton>();
            tip.textOnClick = buttonID;
            tip.textOnClickDescription = $"{buttonID} Description";
            tip.text_description_2 = "Tuxxego_mod_creator";
            newTabButton.transform.localPosition = new Vector3(xPos, 49.57f);
            newTabButton.transform.localScale = Vector3.one;
            if (icon != null) newTabButton.transform.Find("Icon").GetComponent<Image>().sprite = icon;

            if (otherTabCache == null) otherTabCache = FindInactive("other");
            GameObject otherTab = otherTabCache;
            if (otherTab == null)
            {
                ModernBoxLogger.Error("Error: Could not find 'Tab_Other' to clone for tab creation.");
                return;
            }
            foreach (Transform child in otherTab.transform) child.gameObject.SetActive(false);
            GameObject newTab = Object.Instantiate(otherTab);
            foreach (Transform child in newTab.transform)
            {
                if (child.gameObject.name == "tabBackButton" || child.gameObject.name == "-space")
                {
                    child.gameObject.SetActive(true);
                    continue;
                }
                Object.Destroy(child.gameObject);
            }

            if (dark)
            {
                SpriteRenderer renderer = newTab.GetComponent<SpriteRenderer>();
                if (renderer != null) renderer.color = Color.black;
                Image background2 = newTab.GetComponent<Image>();
                if (background2 != null) background2.color = Color.black;
            }

            foreach (Transform child in otherTab.transform) child.gameObject.SetActive(true);
            newTab.transform.SetParent(otherTab.transform.parent);
            newTab.name = tabID;
            PowersTab powersTab = newTab.GetComponent<PowersTab>();
            powersTab.powerButton = button;
            powersTab._power_buttons.Clear();
            powersTab.powerButton.onClick = new Button.ButtonClickedEvent();
            string id = tabID;
            powersTab.powerButton.onClick.AddListener(() => ShowTab(id));
            newTab.SetActive(true);
            powersTab.powerButton.gameObject.SetActive(true);

            var asset = new PowerTabAsset
            {
                id = tabID,
                locale_key = "tab_modernbox",
                tab_type_main = true,
                get_power_tab = () => powersTab
            };
            AssetManager.power_tab_library.add(asset);
            powersTab._asset = asset;
        }

        private static void ShowTab(string tabID)
        {
            GameObject tabObject = FindInactive(tabID);
            if (tabObject == null) return;
            PowersTab powersTab = tabObject.GetComponent<PowersTab>();
            powersTab.showTab(powersTab.powerButton);
        }

        private static GameObject FindInactive(string objectName)
        {
            foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
                if (candidate.name == objectName) return candidate;
            return null;
        }
    }

    public class Buttonz
    {
        public void Init()
        {
            PowersTab tab = getPowersTab("ModernBoxTab");
            PowersTab units = getPowersTab("ModernBoxUnits");
            PowersTab eras = getPowersTab("ModernBoxEras");

            GameObject logo = CreatePanel("LargeImage", tab.transform, new Vector3(396, 18, 0), new Vector2(200, 100));
            Image logoImage = logo.AddComponent<Image>();
            logoImage.sprite = Resources.Load<Sprite>("ui/Icons/TabText");
            StatManager.Instance.RegisterImage(logoImage);

            StatManager.Instance.RegisterStatLabel(CreateStatLabel("StatLabel", tab.transform, 356));
            StatManager.Instance.RegisterStatLabel2(CreateStatLabel("StatLabel2", eras.transform, 386));

            GameObject discord = CreatePanel("DiscordAd", tab.transform, new Vector3(136, -20, 0), new Vector2(65, 25));
            Image discordImage = discord.AddComponent<Image>();
            discordImage.sprite = Resources.Load<Sprite>("ui/Icons/buttonSprite");
            discord.AddComponent<DiscordAdHover>();
            discord.AddComponent<Button>().onClick.AddListener(ClaimDiscordAchievement);
            StatManager.Instance.RegisterFlashingImage(discordImage);

            Click(tab, "credits", "ui/icons/iconabout", "About ModernBox", "All the people behind ModernBox and more!", 0, 0, OpenAboutWindow);
            Click(tab, "resettodefaults", "ui/icons/Reset", "Reset to defaults", "Resets ALL saved settings to their default values.", 1, 0, Main.resetToDefaults);
            Click(tab, "infinitebox", "ui/icons/insd", "InfiniteBox", "Learn about my next project!", 2, 0, OpenInfiniteBoxWindow);
            Click(tab, "reset_setup", "ui/icons/tabIconModernWarfare", "Resetup the mod", "WARNING: SAVE YOUR GAME BEFORE PRESSING THIS BUTTON!", 4, 1, OpenSetupWindow);
            Click(tab, "m3achievements", "ui/icons/trophy", "Achievements", "COMING SOON", 0, 1, OpenAchievementsWindow);

            SetupToggles();
            SetupUnits(units);
            SetupBombs();
            SetupEras();
            InsertLine.At(10, tab.transform);
            ApplySavedSettings();
            LM.ApplyLocale(true);
        }

        // Manu-Fix 029: initialization and Reset to defaults must apply the same
        // settings to the visible switches and to their existing runtime callbacks.
        // The old reset only wrote preferences; ATAT also read FactoriesOption.
        internal static void ApplySavedSettings()
        {
            ApplySavedToggle("nukes_toggle", "NukeOption", Vehicles.toggleNukes);
            ApplySavedToggle("vehicle_toggle", "FactoriesOption", Traits.toggleVehicles);
            ApplySavedToggle("nuketexttoggle", "BallsOption", Vehicles.toggleBalls);
            ApplySavedToggle("gun_toggle", "GunOption", CustomItemsList.toggleGuns);
            ApplySavedToggle("mirv_toggle", "MIRVOption", CustomItemsList.toggleMIRVs);
            ApplySavedToggle("stims_toggle", "StimsOption", CustomItemsList.toggleStims);
            ApplySavedToggle("mgltoggle", "ChemOption", CustomItemsList.toggleMGL);
            ApplySavedToggle("atat", "ATATOption", Traits.toggleATAT);
            ApplySavedToggle("dread", "DreadOption", Traits.toggleDread);
            ApplySavedToggle("gunship", "GunshipOption", Traits.toggleGunship);
            ApplySavedToggle("tiefighter", "TIEFighterOption", Traits.toggleTIEFighter);
            ApplySavedToggle("goliath", "GoliathOption", Traits.toggleGoliath);
            ApplySavedToggle("mechagodzilla_goliath", "MechagodzillaOption", Traits.toggleMechagodzilla);
            ApplySavedToggle("earthquaker", "EarthquakerOption", Traits.toggleEarthquaker);
            ApplySavedToggle("spacemarines", "SpaceMarineOption", Traits.toggleSpaceMarines);
            ApplySavedToggle("era_mediaval_toggle", "MedievalOption", StatManager.Instance.toggleMedieval);
            ApplySavedToggle("era_renaissance_toggle", "RenaissanceOption", StatManager.Instance.toggleRenaissance);
            ApplySavedToggle("era_modern_toggle", "ModernOption", StatManager.Instance.toggleModern);
            ApplySavedToggle("era_hyperfuture_toggle", "HyperfutureOption", StatManager.Instance.toggleHyperfuture);
        }

        // The author's Discord server no longer exists: the click itself grants the achievement.
        internal static void ClaimDiscordAchievement()
        {
            AchievementManager.Instance?.UnlockAchievement("discord");
            WorldTip.showNow(ModernBoxLocale.Tr("mb_discord_archived"), false, "top", 3f);
        }

        private static void ApplySavedToggle(string buttonId, string optionKey, UnityAction apply)
        {
            bool desired = Main.savedSettings.boolOptions[optionKey];
            if (PowerButtons.GetToggleValue(buttonId) != desired)
                PowerButtons.ToggleButton(buttonId);
            apply();
        }

        private void SetupToggles()
        {
            PowersTab bombs = getPowersTab("ModernBoxBombs");
            PowersTab items = getPowersTab("ModernBoxItems");

            Toggle(bombs, "nukes_toggle", "ui/Icons/MIRV_nuke", "Toggle Nuclear Warfare", "Kingdoms can nuke each other.", 11, 0, Vehicles.toggleNukes);
            Toggle(items, "vehicle_toggle", "actors/Heli_Human/new_helicopter1", "Toggle Vehicles", "Toggles the ability for kingdoms to produce vehicles.", 18, 1, Traits.toggleVehicles);
            Toggle(items, "nuketexttoggle", "ui/icons/Nuke", "Toggle Nuclear Notifications", "These will alert you when a nation is nuked.", 12, 0, Vehicles.toggleBalls);
            Toggle(items, "gun_toggle", "weapons/AK", "Toggle Guns", "Toggles gun production.", 19, 0, CustomItemsList.toggleGuns);
            Toggle(items, "mirv_toggle", "ui/icons/items/icon_STRONGMIRV", "Toggle MIRVs", "Toggles MIRV production.", 20, 1, CustomItemsList.toggleMIRVs);
            Toggle(items, "stims_toggle", "ui/icons/stims_icon", "Toggle Stimulants", "Toggle the ability for people to make and use stimulants.", 20, 0, CustomItemsList.toggleStims);
            Toggle(items, "mgltoggle", "ui/icons/XenoInfectionIcon", "Toggle Chemical Weapons", "Toggles DA production.", 21, 0, CustomItemsList.toggleMGL);

            InsertLine.Space(21, items.transform);

            Toggle(items, "atat", "actors/AT9000/main/walk_7", "Toggle ATAT Production", "Toggles the ability for kingdoms to produce ATAT class vehicles.", 18, 1, Traits.toggleATAT);
            Toggle(items, "dread", "ui/icons/Vatican", "Toggle Dreadnaught Production", "Toggles the ability for kingdoms to produce Dreadnaught class vehicles.", 18, 1, Traits.toggleDread);
            Toggle(items, "gunship", "ui/icons/hyperfuturistic_icon", "Toggle Gunship Production", "Toggles the ability for kingdoms to produce Gunship class vehicles.", 18, 1, Traits.toggleGunship);
            Toggle(items, "tiefighter", "ui/icons/TIEFighter", "Toggle TIE Fighter Production", "Toggles the ability for kingdoms to produce TIE Fighter class vehicles.", 18, 1, Traits.toggleTIEFighter);
            Toggle(items, "goliath", "actors/GoliathCrawler/main/walk_1", "Toggle Goliath Production", "Toggles the ability for kingdoms to produce Goliath class vehicles.", 18, 1, Traits.toggleGoliath);
            Toggle(items, "mechagodzilla_goliath", "actors/Mechagodzilla/main/walk_1", "Toggle Mechagodzilla Production", "Toggles the ability for kingdoms to produce Mechagodzilla class vehicles.", 18, 1, Traits.toggleMechagodzilla);
            Toggle(items, "earthquaker", "ui/icons/Mecha_egg", "Toggle Earthquaker Production", "Toggles the ability for kingdoms to produce Earthquaker class vehicles.", 18, 1, Traits.toggleEarthquaker);
            Toggle(items, "spacemarines", "actors/SpaceMarine/main/walk_0", "Toggle Space Marine Conversion", "Toggles the ability for kingdoms to convert units into Space Marines. (Hyperfuture era)", 18, 1, Traits.toggleSpaceMarines);
        }

        private static void SetupUnits(PowersTab tab)
        {
            int index = 0;
            foreach (var unit in UnitTracker.Instance.units)
            {
                if (unit.sprite == null)
                {
                    ModernBoxLogger.Warning($"[M3] Skipping unit {unit.id} because sprite is null.");
                    continue;
                }
                new ButtonBuilder($"spawn_{unit.id}")
                    .SetSprite(unit.sprite)
                    .SetTitle($"Spawn ({unit.id})")
                    .SetDescription($"Spawn the unit: {unit.id}")
                    .SetPosition(index / 2, index % 2)
                    .SetType(ButtonType.GodPower)
                    .SetTransform(tab.transform)
                    .Build();
                index++;
            }
        }

        private void SetupBombs()
        {
            PowersTab tab = getPowersTab("ModernBoxBombs");
            string[] professions = { "rapper", "WB modder", "artist", "farmer", "fisherman", "blacksmith", "youtuber", "streamer", "game developer" };
            string profession = professions[Random.Range(0, professions.Length)];

            Bomb(tab, "moab_button", "MOAB", "Super-Nuke", "Keeping this because it's the OG bomb, but in reality it's basically the same size as the Tsar Bomba.", 14, 0);
            Bomb(tab, "icebomb_button", "blue_plasma_bomb", "Ice Bomb", "Give everyone in the vicinity a 'nuclear winter'.", 15, 0);
            Bomb(tab, "tuxium_button", "tuxxego rocks", "Tuxium Bomb", "In ModernBox fashion, we need at least one ungodly huge bomb that serves no use.", 15, 1);
            Bomb(tab, "firebomb_button", "FIRE!", "Sun Glazing Bomb", "Drop the sun on people!", 16, 0);
            Bomb(tab, "clusternuke_button", "ClusterNuke", "Cluster Nuke", "Lord have mercy, have 5 bombs!");
            Bomb(tab, "fury_button", "FuryOfTuxia", "Fury Of Tuxia", "This will crash your Game, i guarantee it. So dont use it unless you want to restart the game");
            Bomb(tab, "overload_button", "Overload", "Overload Nuke", "This ones a dozey");
            Bomb(tab, "zombie_button", "Chicken jockey", "Zombie Nuke", "Turns the people into zombies");
            Bomb(tab, "xeno_button", "Xeno", "Xenium Nuke", "no description");
            Bomb(tab, "jupiter_button", "Jupiter", "Jupiter Nuke", "no description");
            Bomb(tab, "mini_button", "Mini", "Mini Nuke", "Tiny Boi nuke");
            Bomb(tab, "death_button", "Death", "Death Nuke", "Its not as serious as the name suggests");
            Bomb(tab, "cobalt_button", "Cobalt", "Cobalt Nuke", "small but deadly");
            Bomb(tab, "nodmg_button", "BlueOne", "No Damage nuke", "it does nothing. But at least it has a nice effect?");
            Bomb(tab, "agrenade_button", "AtomicGrenade", "Atomic Grenade", "Power of a nuke in the palm of your hands!");
            Bomb(tab, "colorg_button", "ColorGrenade", "Color Nuke", "Quite a colorful effect for a colorful bomb.");
            Bomb(tab, "eraser_button", "Eraser", "Eraser Nuke", "1 Click and the tiles dissapear. Finnaly working after 3 years (small bug with trees will be fixed in future update)");
            Bomb(tab, "agony_button", "MIRV", "Agony Nuke", "Lord have mercy on those caught in its radius.");
            Bomb(tab, "ultron_button", "Ultron", "Ultron Nuke", "There is only one path to peace...your extinction.");
            Bomb(tab, "nsa_button", "NotSoAtomic", "Not So Atomic Nuke", "The atomic nuke that droped out of nuke school to become a " + profession + " (he failed at that too)");
        }

        private void SetupEras()
        {
            PowersTab tab = getPowersTab("ModernBoxEras");

            Click(tab, "era_no_set", "ui/icons/Primalism",
                Development.T("Automatische Forschung", "Automatic research"),
                Development.T("Jedes Reich entwickelt sich durch Forschung, Aufbau und Heeresstaerke. Hebt einen manuellen Goettereingriff auf.", "Each kingdom advances through research, construction and military development. Clears a manual god override."),
                1, 0, EnableAutomaticEras);

            EraOverride(tab, "era_mediaval_set", "landTradeDecision", "Medieval", "medieval", 2);
            EraOverride(tab, "era_renaissance_set", "Renaissance", "Renaissance", "renaissance", 3);
            EraOverride(tab, "era_modern_set", "Tank", "Modern", "modern", 4);
            EraOverride(tab, "era_hyperfuture_set", "hyperfuturistic_icon", "Hyperfuture", "hyperfuture", 5);

            EraToggle(tab, "era_mediaval_toggle", "landTradeDecision", "Medieval", 2, StatManager.Instance.toggleMedieval);
            EraToggle(tab, "era_renaissance_toggle", "Renaissance", "Renaissance", 3, StatManager.Instance.toggleRenaissance);
            EraToggle(tab, "era_modern_toggle", "Tank", "Modern", 4, StatManager.Instance.toggleModern);
            // Manu-Fix 020: the copied Medieval initializer disabled Medieval a second time and never enabled Modern.
            EraToggle(tab, "era_hyperfuture_toggle", "hyperfuturistic_icon", "Hyperfuture", 5, StatManager.Instance.toggleHyperfuture);
        }

        private static void EnableAutomaticEras()
        {
            StatManager.Instance.SetEra(null);
            // Automatic progression restores every era, including preferences corrupted by the old double-toggle bug.
            foreach (string id in new[] { "era_mediaval_toggle", "era_renaissance_toggle", "era_modern_toggle", "era_hyperfuture_toggle" })
                if (!PowerButtons.GetToggleValue(id)) PowerButtons.ToggleButton(id);
            StatManager.Instance.toggleMedieval();
            StatManager.Instance.toggleRenaissance();
            StatManager.Instance.toggleModern();
            StatManager.Instance.toggleHyperfuture();
        }

        private static void Add(PowersTab tab, string id, string icon, string title, string description, int x, int y, ButtonType type, UnityAction action)
        {
            new ButtonBuilder(id)
                .SetSprite(Resources.Load<Sprite>(icon))
                .SetTitle(title)
                .SetDescription(description)
                .SetPosition(x, y)
                .SetType(type)
                .SetTransform(tab.transform)
                .SetFunction(action)
                .Build();
        }

        private static void Click(PowersTab tab, string id, string icon, string title, string description, int x, int y, UnityAction action) =>
            Add(tab, id, icon, title, description, x, y, ButtonType.Click, action);

        private static void Toggle(PowersTab tab, string id, string icon, string title, string description, int x, int y, UnityAction action) =>
            Add(tab, id, icon, title, description, x, y, ButtonType.Toggle, action);

        private static void Bomb(PowersTab tab, string id, string icon, string title, string description, int x = 16, int y = 1) =>
            Add(tab, id, "ui/icons/" + icon, title, description, x, y, ButtonType.GodPower, null);

        private static void EraOverride(PowersTab tab, string id, string icon, string label, string era, int x) =>
            Click(tab, id, "ui/icons/" + icon,
                Development.T("Goettereingriff: " + label, "God override: " + label),
                $"The era will always stay to {era}, no matter what.",
                x, 0, () => StatManager.Instance.SetEra(era));

        private static void EraToggle(PowersTab tab, string id, string icon, string label, int x, UnityAction action) =>
            Toggle(tab, id, "ui/icons/" + icon, $"Toggle {label} Era", "Toggle if this era is allowed to happen or if it is skipped over.", x, 1, action);

        private static GameObject CreatePanel(string name, Transform parent, Vector3 position, Vector2 size)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform));
            panel.transform.SetParent(parent);
            panel.transform.localPosition = position;
            panel.transform.localScale = Vector3.one;
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            return panel;
        }

        private static Text CreateStatLabel(string name, Transform parent, float x)
        {
            Text text = CreatePanel(name, parent, new Vector3(x, -18, 0), new Vector2(200, 100)).AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 9;
            text.color = new Color(1f, 0.95f, 0.8f);
            text.supportRichText = true;
            text.text = ModernBoxLocale.IsChinese() ? "正在加载统计数据..." : "Loading stats...";
            return text;
        }

        private static void OpenAboutWindow() => Windows.ShowWindow("AboutWindow");

        private static void OpenInfiniteBoxWindow() => Application.OpenURL("https://tuxxego.com/infinitebox");

        private static void OpenAchievementsWindow() => Windows.ShowWindow("AchievementsWindow");

        private static void OpenSetupWindow()
        {
            GameObject setup = new GameObject("SetupManager");
            PlayerPrefs.DeleteKey("FirstTimeSetupDone6");
            setup.AddComponent<FirstTimeSetup>();
        }

        public static PowersTab getPowersTab(string id) => GameObjects.FindEvenInactive(id).GetComponent<PowersTab>();

        public static bool Stuff_Drop(WorldTile pTile, GodPower pPower)
        {
            AchievementManager.Instance?.RegisterBombDrop(pPower.id);
            AssetManager.powers.CallMethod("spawnDrops", pTile, pPower);
            return true;
        }
    }

    public static class InsertLine
    {
        public static void At(int gridX, Transform parent)
        {
            GameObject line = new GameObject("_divider", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            line.GetComponent<Image>().sprite = Resources.Load<Sprite>("ui/DAline.png");
            RectTransform rect = line.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(16, 86);
            rect.anchoredPosition = new Vector2(72 + 18 * gridX, 0);
            rect.localScale = Vector3.one;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            line.transform.SetParent(parent, false);
        }

        public static void Space(int gridX, Transform parent)
        {
            GameObject line = new GameObject("_line", typeof(RectTransform), typeof(CanvasRenderer));
            line.transform.SetParent(parent, false);
        }
    }
}
