// Fixed by Oleg Kuvalda for WorldBox 0.51.2+
using System.Collections;
using System.Collections.Generic;
using System.Text;
using ModernBox;
using NCMS;
using NCMS.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace ModernBox
{
    public class AchievementManager : MonoBehaviour
    {
        public static AchievementManager Instance;
        private const float notificationDuration = 20f;
        private readonly Dictionary<string, M3Achievement> m3achievements = new Dictionary<string, M3Achievement>();
        private readonly List<AchievementNotification> notifications = new List<AchievementNotification>();
        private readonly Dictionary<string, Texture2D> _iconTextureCache = new Dictionary<string, Texture2D>();
        private bool showNotification = false;
        private float notificationTimer = 0f;
        private GUIStyle _titleStyle;
        private GUIStyle _nameStyle;
        private GUIStyle _textStyle;
        private bool _playedUnlockChecked = false;

        // Power IDs of all bomb buttons in the ModernBox Bombs tab (needed for "bomb_overload").
        private const string BombProgressPrefix = "mb_bomb_dropped_";
        private static readonly string[] MainBombs =
        {
            "moab_button", "icebomb_button", "tuxium_button", "firebomb_button", "clusternuke_button",
            "fury_button", "overload_button", "zombie_button", "xeno_button", "jupiter_button",
            "mini_button", "death_button", "cobalt_button", "nodmg_button", "agrenade_button",
            "colorg_button", "eraser_button", "agony_button", "ultron_button", "nsa_button"
        };

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeAchievements();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void InitializeAchievements()
        {
            AddAchievement("played_m2", "Goated Fella", "Play WorldBox with M2", "ui/Icons/tabIconModernWarfare");
            AddAchievement("moab_drop", "Not so super", "Yeah at one point this was the biggest bomb...", "ui/Icons/MOAB");
            AddAchievement("discord", "Tuxean", "You joined Tuxia! (Or you faked)", "ui/Icons/DiscordServer");
            AddAchievement("bomb_overload", "BOMBS OVERLOAD!!!", "Drop every bomb at least once.", "ui/Icons/Overload");
            AddAchievement("eraser_bomb", "Erased", "Drop the Eraser Bomb.", "ui/Icons/Eraser");
            MigrateId("danks" + "shittybomb", "eraser_bomb");
        }

        // Keeps an already unlocked achievement after the ID rename.
        private static void MigrateId(string oldId, string newId)
        {
            if (!PlayerPrefs.HasKey(oldId)) return;
            PlayerPrefs.SetInt(newId, PlayerPrefs.GetInt(oldId, 0));
            PlayerPrefs.DeleteKey(oldId);
            PlayerPrefs.Save();
        }

        private void AddAchievement(string id, string name, string description, string spritePath)
        {
            if (!m3achievements.ContainsKey(id))
            {
                m3achievements.Add(id, new M3Achievement(id, name, description, spritePath));
            }
        }

        public void ResetAchievements()
        {
            foreach (var achievement in m3achievements.Values)
            {
                PlayerPrefs.SetInt(achievement.ID, 0);
            }
            foreach (string bomb in MainBombs)
            {
                PlayerPrefs.DeleteKey(BombProgressPrefix + bomb);
            }
            // Reward records and the claimed list are kept: items stay unlocked and are never paid out twice.
            PlayerPrefs.Save();

            AchievementsWindow.Refresh();

            ModernBoxLogger.Log("All achievements have been reset.");
        }

        public void UnlockAchievement(string id)
        {
            if (m3achievements.ContainsKey(id) && !IsAchievementUnlocked(id))
            {
                PlayerPrefs.SetInt(id, 1);
                PlayerPrefs.Save();
                if (_rewardsReady) GrantRewards(id);
                M3Achievement unlockedAchievement = m3achievements[id];
                notifications.Add(new AchievementNotification(unlockedAchievement));
                showNotification = true;
                notificationTimer = 0f;
                AchievementsWindow.Refresh();
            }
        }

        private const string RewardPrefix = "mb_reward_";
        private bool _rewardsReady = false;
        // Achievement IDs already paid out. "Reset Progress" never clears this key.
        private const string ClaimedRewardsKey = "mb_achievement_rewards_claimed";

        private static bool IsRewardClaimed(string achievementId)
        {
            return System.Array.IndexOf(PlayerPrefs.GetString(ClaimedRewardsKey, "").Split(','), achievementId) >= 0;
        }

        private static void MarkRewardClaimed(string achievementId)
        {
            if (IsRewardClaimed(achievementId)) return;
            string claimed = PlayerPrefs.GetString(ClaimedRewardsKey, "");
            PlayerPrefs.SetString(ClaimedRewardsKey, claimed.Length == 0 ? achievementId : claimed + "," + achievementId);
            PlayerPrefs.Save();
        }

        // "Closed" means the game does not offer the item yet. Returns the number of unlocked items.
        private int GrantRewards(string achievementId)
        {
            if (IsRewardClaimed(achievementId)) return 0;
            // Paid out before the claimed list existed.
            if (PlayerPrefs.HasKey(RewardPrefix + achievementId))
            {
                MarkRewardClaimed(achievementId);
                return 0;
            }

            List<string> granted = new List<string>();
            UnlockRandom(Itemz.RewardFirearms, 5, granted);
            UnlockRandom(Itemz.RewardArmor, 1, granted);
            if (Random.value < 0.35f) UnlockRandom(Itemz.RewardSupplies, 1, granted);
            if (granted.Count == 0) return 0;

            GameProgress.saveData();
            PlayerPrefs.SetString(RewardPrefix + achievementId, string.Join(",", granted.ToArray()));
            MarkRewardClaimed(achievementId);
            PlayerPrefs.Save();
            ModernBoxLogger.Log("Rewards for " + achievementId + ": " + string.Join(", ", granted.ToArray()));
            return granted.Count;
        }

        private static void UnlockRandom(string[] whitelist, int count, List<string> granted)
        {
            List<EquipmentAsset> closed = new List<EquipmentAsset>();
            foreach (string itemId in whitelist)
            {
                EquipmentAsset asset = AssetManager.items.get(itemId);
                if (asset != null && !asset.isAvailable()) closed.Add(asset);
            }
            while (count-- > 0 && closed.Count > 0)
            {
                int index = Random.Range(0, closed.Count);
                closed[index].unlock(false);
                granted.Add(closed[index].id);
                closed.RemoveAt(index);
            }
        }

        // Re-applies saved rewards, then rewards achievements that were unlocked without one.
        private void RestoreAndGrantRewards()
        {
            foreach (string achievementId in m3achievements.Keys)
            {
                foreach (string itemId in PlayerPrefs.GetString(RewardPrefix + achievementId, "").Split(','))
                {
                    if (itemId.Length > 0) AssetManager.items.get(itemId)?.unlock(false);
                }
            }
            GameProgress.saveData();

            int total = 0;
            foreach (string achievementId in m3achievements.Keys)
            {
                if (IsAchievementUnlocked(achievementId)) total += GrantRewards(achievementId);
            }
            _rewardsReady = true;
            AchievementsWindow.Refresh();

            if (total > 0)
            {
                WorldTip.showNow(ModernBoxLocale.IsUkrainian()
                    ? $"ModernBox: відкрито предметів за досягнення: {total}. Деталі — у вікні досягнень."
                    : $"ModernBox: {total} reward items unlocked. See the achievements window.", false, "top", 6f);
            }
        }

        public string DescribeRewards(string achievementId)
        {
            string saved = PlayerPrefs.GetString(RewardPrefix + achievementId, "");
            if (saved.Length == 0) return "";

            List<string> names = new List<string>();
            foreach (string itemId in saved.Split(','))
            {
                EquipmentAsset asset = AssetManager.items.get(itemId);
                names.Add(asset != null ? asset.getTranslatedName() : itemId);
            }
            return (ModernBoxLocale.IsUkrainian() ? "Відкрито: " : "Unlocked: ") + string.Join(", ", names.ToArray());
        }

        // Called for every player bomb drop (also repeatedly while the mouse is held).
        public void RegisterBombDrop(string powerId)
        {
            if (System.Array.IndexOf(MainBombs, powerId) < 0) return;
            if (powerId == "moab_button") UnlockAchievement("moab_drop");
            if (powerId == "eraser_button") UnlockAchievement("eraser_bomb");

            if (IsAchievementUnlocked("bomb_overload")) return;
            string key = BombProgressPrefix + powerId;
            if (PlayerPrefs.GetInt(key, 0) == 0)
            {
                PlayerPrefs.SetInt(key, 1);
                PlayerPrefs.Save();
            }
            foreach (string bomb in MainBombs)
            {
                if (PlayerPrefs.GetInt(BombProgressPrefix + bomb, 0) == 0) return;
            }
            UnlockAchievement("bomb_overload");
        }

        public bool IsAchievementUnlocked(string id)
        {
            return PlayerPrefs.GetInt(id, 0) == 1;
        }

        public List<M3Achievement> GetAllAchievements()
        {
            ModernBoxLogger.Log("Retrieving all achievements: " + m3achievements.Count);
            return new List<M3Achievement>(m3achievements.Values);
        }

        // The banner timer runs here: OnGUI is called several times per frame.
        private void Update()
        {
            if (!_playedUnlockChecked && Config.game_loaded && World.world != null && !SmoothLoader.isLoading())
            {
                _playedUnlockChecked = true;
                UnlockAchievement("played_m2");
                RestoreAndGrantRewards();
            }

            if (!showNotification || notifications.Count == 0) return;

            notificationTimer += Time.deltaTime;
            if (notificationTimer >= notificationDuration)
            {
                notifications.RemoveAt(0);
                notificationTimer = 0f;
                if (notifications.Count == 0)
                {
                    showNotification = false;
                }
            }
        }

        private void OnGUI()
        {
            if (showNotification && notifications.Count > 0)
            {
                DrawAchievementBanner();
            }
        }

        private void DrawAchievementBanner()
        {
            if (notifications.Count == 0) return;

            float bannerWidth = 400;
            float startX = (Screen.width - bannerWidth) / 2;

            if (_titleStyle == null)
            {
                _titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.yellow }
                };
                _nameStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    alignment = TextAnchor.UpperLeft,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.white }
                };
                _textStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = true,
                    normal = { textColor = Color.white }
                };
            }

            AchievementNotification currentNotification = notifications[0];
            string spritePath = currentNotification.M3Achievement.SpritePath ?? "";
            if (!_iconTextureCache.TryGetValue(spritePath, out Texture2D iconTexture) || iconTexture == null)
            {
                Sprite iconSprite = Resources.Load<Sprite>(spritePath);
                if (iconSprite != null)
                {
                    iconTexture = SpriteToTexture2D(iconSprite);
                    _iconTextureCache[spritePath] = iconTexture;
                }
            }

            string rewards = DescribeRewards(currentNotification.M3Achievement.ID);
            float rewardsHeight = rewards.Length > 0 ? _textStyle.CalcHeight(new GUIContent(rewards), bannerWidth - 20) : 0f;
            float bannerHeight = 120 + rewardsHeight;
            float startY = Mathf.Lerp(-bannerHeight, 50, notificationTimer / 1.0f);

            GUI.Box(new Rect(startX, startY, bannerWidth, bannerHeight), "");
            GUI.Label(new Rect(startX + 10, startY + 110, bannerWidth - 20, rewardsHeight), rewards, _textStyle);
            GUI.Label(new Rect(startX, startY + 5, bannerWidth, 25), ModernBoxLocale.FromFile("NEW M2 ACHIEVEMENT UNLOCKED"), _titleStyle);

            if (iconTexture != null)
            {
                GUI.DrawTexture(new Rect(startX + 10, startY + 35, 50, 50), iconTexture);
            }

            string id = currentNotification.M3Achievement.ID;
            GUI.Label(new Rect(startX + 70, startY + 35, 300, 30), ModernBoxLocale.FromFile(id), _nameStyle);
            GUI.Label(new Rect(startX + 70, startY + 60, 300, 45), ModernBoxLocale.FromFile(id + "_description"), _textStyle);
        }

        private Texture2D SpriteToTexture2D(Sprite sprite)
        {
            if (sprite == null) return null;

            Texture2D texture = new Texture2D((int)sprite.rect.width, (int)sprite.rect.height);
            Color[] pixels = sprite.texture.GetPixels(
                (int)sprite.rect.x,
                (int)sprite.rect.y,
                (int)sprite.rect.width,
                (int)sprite.rect.height
            );
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }
    }

    public class M3Achievement
    {
        public string ID { get; }
        public string Name { get; }
        public string Description { get; }
        public string SpritePath { get; }

        public M3Achievement(string id, string name, string description, string spritePath)
        {
            ID = id;
            Name = name;
            Description = description;
            SpritePath = spritePath;
        }
    }

    public class AchievementNotification
    {
        public M3Achievement M3Achievement { get; }

        public AchievementNotification(M3Achievement M3Achievement)
        {
            // Manu-Fix 035: assign the notification field, not the shadowing parameter.
            this.M3Achievement = M3Achievement;
        }
    }
}

