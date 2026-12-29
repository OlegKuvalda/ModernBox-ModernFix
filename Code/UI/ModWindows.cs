// ModernBox by Tuxxego. 0.51.2+ fixes: Oleg Kuvalda
using NCMS.Utils;
using ReflectionUtility;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ModernBox
{
    // Gemeinsame Basis aller Infofenster.
    abstract class ModWindowBase
    {
        // Legt das Fenster an, schiebt die Ueberschrift in den Scroll-Bereich und gibt dessen Content zurueck.
        private protected static Transform CreateBaseWindow(string id, string titleText, TextAnchor alignment = TextAnchor.UpperCenter, float extraOffset = 30f)
        {
            ScrollWindow window = ModernBoxLocale.Window(id, "ModernBox");
            string path = $"/Canvas Container Main/Canvas - Windows/windows/{window.name}/Background/Scroll View";

            GameObject.Find(path).SetActive(true);
            GameObject.Find($"{path}/Viewport").GetComponent<RectTransform>().sizeDelta = new Vector2(0, 17);
            Transform content = GameObject.Find($"{path}/Viewport/Content").transform;

            GameObject name = window.transform.Find("Background").Find("Name").gameObject;
            Text nameText = name.GetComponent<Text>();
            // Der Zeilenumbruch am Ende zaehlt in preferredHeight mit (Layout wie bisher).
            nameText.text = "<color='#FFD700'>" + titleText + "</color>\n\t\t\t";
            nameText.color = new Color(0.9f, 0.6f, 0, 1);
            nameText.fontSize = 10;
            nameText.alignment = alignment;
            nameText.supportRichText = true;
            name.transform.SetParent(content);
            name.SetActive(true);

            RectTransform nameRect = name.GetComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0.5f, 1);
            nameRect.anchorMax = new Vector2(0.5f, 1);
            nameRect.offsetMin = new Vector2(-90f, nameText.preferredHeight * -1);
            nameRect.offsetMax = new Vector2(90f, -17);
            nameRect.sizeDelta = new Vector2(180, nameText.preferredHeight + 50);
            window.GetComponent<RectTransform>().sizeDelta = new Vector2(0, nameText.preferredHeight + 50);
            name.transform.localPosition = new Vector2(name.transform.localPosition.x, ((nameText.preferredHeight / 2) + extraOffset) * -1);

            return content;
        }
    }

    class AboutWindow : ModWindowBase
    {
        public static void init()
        {
            Transform content = CreateBaseWindow("AboutWindow", ModernBoxLocale.Tr("Welcome to ModernBox 3"));

            new ButtonBuilder("opencredits")
                .SetSprite(Resources.Load<Sprite>("ui/icon"))
                .SetTitle("Credits")
                .SetDescription("View the people that worked on this mod. 0.51.2+ fixes: Oleg Kuvalda.")
                .SetPosition(1, 2)
                .SetType(ButtonType.Click)
                .SetTransform(content)
                .SetFunction(openCreditsWindow)
                .Build();
        }

        private static void openCreditsWindow()
        {
            Windows.ShowWindow("CreditsWindow");
        }
    }

    class CreditsWindow : ModWindowBase
    {
        public static void init()
        {
            Transform content = CreateBaseWindow("CreditsWindow", ModernBoxLocale.Tr("For the full list go to GameBanana."), TextAnchor.LowerCenter, 60f);

            AddAuthor(content, "tux", "sss", "Tuxxego", "Creator and main developer", 0, 1);
            AddAuthor(content, "dank", "Dank", "Dank", "Just Dank", 1, 1);
            AddAuthor(content, "morfos", "morfos", "MORFOS", "Code/Sprites/Caretaker", 2, 1);
            AddAuthor(content, "sherman", "sherman", "Full Auto Sherman", "Main sprite creator", 3, 1);
            AddAuthor(content, "schrott", "schrott", "MrSchrott", "Various code stuff", 4, 1);
            AddAuthor(content, "bluenight", "bluenight", "BlueNight", "Various code & sprite stuff", 1, 2);
            AddAuthor(content, "ariel", "ariel", "Arielp2", "Various sprite stuff", 2, 2);
            AddAuthor(content, "trike", "trike", "Trike", "Various sprite stuff", 3, 2);
            AddAuthor(content, "kuvalda", "sss", "Oleg Kuvalda", "0.51.2+ fixes", 4, 2);
        }

        private static void AddAuthor(Transform content, string id, string icon, string title, string description, int x, int y)
        {
            new ButtonBuilder(id)
                .SetSprite(Resources.Load<Sprite>("ui/icons/authors/" + icon))
                .SetTitle(title)
                .SetDescription(description)
                .SetPosition(x, y)
                .SetType(ButtonType.Click)
                .SetTransform(content)
                .Build();
        }
    }

    class AchievementsWindow : ModWindowBase
    {
        public static int MoveDown = -50;
        private const int GridTop = -68; // leaves room for the progress line
        private static Text _header;
        private static readonly Color OpenColor = new Color(0.45f, 1f, 0.45f, 1f);
        private static readonly Color FrameColor = new Color(0.1f, 1f, 0.1f, 1f);
        private static readonly Dictionary<Image, Color> ClosedColors = new Dictionary<Image, Color>();

        // Refreshes on every opening, so language changes and new items show up.
        private class RefreshOnOpen : MonoBehaviour
        {
            private void OnEnable() => Refresh();
        }

        public static void init()
        {
            Transform content = CreateBaseWindow("AchievementsWindow", ModernBoxLocale.Tr("Here's a list of achievements!"));

            _header = content.Find("Name").GetComponent<Text>();
            LocalizedText localized = _header.GetComponent<LocalizedText>();
            if (localized != null) Object.Destroy(localized);
            RectTransform headerRect = _header.rectTransform;
            headerRect.pivot = new Vector2(0.5f, headerRect.pivot.y);

            ModernBoxLocale.Button("ResetButtonM2", Resources.Load<Sprite>("ui/Icons/Reset"), "Reset Progress", "Delete all achievement Data.", new Vector2(132, MoveDown * 4), ButtonType.Click, content, AchievementManager.Instance.ResetAchievements);

            List<M3Achievement> achievements = AchievementManager.Instance.GetAllAchievements();
            int count = 0;
            int xOffset = 0;
            int yOffset = 0;

            foreach (var achievement in achievements)
            {
                bool unlocked = AchievementManager.Instance.IsAchievementUnlocked(achievement.ID);
                string achievementName = unlocked ? achievement.Name : "???";
                string achievementDescription = unlocked ? achievement.Description : "???";

                Vector2 position = new Vector2(60 + xOffset, GridTop + yOffset);
                ModernBoxLocale.Button(achievement.ID, Resources.Load<Sprite>(achievement.SpritePath), achievementName, achievementDescription, position, ButtonType.Click, content, null);

                count++;
                xOffset += 36;
                if (count % 5 == 0)
                {
                    yOffset -= 36;
                    xOffset = 0;
                }
            }

            CenterHeaderOverIcons(achievements);
            _header.gameObject.AddComponent<RefreshOnOpen>();
            Refresh();
        }

        // Uses the icons' own anchor, so the header stays centered whatever width the content gets.
        private static void CenterHeaderOverIcons(List<M3Achievement> achievements)
        {
            float left = float.MaxValue, right = float.MinValue, anchorX = 0f;
            foreach (var achievement in achievements)
            {
                if (!PowerButtons.CustomButtons.TryGetValue(achievement.ID, out PowerButton button)) continue;
                RectTransform rect = button.GetComponent<RectTransform>();
                float center = rect.anchoredPosition.x + (0.5f - rect.pivot.x) * rect.rect.width * rect.localScale.x;
                left = Mathf.Min(left, center);
                right = Mathf.Max(right, center);
                anchorX = rect.anchorMin.x;
            }
            if (left > right) return;

            RectTransform headerRect = _header.rectTransform;
            headerRect.anchorMin = new Vector2(anchorX, headerRect.anchorMin.y);
            headerRect.anchorMax = new Vector2(anchorX, headerRect.anchorMax.y);
            headerRect.anchoredPosition = new Vector2((left + right) / 2f, headerRect.anchoredPosition.y);
        }

        public static void Refresh()
        {
            AchievementManager manager = AchievementManager.Instance;
            if (manager == null || _header == null) return;

            List<M3Achievement> achievements = manager.GetAllAchievements();
            int done = 0;
            foreach (var achievement in achievements)
            {
                string id = achievement.ID;
                bool unlocked = manager.IsAchievementUnlocked(id);
                if (unlocked) done++;
                if (!PowerButtons.CustomButtons.TryGetValue(id, out PowerButton button)) continue;

                if (unlocked)
                {
                    string description = ModernBoxLocale.FromFile(id + "_description");
                    EditButton(id, ModernBoxLocale.FromFile(id), description);
                    string rewards = manager.DescribeRewards(id);
                    if (rewards.Length > 0) ModernBoxLocale.Description(id, description + "\n" + rewards);
                }
                else
                {
                    EditButton(id, "???", "???");
                }
                Highlight(button, unlocked);
            }

            int percent = achievements.Count > 0 ? Mathf.RoundToInt(100f * done / achievements.Count) : 0;
            string progress = (ModernBoxLocale.IsUkrainian() ? "Прогрес" : "Progress") + $": {done}/{achievements.Count} ({percent}%)";
            _header.text = "<color=#FFD700>" + ModernBoxLocale.FromFile("Here's a list of achievements!") + "</color>\n<color=#FFFFFF>" + progress + "</color>";
        }

        private static void Highlight(PowerButton button, bool unlocked)
        {
            Image image = button.GetComponent<Image>();
            if (image == null) return;
            if (!ClosedColors.ContainsKey(image)) ClosedColors[image] = image.color;
            image.color = unlocked ? OpenColor : ClosedColors[image];

            Outline frame = image.GetComponent<Outline>();
            if (frame == null) frame = image.gameObject.AddComponent<Outline>();
            frame.effectColor = FrameColor;
            frame.effectDistance = new Vector2(2f, -2f);
            frame.useGraphicAlpha = false;
            frame.enabled = unlocked;
        }

        public static bool EditButton(string buttonID, string newLocalName, string newLocalDescription)
        {
            if (PowerButtons.CustomButtons.TryGetValue(buttonID, out PowerButton targetButton))
            {
                ModernBoxLocale.ButtonText(buttonID, newLocalName, newLocalDescription);
                return true;
            }

            ModernBoxLogger.Error($"PowerButton with name '{buttonID}' not found.");
            return false;
        }
    }
}
