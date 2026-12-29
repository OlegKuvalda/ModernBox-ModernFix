// Fixed by Oleg Kuvalda for WorldBox 0.51.2+
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using NCMS;
using NCMS.Utils;
using NeoModLoader.General;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Events;
namespace ModernBox {
    internal static class ModernBoxLocale {
        private static readonly Dictionary<string, string> Texts = new Dictionary<string, string>(), German = new Dictionary<string, string>(), En = Load("en"), Ua = Load("ua");
        private static readonly HashSet<string> Masked = new HashSet<string>(); // locked "???" texts must not be translated
        static ModernBoxLocale() { foreach (var p in En) Register(p.Key, p.Value); }
        private static Dictionary<string, string> Load(string lang) {
            try { return JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(Path.Combine(Mod.Info.Path, "Locales", lang + ".json"))) ?? new Dictionary<string, string>(); }
            catch (System.Exception e) { ModernBoxLogger.Warning("Locales/" + lang + ".json: " + e.Message); return new Dictionary<string, string>(); }
        }
        private static string Lang => LocalizedTextManager.instance?.language;
        internal static bool IsChinese() => Lang == "cz" || Lang == "ch" || Lang == "zh" || Lang == "tc";
        internal static string Tr(string key) => LocalizedTextManager.stringExists(key) ? LocalizedTextManager.getText(key) : key;
        internal static bool HasKey(string key) => !string.IsNullOrEmpty(key) && Texts.ContainsKey(key);
        private static string Alt(string key) => (key.StartsWith("ModernBox") ? key.Replace("_button", "") : key).Replace(" Description", "_description"); // TabBuilder suffix
        private static bool TryUa(string key, out string text) {
            text = null;
            return !Masked.Contains(key) && (Ua.TryGetValue(key, out text) || Ua.TryGetValue(Alt(key), out text));
        }
        // Runtime descriptions (achievement rewards) that the json texts must not overwrite.
        private static readonly Dictionary<string, string> Overrides = new Dictionary<string, string>();
        internal static bool IsUkrainian() => Lang == "ua" || Lang == "uk";
        internal static string FromFile(string key) => IsUkrainian() && Ua.TryGetValue(key, out var ua) ? ua : En.TryGetValue(key, out var en) ? en : key;
        internal static void Description(string id, string text) {
            foreach (var key in new[] { id + " Description", id + "_description", id.Underscore() + "_description" }) {
                Overrides[key] = text; Texts[key] = text; LM.AddToCurrentLocale(key, text);
            }
        }
        private static string Value(string key) => Overrides.TryGetValue(key, out var custom) ? custom : Lang == "de" && German.TryGetValue(key, out var de) ? de : (Lang == "ua" || Lang == "uk") && TryUa(key, out var ua) ? ua : Texts.TryGetValue(key, out var en) ? en : key;
        internal static void Register(string key, string text) {
            if (string.IsNullOrEmpty(key)) return;
            Overrides.Remove(key);
            if (text == "???") Masked.Add(key); else Masked.Remove(key);
            if (text != "???" && Lang != "de" && (En.TryGetValue(key, out var json) || En.TryGetValue(Alt(key), out json))) text = json;
            if (text == "???") LM.Add("ua", key, text); else if (TryUa(key, out var ua)) LM.Add("ua", key, ua);
            Texts[key] = text ?? ""; LM.Add("en", key, Texts[key]); LM.AddToCurrentLocale(key, Value(key));
        }
        internal static void Bilingual(string key, string de, string en) { German[key] = de; LM.Add("de", key, de); Register(key, en); }
        internal static void Apply() { if (LocalizedTextManager.instance != null) foreach (var key in Texts.Keys) LM.AddToCurrentLocale(key, Value(key)); }
        internal static void Alias(string alias, string key) {
            if (alias == key || !En.TryGetValue(key, out var en)) return;
            En[alias] = en;
            if (Ua.TryGetValue(key, out var ua)) Ua[alias] = ua;
            Register(alias, en);
        }
        internal static ScrollWindow Window(string id, string title) {
            if (!Texts.ContainsKey(id)) Register(id, title);
            ScrollWindow visible = ScrollWindow.getCurrentWindow(), window = Windows.CreateNewWindow(id, Value(id));
            if (visible != null && visible.gameObject.activeInHierarchy && ScrollWindow.getCurrentWindow() != visible) AccessTools.Method(typeof(ScrollWindow), "setCurrentWindow").Invoke(null, new object[] { visible });
            return window;
        }
        internal static PowerButton Button(string id, Sprite sprite, string title, string description, Vector2 position, ButtonType type = ButtonType.Click, Transform parent = null, UnityAction call = null) {
            ButtonText(id, title, description);
            GodPower power = type == ButtonType.GodPower ? AssetManager.powers.get(id) : null;
            if (power != null) { Register(power.getLocaleID(), title ?? id); Register(power.getDescriptionID(), description ?? title ?? id); }
            return PowerButtons.CreateButton(id, sprite, Value(id), Value(id + " Description"), position, type, parent, call);
        }
        internal static void ButtonText(string id, string title, string description) {
            Register(id, title ?? id); Register(id.Underscore(), title ?? id);
            foreach (var key in new[] { id + " Description", id + "_description", id.Underscore() + "_description" }) Register(key, description ?? title ?? id);
        }
    }
    [HarmonyPatch(typeof(LocalizedTextManager), nameof(LocalizedTextManager.loadLocalizedText))]
    internal static class ModernBoxLocaleReload { private static void Postfix() => ModernBoxLocale.Apply(); }
}