// StatManager stays in the global namespace: existing code refers to global::StatManager.
public class StatManager : MonoBehaviour
{
    public static readonly List<Actor> CachedBossUnits = new List<Actor>();
    public static StatManager Instance { get; private set; }

    public float timePlayed;
    public int bombsDropped;
    public int zomboos;
    public int unitsSpawned;

    public int currentVehicles;
    public string currentEra = "none";
    public string currentEraDescription = "There is no description for this era as this isn't an era! Spawn some units to make a kingdom and this should turn into Medieval.";

    private Text statLabel;
    private Text statLabel2;

    private Image glowingImage;
    private float pulseTime = 0f;
    private float _manuStatTimer = 0f; // Manu-Fix 008
    private Image flashingAdImage;
    private float flashTime = 0f;

    public string eraoverride;
    public bool enableMedieval;
    public bool enableRenaissance;
    public bool enableModern;
    public bool enableHyperfuture;

    private Vector3 glowStartPos;
    private bool glowPosInitialized = false;

    private bool typedBombs = false;
    private bool typedVehicles = false;
    private bool typedAI = false;
    private bool typedZombies = false;

    private bool isTyping = false;
    private string cursorChar = "●";
    private bool cursorVisible = true;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private static bool SaveToggle(string option, string buttonId)
    {
        Main.modifyBoolOption(option, PowerButtons.GetToggleValue(buttonId));
        return PowerButtons.GetToggleValue(buttonId);
    }

