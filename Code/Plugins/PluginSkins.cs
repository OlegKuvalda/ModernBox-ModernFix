// Fixed by Oleg Kuvalda for WorldBox 0.51.2+
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ModernBox
{
    internal static class PluginSkins
    {
        internal const string UnitKey = "mb_plugin_unit";
        private const string HealedKey = "mb_plugin_healed";
        private const string HealthKey = "mb_plugin_health";
        internal static readonly ConcurrentDictionary<long, PluginSkin> Active = new ConcurrentDictionary<long, PluginSkin>();
        private static readonly Dictionary<string, PluginSkin> ById = new Dictionary<string, PluginSkin>();
        private static readonly List<PluginSkin> Rules = new List<PluginSkin>();

        internal static void Register(PluginSkin skin)
        {
            if (skin == null || string.IsNullOrEmpty(skin.Id)) return;
            ById[skin.Id] = skin;
            if (skin.Match != null) Rules.Add(skin);
        }

        internal static void Scan()
        {
            if (ById.Count == 0) return;
            if (!Config.game_loaded || World.world == null || SmoothLoader.isLoading())
            {
                // Actor ids repeat between worlds, so forget them while a world is loading.
                Active.Clear();
                return;
            }
            var seen = new HashSet<long>();
            foreach (Actor actor in World.world.units)
            {
                if (actor == null || !actor.isAlive()) continue;
                seen.Add(actor.getID());
                Apply(actor, Resolve(actor));
            }
            foreach (long id in Active.Keys)
                if (!seen.Contains(id)) Active.TryRemove(id, out _);
        }

        private static PluginSkin Resolve(Actor actor)
        {
            foreach (PluginSkin rule in Rules)
            {
                try { if (rule.Match(actor)) return rule; }
                catch (Exception e) { ModernBoxLogger.Warning($"[Plugins] {rule.Id}: {e.Message}"); }
            }
            actor.data.get(UnitKey, out string unit, null);
            return unit != null && ById.TryGetValue(unit, out PluginSkin skin) ? skin : null;
        }

        internal static void Apply(Actor actor, PluginSkin skin)
        {
            long id = actor.getID();
            Active.TryGetValue(id, out PluginSkin old);
            if (old == skin)
            {
                // Kept in the save: the game clamps health to the base maximum on load.
                if (skin != null) actor.data.set(HealthKey, actor.getHealth());
                return;
            }
            if (skin == null) Active.TryRemove(id, out _);
            else Active[id] = skin;
            actor.clearSprites();
            actor.setStatsDirty();
            actor.updateStats();
            if (skin != null) ModernBoxLogger.Log($"[Plugins] {skin.Id} applied to actor {id}, sprite: {(skin.Sprite != null ? skin.Sprite.texture.width + "x" + skin.Sprite.texture.height : "none")}");
            if (skin == null)
            {
                if (actor.getHealth() > actor.getMaxHealth()) actor.setHealth(actor.getMaxHealth());
                actor.data.set(HealthKey, 0);
                return;
            }
            actor.data.get(HealedKey, out string healed, null);
            if (healed != skin.Id)
            {
                actor.data.set(HealedKey, skin.Id);
                actor.setHealth(actor.getMaxHealth());
                string tipKey = "plugin_skin_" + skin.Id + "_tip", tip = ModernBoxLocale.FromFile(tipKey);
                if (tip == tipKey) tip = skin.Tip;
                if (!string.IsNullOrEmpty(tip)) WorldTip.showNow(tip, false, "top", 3f);
            }
            else if (old == null)
            {
                actor.data.get(HealthKey, out int saved, 0);
                if (saved > 0) actor.setHealth(Math.Min(saved, actor.getMaxHealth()));
            }
        }
    }

    // The world renderer takes the body frame from calculateMainSprite...
    [HarmonyPatch(typeof(Actor), "calculateMainSprite")]
    internal static class PluginMainSpritePatch
    {
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(Actor __instance, ref Sprite __result)
        {
            if (PluginSkins.Active.Count > 0 && PluginSkins.Active.TryGetValue(__instance.getID(), out PluginSkin skin) && skin.Sprite != null)
                __result = skin.Sprite;
        }
    }

    // ...and then rebuilds it with skin colours and the human layers. Skip that for custom art.
    [HarmonyPatch(typeof(Actor), "calculateColoredSprite")]
    internal static class PluginColoredSpritePatch
    {
        private static bool Prefix(Actor __instance, ref Sprite __result)
        {
            if (PluginSkins.Active.Count == 0 || !PluginSkins.Active.TryGetValue(__instance.getID(), out PluginSkin skin) || skin.Sprite == null)
                return true;
            __result = skin.Sprite;
            return false;
        }
    }

    [HarmonyPatch(typeof(Actor), "checkSpriteToRender")]
    internal static class PluginSpritePatch
    {
        private static void Postfix(Actor __instance, ref Sprite __result)
        {
            if (PluginSkins.Active.Count > 0 && PluginSkins.Active.TryGetValue(__instance.getID(), out PluginSkin skin) && skin.Sprite != null)
                __result = skin.Sprite;
        }
    }

    [HarmonyPatch(typeof(Actor), "checkHasRenderedItem")]
    internal static class PluginItemPatch
    {
        private static void Postfix(Actor __instance, ref bool __result)
        {
            if (__result && PluginSkins.Active.TryGetValue(__instance.getID(), out PluginSkin skin) && skin.Sprite != null)
                __result = false;
        }
    }

    [HarmonyPatch(typeof(Actor), "updateStats")]
    internal static class PluginStatsPatch
    {
        // __state: -1 = no recalculation, otherwise the health to restore (int.MaxValue = the game grants a full heal).
        private static void Prefix(Actor __instance, out int __state) =>
            __state = !__instance.isStatsDirty() ? -1 : __instance.event_full_stats ? int.MaxValue : __instance.getHealth();

        private static void Postfix(Actor __instance, int __state)
        {
            if (__state < 0 || !__instance.isAlive() || !PluginSkins.Active.TryGetValue(__instance.getID(), out PluginSkin skin)) return;
            foreach (var stat in skin.Stats) __instance.stats[stat.Key] += stat.Value;
            // The game has already clamped health to the maximum without the bonus, so put the old value back.
            __instance.setHealth(Math.Min(__state, __instance.getMaxHealth()));
        }
    }
}
