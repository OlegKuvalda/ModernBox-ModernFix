// Fixed by Oleg Kuvalda for WorldBox 0.51.2+
using System;
using System.IO;
using System.Linq;
using System.Text;
using NCMS.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace ModernBox
{
    class PluginsWindow : ModWindowBase
    {
        private const string WindowId = "PluginsWindow";
        private static Text _list, _header;
        private static RectTransform _content;

        private class RefreshOnOpen : MonoBehaviour
        {
            private void OnEnable() => Refresh();
        }

        internal static void Init()
        {
            Transform content = CreateBaseWindow(WindowId, ModernBoxLocale.Tr("Installed plugins"));
            _content = content.GetComponent<RectTransform>();
            Text header = content.Find("Name").GetComponent<Text>();
            // The title is set in Refresh, so it follows the current game language.
            LocalizedText localized = header.GetComponent<LocalizedText>();
            if (localized != null) UnityEngine.Object.Destroy(localized);
            _header = header;

            ModernBoxLocale.Button("modernbox_plugins_folder_window", Icon("ui/icons/iconabout"), "Open Plugins folder", "Put each plugin into its own subfolder.", new Vector2(132, -50), ButtonType.Click, content, OpenFolder);

            var go = new GameObject("PluginList", typeof(RectTransform), typeof(Text), typeof(RefreshOnOpen));
            go.transform.SetParent(content, false);
            _list = go.GetComponent<Text>();
            _list.font = header.font;
            _list.fontSize = 8;
            _list.color = Color.white;
            _list.supportRichText = true;
            RectTransform rect = _list.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(header.rectTransform.anchoredPosition.x, -75f);
            rect.sizeDelta = new Vector2(180, 0);

            AddTabButtons();
            Refresh();
        }

        private static void AddTabButtons()
        {
            Transform tab = Buttonz.getPowersTab("ModernBoxPlugins").transform;
            Button("modernbox_plugins_list", Icon("ui/icons/iconabout"), "Installed plugins", "Plugin list, authors and achievements.", 0, 0, () => Windows.ShowWindow(WindowId), tab);
            Button("modernbox_plugins_folder", Icon("ui/icons/Reset"), "Open Plugins folder", "Put each plugin into its own subfolder.", 0, 1, OpenFolder, tab);

            for (int i = 0; i < PluginContent.Units.Count; i++)
            {
                var (unit, sprite) = PluginContent.Units[i];
                string title = PluginContent.Text(unit.name ?? unit.id, unit.name_ua);
                new ButtonBuilder(unit.id)
                    .SetSprite(sprite ?? Icon("ui/icons/warhamma"))
                    .SetTitle(title)
                    .SetDescription(PluginContent.Text(unit.description ?? title, unit.description_ua))
                    .SetPosition(1 + i / 2, i % 2)
                    .SetType(ButtonType.GodPower)
                    .SetTransform(tab)
                    .AsUnitSpawner(unit.baseId)
                    .SetCustomClickAction((tile, _) => PluginContent.Spawn(unit, tile))
                    .Build();
            }
        }

        private static void Button(string id, Sprite sprite, string title, string description, int x, int y, UnityEngine.Events.UnityAction action, Transform tab) =>
            new ButtonBuilder(id).SetSprite(sprite).SetTitle(title).SetDescription(description).SetPosition(x, y)
                .SetType(ButtonType.Click).SetTransform(tab).SetFunction(action).Build();

        private static Sprite Icon(string path) => Resources.Load<Sprite>(path);

        private static void OpenFolder()
        {
            Directory.CreateDirectory(PluginManager.Root);
            Application.OpenURL(new Uri(PluginManager.Root).AbsoluteUri);
        }

        // Locales/*.json key "plugin_<folder>_<field>" wins; other plugins keep the plugin.json text.
        private static string Localized(PluginInfo p, string field, string fallback)
        {
            string key = "plugin_" + Path.GetFileName(p.folder) + "_" + field;
            string text = ModernBoxLocale.FromFile(key);
            return text != key ? text : fallback;
        }

        private static void Refresh()
        {
            if (_list == null) return;
            _header.text = "<color=#FFD700>" + ModernBoxLocale.FromFile("Installed plugins") + "</color>\n\t\t\t";
            var text = new StringBuilder();
            foreach (PluginInfo p in PluginManager.Plugins)
            {
                text.Append($"<color=#FFD700><b>{Localized(p, "name", p.name)}</b></color> {p.version}");
                if (!string.IsNullOrEmpty(p.author)) text.Append($" — {Localized(p, "author", p.author)}");
                if (!p.enabled) text.Append($" ({ModernBoxLocale.FromFile("plugins_off")})");
                text.AppendLine().AppendLine(Localized(p, "description", PluginContent.Text(p.description, p.description_ua)));
                if (p.error != null) text.AppendLine($"<color=#FF6060>{p.error.Replace('<', '(')}</color>");
                text.AppendLine();
            }
            foreach (PluginAchievement a in PluginContent.Achievements.OrderBy(a => a.key))
                text.AppendLine($"{(a.Progress >= a.count ? "★" : "☆")} {PluginContent.Text(a.name, a.name_ua)} ({a.Progress}/{a.count}) {PluginContent.Text(a.description, a.description_ua)}");

            _list.text = text.ToString();
            float height = _list.preferredHeight;
            _list.rectTransform.sizeDelta = new Vector2(180, height);
            _content.sizeDelta = new Vector2(_content.sizeDelta.x, height + 90);
        }
    }
}