    public void toggleMedieval() { if (SaveToggle("MedievalOption", "era_mediaval_toggle")) turnOnMedieval(); else turnOffMedieval(); }
    public void turnOnMedieval() => enableMedieval = true;
    public void turnOffMedieval() => enableMedieval = false;

    public void toggleRenaissance() { if (SaveToggle("RenaissanceOption", "era_renaissance_toggle")) turnOnRenaissance(); else turnOffRenaissance(); }
    public void turnOnRenaissance() => enableRenaissance = true;
    public void turnOffRenaissance() => enableRenaissance = false;

    public void toggleModern() { if (SaveToggle("ModernOption", "era_modern_toggle")) turnOnModern(); else turnOffModern(); }
    public void turnOnModern() => enableModern = true;
    public void turnOffModern() => enableModern = false;

    public void toggleHyperfuture() { if (SaveToggle("HyperfutureOption", "era_hyperfuture_toggle")) turnOnHyperfuture(); else turnOffHyperfuture(); }
    public void turnOnHyperfuture() => enableHyperfuture = true;
    public void turnOffHyperfuture() => enableHyperfuture = false;

    public void RegisterStatLabel(Text label) => statLabel = label;
    public void RegisterStatLabel2(Text label) => statLabel2 = label;
    public void RegisterImage(Image image) => glowingImage = image;
    public void RegisterFlashingImage(Image image) => flashingAdImage = image;

