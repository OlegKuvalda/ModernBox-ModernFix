using System.Collections.Generic;
using HarmonyLib;

namespace ModernBox
{
    // The game hides a unit when the zone of its ground tile is off screen, but aircraft are
    // drawn above that tile. Without extra zones below the view, a plane near the bottom edge
    // disappears while its sprite should still be visible.
    [HarmonyPatch(typeof(ZoneCamera), "fillVisibleZones")]
    internal static class AircraftCullingFix
    {
        private const int ExtraRowsBelow = 3; // 1 zone = 8 tiles

        // __0..__3 = startX, startY, width, height (the game's loops include width and height)
        static void Postfix(int __0, int __1, int __2,
            List<TileZone> ____visible_zones,
            HashSet<MapChunk> ____set_visible_chunks,
            List<MapChunk> ____list_visible_chunks)
        {
            ZoneCalculator zones = World.world.zone_calculator;
            for (int y = __1 - 1; y >= 0 && y >= __1 - ExtraRowsBelow; y--)
            {
                for (int x = __0; x <= __0 + __2; x++)
                {
                    if (x < 0 || x >= zones.zones_total_x) continue;
                    TileZone zone = zones.getZoneUnsafe(x, y);
                    ____visible_zones.Add(zone);
                    zone.visible = true;
                    if (____set_visible_chunks.Add(zone.chunk)) ____list_visible_chunks.Add(zone.chunk);
                }
            }
        }
    }
}
