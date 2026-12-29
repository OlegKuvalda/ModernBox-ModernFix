// Fixed by Oleg Kuvalda for WorldBox 0.51.2+
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace ModernBox
{
    internal class PluginUnit
    {
        public string id, name, name_ua, description, description_ua, sprite;
        [JsonProperty("base")] public string baseId;
        public Dictionary<string, float> stats;
    }

    internal class PluginAchievement
    {
        public string id, name, name_ua, description, description_ua, unit;
        public int count = 1;
        [JsonIgnore] public string key;
        public int Progress => PlayerPrefs.GetInt(key, 0);
    }

    internal static class PluginContent
    {
        internal static readonly List<(PluginUnit unit, Sprite sprite)> Units = new List<(PluginUnit, Sprite)>();
        internal static readonly List<PluginAchievement> Achievements = new List<PluginAchievement>();

        internal static string Text(string en, string ua) => ModernBoxLocale.IsUkrainian() && !string.IsNullOrEmpty(ua) ? ua : en;

        internal static T Read<T>(string folder, string file) where T : class
        {
            string path = Path.Combine(folder, file);
            return File.Exists(path) ? JsonConvert.DeserializeObject<T>(File.ReadAllText(path)) : null;
        }

        internal static void Load(PluginInfo info)
        {
            var context = new PluginContext { Folder = info.folder, Name = info.name };
            string prefix = "mbp_" + Path.GetFileName(info.folder) + "_";
            foreach (string file in new[] { "units.json", "vehicles.json" })
                foreach (PluginUnit unit in Read<List<PluginUnit>>(info.folder, file) ?? new List<PluginUnit>())
                {
                    if (string.IsNullOrEmpty(unit.id) || unit.baseId == null || !AssetManager.actor_library.has(unit.baseId))
                    {
                        context.Log($"{file}: skipped '{unit.id}', unknown base '{unit.baseId}'");
                        continue;
                    }
                    unit.id = prefix + unit.id;
                    Sprite sprite = context.LoadSprite(unit.sprite, new Vector2(0.5f, 0.1f));
                    var skin = new PluginSkin { Id = unit.id, Sprite = sprite };
                    if (unit.stats != null) skin.Stats = unit.stats;
                    context.RegisterSkin(skin);
                    Units.Add((unit, sprite));
                }

            foreach (PluginAchievement achievement in Read<List<PluginAchievement>>(info.folder, "achievements.json") ?? new List<PluginAchievement>())
            {
                achievement.key = "mb_plugin_ach_" + prefix + achievement.id;
                achievement.unit = prefix + achievement.unit;
                Achievements.Add(achievement);
            }
        }

        internal static bool Spawn(PluginUnit unit, WorldTile tile)
        {
            Actor actor = World.world.units.spawnNewUnit(unit.baseId, tile);
            if (actor == null) return false;
            actor.data.set(PluginSkins.UnitKey, unit.id);
            PluginSkins.Scan();
            foreach (PluginAchievement a in Achievements)
            {
                if (a.unit != unit.id || a.Progress >= a.count) continue;
                PlayerPrefs.SetInt(a.key, a.Progress + 1);
                if (a.Progress >= a.count) WorldTip.showNow(Text(a.name, a.name_ua), false, "top", 4f);
            }
            return true;
        }
    }
}