    public void DropBomb() => bombsDropped++;
    public void SpawnUnit() => unitsSpawned++;
    public void SetEra(string era) => eraoverride = era;

    void Update()
    {
        timePlayed += Time.deltaTime;

        // Manu-Fix 008: Einheiten-Zaehlung und Textfelder nur noch 2x pro Sekunde statt in jedem Bild
        // (2 volle Einheiten-Schleifen + 3 neu gebaute Texte je Bild = Rechenzeit und Speichermuell).
        _manuStatTimer += Time.unscaledDeltaTime;
        bool statsJetzt = _manuStatTimer >= 0.5f;
        if (statsJetzt) _manuStatTimer = 0f;

        if (statsJetzt)
        {
            int potentialUnits = 0;
            int zombieCount = 0;
            CachedBossUnits.Clear();
            foreach (Actor actor in MapBox.instance.units)
            {
                if (actor == null || !actor.isAlive()) continue;
                if (Vehicles.HasUnitPotentialFast(actor)) potentialUnits++;
                if (actor.hasTrait("zombie")) zombieCount++;
                if (actor.stats != null && actor.stats["health"] >= 10000f) CachedBossUnits.Add(actor);
            }
            currentVehicles = potentialUnits;
            zomboos = zombieCount;
        }

        if (statsJetzt && statLabel != null)
        {
            bool cn = ModernBoxLocale.IsChinese();
            if (!isTyping) statLabel.text = BuildStatsText();

            if (!typedBombs && bombsDropped > 0 && !isTyping)
            {
                typedBombs = true;
                StartCoroutine(TypeLine(cn ? $"<b>已投下炸弹:</b> {bombsDropped}" : $"<b>Bombs Dropped:</b> {bombsDropped}"));
            }

            if (!typedVehicles && currentVehicles > 0 && !isTyping)
            {
                typedVehicles = true;
                StartCoroutine(TypeLine(cn ? $"<b>当前载具数:</b> {currentVehicles}" : $"<b>Current Vehicles:</b> {currentVehicles}"));
            }

            if (!typedAI && unitsSpawned > 0 && !isTyping)
            {
                typedAI = true;
                StartCoroutine(TypeLine(cn ? $"<b>AI 核打击次数:</b> {unitsSpawned}" : $"<b>AI Nukes Dropped:</b> {unitsSpawned}"));
            }

            if (!typedZombies && zomboos > 0 && !isTyping)
            {
                typedZombies = true;
                StartCoroutine(TypeLine(cn ? $"<b>当前丧尸数:</b> {zomboos}" : $"<b>Zombies:</b> {zomboos}"));
            }
        }

        if (statsJetzt && statLabel2 != null)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(Development.T("<b>Forschung je Reich</b>","<b>Research per kingdom</b>"));
            sb.AppendLine(Development.T("Aufbau, Bibliotheken und Heere bestimmen den Fortschritt.","Construction, libraries and armies determine progress."));
            sb.AppendLine(Development.T("Details: Forschung und Aufbau oeffnen","Details: open Research and development"));
            statLabel2.text = sb.ToString();
        }

        AnimateGlow();
        AnimateAd();
    }

    private void AnimateGlow()
    {
        if (glowingImage == null) return;

        if (!glowPosInitialized)
        {
            glowStartPos = glowingImage.transform.localPosition;
            glowPosInitialized = true;
        }

        pulseTime += Time.deltaTime;

        float glowA = Mathf.Sin(pulseTime * 2f) * 0.25f + 0.75f;
        float glowB = Mathf.Sin(pulseTime * 5f + 1.2f) * 0.08f + 1f;
        float finalGlow = glowA * glowB;

        float colorShift = Mathf.Sin(pulseTime * 0.8f) * 0.05f;
        float r = Mathf.Clamp01(finalGlow + colorShift);
        float g = Mathf.Clamp01(finalGlow);
        float b = Mathf.Clamp01(finalGlow - colorShift * 0.75f);

        glowingImage.color = new Color(r, g, b, 1f);

        float baseScale   = 1f + Mathf.Sin(pulseTime * 1.4f) * 0.06f;
        float rippleScale = 1f + Mathf.Sin(pulseTime * 7f) * 0.015f;
        glowingImage.transform.localScale = Vector3.one * (baseScale * rippleScale);

        float rot = Mathf.Sin(pulseTime * 1.8f) * 3f;
        glowingImage.transform.localRotation = Quaternion.Euler(0f, 0f, rot);

        float driftX = Mathf.Sin(pulseTime * 0.6f) * 0.75f;
        float driftY = Mathf.Cos(pulseTime * 0.9f) * 0.75f;
        glowingImage.transform.localPosition = glowStartPos + new Vector3(driftX, driftY, 0f);
    }

    private void AnimateAd()
    {
        if (flashingAdImage == null) return;

        var hover = flashingAdImage.GetComponent<DiscordAdHover>();
        if (hover != null && hover.isHovered)
        {
            flashingAdImage.color = Color.yellow;
            flashingAdImage.transform.localScale = Vector3.one * 1.15f;
        }
        else
        {
            flashTime += Time.deltaTime * 4f;
            float scale = 1f + Mathf.Abs(Mathf.Sin(flashTime)) * 0.15f;
            flashingAdImage.color = new Color(1f, 1f, 1f, 0.9f + Mathf.Sin(flashTime * 2f) * 0.1f);
            flashingAdImage.transform.localScale = Vector3.one * scale;
        }
    }

    private string FormatTime(float time)
    {
        int totalSeconds = Mathf.FloorToInt(time);

        int days = totalSeconds / 86400;
        int hours = (totalSeconds % 86400) / 3600;
        int minutes = (totalSeconds % 3600) / 60;
        int seconds = totalSeconds % 60;

        if (days > 0)
        {
            if (hours > 0 && minutes > 0)
                return $"{days}d {hours:D2}h {minutes:D2}m {seconds:D2}s";

            if (hours > 0)
                return $"{days}d {hours:D2}h {seconds:D2}s";

            return $"{days}d {seconds:D2}s";
        }

        if (hours > 0)
        {
            if (minutes > 0)
                return $"{hours:D2}h {minutes:D2}m {seconds:D2}s";

            return $"{hours:D2}h {seconds:D2}s";
        }

        if (minutes > 0)
            return $"{minutes:D2}m {seconds:D2}s";

        return $"{seconds:D2}s";
    }

    private IEnumerator TypeLine(string lineToType)
    {
        isTyping = true;
        statLabel.text += "\n";

        StringBuilder visibleText = new StringBuilder();
        int i = 0;

        while (i < lineToType.Length)
        {
            if (lineToType[i] == '<')
            {
                int closing = lineToType.IndexOf('>', i);
                if (closing != -1)
                {
                    visibleText.Append(lineToType.Substring(i, closing - i + 1));
                    i = closing + 1;

                    statLabel.text = BuildStatsText() + "\n" + visibleText + (cursorVisible ? cursorChar : "");

                    yield return null;
                    continue;
                }
            }

            visibleText.Append(lineToType[i]);
            i++;

            statLabel.text = BuildStatsText() + "\n" + visibleText + (cursorVisible ? cursorChar : "");

            yield return new WaitForSeconds(0.03f);
        }

        statLabel.text = BuildStatsText() + "\n" + visibleText;
        isTyping = false;
    }

    private string BuildStatsText()
    {
        StringBuilder sb = new StringBuilder();
        bool cn = ModernBoxLocale.IsChinese();

        if (ModernBoxPrefs.Balance == BalanceMode.Carnage)
        {
            sb.AppendLine(cn ? "<color=red><b>纯粹屠戮模式 (CARNAGE)</b></color>" : "<color=red><b>CARNAGE</b></color>");
        }

        sb.AppendLine(cn ? $"<b>游玩时长:</b> {FormatTime(timePlayed)}" : $"<b>Time Playing:</b> {FormatTime(timePlayed)}");
        string displayEra = currentEra;
        if (cn)
        {
            displayEra = currentEra == "Medieval" || currentEra == "medieval" ? "中世纪" :
                         currentEra == "Renaissance" || currentEra == "renaissance" ? "文艺复兴" :
                         currentEra == "Modern" || currentEra == "modern" ? "现代" :
                         currentEra == "Hyperfuture" || currentEra == "hyperfuture" ? "超未来" :
                         currentEra == "none" ? "无（待建立王国）" : currentEra;
        }
        sb.AppendLine(cn ? $"<b>当前时代:</b> {displayEra}" : $"<b>Current Era:</b> {currentEra}");
        sb.AppendLine(cn ? "<b>版本: 5.01 (中文优化版)</b>" : "<b>Version: 5.01</b>");

        if (typedBombs)
            sb.AppendLine(cn ? $"<b>已投下炸弹:</b> {bombsDropped}" : $"<b>Bombs Dropped:</b> {bombsDropped}");

        if (typedVehicles)
            sb.AppendLine(cn ? $"<b>当前载具数:</b> {currentVehicles}" : $"<b>Current Vehicles:</b> {currentVehicles}");

        if (typedAI)
            sb.AppendLine(cn ? $"<b>AI 核打击次数:</b> {unitsSpawned}" : $"<b>AI Nukes Dropped:</b> {unitsSpawned}");

        if (typedZombies)
            sb.AppendLine(cn ? $"<b>当前丧尸数:</b> {zomboos}" : $"<b>Zombies:</b> {zomboos}");

        return sb.ToString().TrimEnd();
    }
}
