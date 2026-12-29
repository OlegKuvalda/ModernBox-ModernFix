// Fixed by Oleg Kuvalda for WorldBox 0.51.2+
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using ModernBox;

public class BombBuilder
{
    private static readonly FieldInfo CachedDropAssetField = typeof(GodPower).GetField("cached_drop_asset", BindingFlags.NonPublic | BindingFlags.Instance);
    private string id;
    private string texturePath;
    private float dropScale = 0.2f;
    private float fallingChance = 0.01f;
    private PowerAction clickPowerAction;
    private DropsAction onDropLandAction;
    private WorldAction bombEffectAction;
    private float damage = 5000;
    private int explodeStrength = 50;

    public BombBuilder(string id) { this.id = id; }
    public BombBuilder SetTexturePath(string path) { texturePath = path; return this; }
    public BombBuilder SetDropScale(float scale) { dropScale = scale; return this; }
    public BombBuilder SetFallingChance(float chance) { fallingChance = chance; return this; }
    public BombBuilder SetDropLandAction(DropsAction action) { onDropLandAction = action; return this; }
    public BombBuilder SetClickPowerAction(PowerAction action) { clickPowerAction = action; return this; }
    public BombBuilder SetBombEffectAction(WorldAction action) { bombEffectAction = action; return this; }
    public BombBuilder SetDamage(float dmg) { damage = dmg; return this; }
    public BombBuilder SetExplodeStrength(int strength) { explodeStrength = strength; return this; }

    public void Build()
    {
        DropAsset drop = new DropAsset
        {
            id = $"spawn_{id}",
            path_texture = texturePath,
            default_scale = dropScale,
            random_frame = true,
            random_flip = true,
            action_landed = onDropLandAction
        };
        AssetManager.drops.add(drop);

        GodPower power = new GodPower
        {
            id = $"{id}_button",
            name = $"{id}_button",
            hold_action = true,
            show_tool_sizes = true,
            ignore_cursor_icon = true,
            falling_chance = fallingChance,
            drop_id = drop.id,
            click_power_action = clickPowerAction,
            click_power_brush_action = AssetManager.powers.loopWithCurrentBrushPowerForDropsFull
        };
        CachedDropAssetField?.SetValue(power, drop);
        AssetManager.powers.add(power);

        AssetManager.terraform.add(new TerraformOptions
        {
            id = id,
            damage = (int)damage,
            flash = true,
            shake = true,
            apply_force = true,
            explode_tile = true,
            explosion_pixel_effect = true,
            damage_buildings = true,
            remove_tornado = true,
            remove_frozen = true,
            explode_and_set_random_fire = true,
            attack_type = AttackType.Explosion,
            explode_strength = explodeStrength,
            bomb_action = bombEffectAction
        });
    }
}

public class CloudBuilder
{
    private static readonly FieldInfo CachedSpritesField = typeof(CloudAsset).GetField("cached_sprites", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
    private static readonly FieldInfo CachedDropAssetField = typeof(GodPower).GetField("cached_drop_asset", BindingFlags.NonPublic | BindingFlags.Instance);
    private string id;
    private string name;
    private string colorHex = "#FFFFFF";
    private float speedMax = 4f;
    private string[] pathSprites;
    private CloudAction cloudAction;
    private string dropTexturePath;
    private float dropScale = 0.2f;
    private DropsAction actionCloudSpawn;
    private DropsAction actionCloudRain;
    private float fallingChance = 0.01f;
    private PowerAction clickPowerAction;

    public CloudBuilder(string id) { this.id = id; }
    public CloudBuilder SetName(string name) { this.name = name; return this; }
    public CloudBuilder SetColorHex(string hex) { colorHex = hex; return this; }
    public CloudBuilder SetSpeedMax(float speed) { speedMax = speed; return this; }
    public CloudBuilder SetPathSprites(string[] sprites) { pathSprites = sprites; return this; }
    public CloudBuilder SetCloudAction(CloudAction action) { cloudAction = action; return this; }
    public CloudBuilder SetDropTexturePath(string path) { dropTexturePath = path; return this; }
    public CloudBuilder SetDropScale(float scale) { dropScale = scale; return this; }
    public CloudBuilder SetActionCloudSpawn(DropsAction action) { actionCloudSpawn = action; return this; }
    public CloudBuilder SetActionCloudRain(DropsAction action) { actionCloudRain = action; return this; }
    public CloudBuilder SetFallingChance(float chance) { fallingChance = chance; return this; }
    public CloudBuilder SetClickPowerAction(PowerAction action) { clickPowerAction = action; return this; }

    public void Build()
    {
        string spawnCloudDropId = $"spawn_{id}";
        string spawnRainDropId = $"spawn_{id}_2";

        CloudAsset cloud = new CloudAsset
        {
            id = id,
            color_hex = colorHex,
            drop_id = spawnRainDropId,
            cloud_action_1 = cloudAction,
            path_sprites = pathSprites,
            speed_max = speedMax
        };

        if (CachedSpritesField == null)
            Debug.LogWarning("[CloudBuilder] Could not find cached_sprites field via reflection!");
        else if (pathSprites != null && pathSprites.Length > 0)
        {
            List<Sprite> loadedSprites = new List<Sprite>(pathSprites.Length);
            foreach (string path in pathSprites)
            {
                if (string.IsNullOrEmpty(path)) continue;
                Sprite sprite = Resources.Load<Sprite>(path);
                if (sprite == null) Debug.LogWarning($"[CloudBuilder] Failed to load sprite: {path}");
                else loadedSprites.Add(sprite);
            }
            CachedSpritesField.SetValue(cloud, loadedSprites.ToArray());
        }
        AssetManager.clouds.add(cloud);

        DropAsset spawnDrop = AddDrop(spawnCloudDropId, actionCloudSpawn);
        AddDrop(spawnRainDropId, actionCloudRain);

        GodPower power = new GodPower
        {
            id = id,
            name = string.IsNullOrEmpty(name) ? id : name,
            hold_action = true,
            show_tool_sizes = true,
            ignore_cursor_icon = true,
            falling_chance = fallingChance,
            drop_id = spawnCloudDropId,
            click_power_action = clickPowerAction,
            click_power_brush_action = AssetManager.powers.loopWithCurrentBrushPowerForDropsFull
        };
        CachedDropAssetField?.SetValue(power, spawnDrop);
        AssetManager.powers.add(power);
    }

    private DropAsset AddDrop(string dropId, DropsAction landed)
    {
        DropAsset drop = new DropAsset
        {
            id = dropId,
            path_texture = dropTexturePath,
            default_scale = dropScale,
            random_frame = true,
            random_flip = true,
            action_landed = landed
        };
        AssetManager.drops.add(drop);
        return drop;
    }
}

public class BombEffects
{
    public static TerraformOptions EraserTerraform;

    public static void Init()
    {
        LoadEffects();
        LoadTerraforms();
    }

    private static string boomSound;

    private static void LoadEffects()
    {
        boomSound = AssetManager.effects_library.get("fx_explosion_huge")?.sound_launch ?? "event:/SFX/EXPLOSIONS/ExplosionHuge";
        Add("fx_ice_bomb", "IceBomb");
        Add("fx_dankymatter_effect", "DankyMatter", false);
        Add("fx_color_grenade", "Colornade");
        Add("fx_blood_lightning", "BloodLightning");
        Add("fx_explosion_blue", "NoNuke");
        Add("fx_explosion_dank", "DankEffect");
        Add("fx_testy_westy", "TestyWesty");
        Add("fx_kwell_1", "Kwell");
        Add("fx_kwell_2", "Kwell2");
        Add("fx_upward_explosion", "ExplodingPillarThingy");
        Add("fx_filled_map", "MapFull");
        Add("fx_ground_explosion", "GroundExplosion");
    }

    private static void Add(string id, string sprite, bool onMap = true)
    {
        EffectAsset effect = new EffectAsset
        {
            id = id,
            use_basic_prefab = true,
            sorting_layer_id = "EffectsTop",
            sprite_path = "Effects/" + sprite,
            draw_light_area = true,
            limit = 100,
            sound_launch = boomSound
        };
        if (onMap)
        {
            effect.show_on_mini_map = true;
            effect.draw_light_size = 2f;
            effect.draw_light_area_offset_y = 5f;
        }
        AssetManager.effects_library.add(effect);
    }

    private static void LoadTerraforms()
    {
        EraserTerraform = new TerraformOptions
        {
            id = "eraser_explosion",
            damage = 10000,
            explode_strength = 1,
            remove_trees_fully = true,
            destroy_buildings = true,
            applies_to_high_flyers = true,
            shake = false,
            bomb_action = BombUtilities.Instance.action_EraserClickOTHER
        };
        AssetManager.terraform.add(EraserTerraform);
    }
}

namespace ModernBox
{
    public class Bombs
    {
        public static void Init()
        {
            var u = BombUtilities.Instance;
            Add("moab", u.action_MOABClick, u.action_MOABClickOTHER);
            Add("clusternuke", u.action_ClusterClick, null);
            Add("icebomb", u.action_IceClick, u.action_IceClickOTHER);
            Add("firebomb", u.action_FireBombClick, null);
            Add("tuxium", u.action_TuxiumClick, u.action_TuxiumClickOTHER);
            
            Add("fury", u.action_FuryClick, u.action_FuryClickOTHER);
            Add("overload", u.action_OverloadClick, u.action_OverloadClickOTHER);
            Add("zombie", u.action_ZombieClick, u.action_ZombieClickOTHER);
            Add("xeno", u.action_XenoClick, u.action_XenoClickOTHER);
            Add("jupiter", u.action_JupiterClick, u.action_JupiterClickOTHER);
            Add("mini", u.action_MiniClick, u.action_MiniClickOTHER);
            Add("death", u.action_DeathClick, u.action_DeathClickOTHER);
            Add("cobalt", u.action_CobaltClick, u.action_CobaltClickOTHER);
            Add("nodmg", u.action_NoDmgClick, u.action_NoDmgClickOTHER);
            Add("agrenade", u.action_AGrenadeClick, u.action_AGrenadeClickOTHER);
            Add("colorg", u.action_ColorGClick, u.action_ColorGClickOTHER);
            Add("eraser", u.action_EraserClick, u.action_EraserClickOTHER);
            Add("agony", u.action_AgonyClick, u.action_AgonyClickOTHER);
            Add("ultron", u.action_UltronClick, u.action_UltronClickOTHER);
            Add("nsa", u.action_NSAClick, u.action_NSAClickOTHER);
            Add("test", u.action_TestClick, u.action_TestClickOTHER);
        }

        private static void Add(string id, DropsAction land, WorldAction effect)
        {
            new BombBuilder(id)
                .SetTexturePath("drops/drop_czarbomba")
                .SetDropLandAction(land)
                .SetClickPowerAction(new PowerAction(Buttonz.Stuff_Drop))
                .SetBombEffectAction(effect)
                .Build();
        }
    }

    public class BombUtilities : MonoBehaviour
    {
        public static BombUtilities Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private static void Flash(WorldTile pTile, string id)
        {
            EffectsLibrary.spawn("fx_nuke_flash", pTile, id);
            World.world.startShake(pIntensity: 2.5f, pShakeX: true);
        }

        private static bool Ready(WorldTile pTile, float min, float max, int check = 190, string effect = "fx_explosion_huge")
        {
            EffectsLibrary.spawnAtTileRandomScale(effect, pTile, min, max);
            StatManager.Instance?.DropBomb();
            return !World.world.explosion_checker.checkNearby(pTile, check);
        }

        private bool Blast(WorldTile pTile, float min, float max, float radius, float speed, int check = 190, string effect = "fx_explosion_huge", string terraform = "czar_bomba")
        {
            if (!Ready(pTile, min, max, check, effect)) return false;
            Explode(pTile, radius, speed, null, null, terraform, false);
            return true;
        }

        public void action_MOABClick(WorldTile pTile, string pPowerID) => Flash(pTile, "moab");
        public bool action_MOABClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null)
        {
            if (!Blast(pTile, 1.4f, 1.6f, 50f, 1000f, 90)) return false;
            ExplodeInFIRE(pTile, 90f);
            return true;
        }

        public void action_ClusterClick(WorldTile pTile, string pPowerID) => World.world.StartCoroutine(ClusterNukeCoroutine(pTile));

        public void action_IceClick(WorldTile pTile, string pPowerID) => Flash(pTile, "icebomb");
        public bool action_IceClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null)
        {
            if (!Ready(pTile, 1.4f, 1.6f, 30, "fx_ice_bomb")) return false;
            ExplodeInIce(pTile, 30f);
            return true;
        }

        public void action_FireBombClick(WorldTile pTile, string pPowerID)
        {
            EffectsLibrary.spawn("fx_nuke_flash", pTile, "firebomb");
            StatManager.Instance?.DropBomb();
            if (!World.world.explosion_checker.checkNearby(pTile, 120))
                ExplodeInFIRE(pTile, 120f);
        }

        public void action_TuxiumClick(WorldTile pTile, string pPowerID) => Flash(pTile, "tuxium");
        public bool action_TuxiumClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null) => Blast(pTile, 13.4f, 15.6f, 190f, 1500f, 290);

        

        public void action_FuryClick(WorldTile pTile, string pPowerID) => Flash(pTile, "fury");
        public bool action_FuryClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null)
        {
            if (!Ready(pTile, 16.4f, 15.6f, 1900)) return false;
            Explode(pTile, 1900f, 5000f, null, "deep_ocean", "czar_bomba", true);
            return true;
        }

        public void action_OverloadClick(WorldTile pTile, string pPowerID) => Flash(pTile, "overload");
        public bool action_OverloadClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null)
        {
            StatManager.Instance?.DropBomb();
            if (World.world.explosion_checker.checkNearby(pTile, 190)) return false;
            World.world.StartCoroutine(RepBombsCoroutine(pTile, 190f, 1000f, null, null, 5, 7.4f, 9.6f, "czar_bomba", false, 5, "fx_explosion_huge"));
            return true;
        }

        public void action_XenoClick(WorldTile pTile, string pPowerID) => Flash(pTile, "xeno");
        public bool action_XenoClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null) => Blast(pTile, 7.4f, 15.6f, 130f, 1300f);

        public void action_JupiterClick(WorldTile pTile, string pPowerID) => Flash(pTile, "jupiter");
        public bool action_JupiterClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null) => Blast(pTile, 7.4f, 15.6f, 170f, 1500f);

        public void action_MiniClick(WorldTile pTile, string pPowerID) => Flash(pTile, "mini");
        public bool action_MiniClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null) => Blast(pTile, 4.4f, 6.6f, 30f, 1000f);

        public void action_DeathClick(WorldTile pTile, string pPowerID) => Flash(pTile, "death");
        public bool action_DeathClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null) => Blast(pTile, 7.4f, 15.6f, 80f, 900f, 190, "fx_ground_explosion");

        public void action_CobaltClick(WorldTile pTile, string pPowerID) => Flash(pTile, "cobalt");
        public bool action_CobaltClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null) => Blast(pTile, 4.4f, 7.6f, 110f, 1000f);

        public void action_NoDmgClick(WorldTile pTile, string pPowerID) => Flash(pTile, "nodmg");
        public bool action_NoDmgClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null) => Blast(pTile, 5.4f, 8.6f, 1f, 1f, 190, "fx_explosion_blue", "nothing");

        public void action_AGrenadeClick(WorldTile pTile, string pPowerID) => Flash(pTile, "agrenade");
        public bool action_AGrenadeClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null) => Blast(pTile, 0.4f, 1.6f, 20f, 1000f, 190, "fx_explosion_small");

        public void action_ColorGClick(WorldTile pTile, string pPowerID) => Flash(pTile, "colorg");
        public bool action_ColorGClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null) => Blast(pTile, 7.4f, 15.6f, 190f, 1000f);

        public void action_EraserClick(WorldTile pTile, string pPowerID) => Flash(pTile, "eraser");
        public bool action_EraserClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null)
        {
            if (!Ready(pTile, 7.4f, 15.6f, 190, "fx_antimatter_effect")) return false;
            Explode(pTile, 350f, 2500f, null, "deep_ocean", "eraser_explosion", true);
            return true;
        }

        public void action_AgonyClick(WorldTile pTile, string pPowerID) => Flash(pTile, "agony");
        public bool action_AgonyClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null) => Blast(pTile, 7.4f, 15.6f, 190f, 1000f);

        public void action_UltronClick(WorldTile pTile, string pPowerID) => Flash(pTile, "ultron");
        public bool action_UltronClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null) => Blast(pTile, 7.4f, 15.6f, 190f, 1000f);

        public void action_NSAClick(WorldTile pTile, string pPowerID) => Flash(pTile, "nsa");
        public bool action_NSAClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null) => Blast(pTile, 7.4f, 15.6f, 1f, 1000f, 190, "fx_explosion_huge", "nothing");

        public void action_TestClick(WorldTile pTile, string pPowerID) => Flash(pTile, "test");
        public bool action_TestClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null) => Blast(pTile, 4.4f, 6.6f, 100f, 1300f, 190, "fx_explosion_nuke_atomic");

        public void action_ZombieClick(WorldTile pTile, string pPowerID) => Flash(pTile, "zombie");
        public bool action_ZombieClickOTHER(BaseSimObject pTarget = null, WorldTile pTile = null)
        {
            if (!Ready(pTile, 4.4f, 6.6f)) return false;
            Explode(pTile, 100f, 1300f, null, null, "czar_bomba", false, "infected", true, true);
            return true;
        }

        // Manu-Fix 033: MapBox survives loading/generation, but clearWorld advances this seed.
        // A blast belongs only to the world that started it; never stop unrelated coroutines.
        private static bool IsBombWorldCurrent(MapBox bombWorld, int bombSeed)
        {
            return bombWorld != null && object.ReferenceEquals(World.world, bombWorld)
                && MapBox.current_world_seed_id == bombSeed;
        }

        public void Explode(WorldTile centerTile, float radius, float tilesPerFrame, string toptiletype, string tiletype, string terraform, bool coolThing, string traitAdd = null, bool zombie = false, bool StopTerraform = false)
        {
            if (centerTile == null) return;
            World.world.StartCoroutine(ExplodeCoroutine(centerTile, radius, tilesPerFrame, toptiletype, tiletype, terraform, coolThing, traitAdd, zombie, StopTerraform));
        }

        private static Dictionary<WorldTile, List<Actor>> BuildTileActorLookup(MapBox bombWorld, int minX, int maxX, int minY, int maxY)
        {
            var map = new Dictionary<WorldTile, List<Actor>>();
            if (bombWorld?.units == null) return map;
            foreach (Actor a in bombWorld.units)
            {
                if (a == null || !a.isAlive()) continue;
                WorldTile t = a.current_tile;
                if (t == null || t.x < minX || t.x > maxX || t.y < minY || t.y > maxY) continue;
                if (!map.TryGetValue(t, out List<Actor> list))
                {
                    list = new List<Actor>(2);
                    map[t] = list;
                }
                list.Add(a);
            }
            return map;
        }

        private IEnumerator ExplodeCoroutine(WorldTile centerTile, float radius, float tilesPerFrame, string toptiletype, string tiletype, string terraform = "czar_bomba", bool coolThing = false, string traitAdd = null, bool zombie = false, bool StopTerraform = false)
        {
            MapBox bombWorld = World.world;
            int bombSeed = MapBox.current_world_seed_id;
            if (centerTile == null || !IsBombWorldCurrent(bombWorld, bombSeed)) yield break;
            Vector2Int center = centerTile.pos;
            int intRadius = Mathf.CeilToInt(radius);
            int inttilesPerFrame = Mathf.Max(1, Mathf.CeilToInt(tilesPerFrame));

            TopTileType topType = toptiletype != null ? AssetManager.top_tiles.get(toptiletype) : null;
            TileType tileType = tiletype != null ? AssetManager.tiles.get(tiletype) : null;
            TerraformOptions terry = AssetManager.terraform.get(terraform);
            bool needActors = !string.IsNullOrEmpty(traitAdd) || zombie;

            int minMapX = Mathf.Max(0, center.x - intRadius);
            int maxMapX = center.x + intRadius;
            int minMapY = Mathf.Max(0, center.y - intRadius);
            int maxMapY = center.y + intRadius;

            // Tile->actors lookup is built once per frame, only when actors are affected.
            Dictionary<WorldTile, List<Actor>> actorsByTile = needActors
                ? BuildTileActorLookup(bombWorld, minMapX, maxMapX, minMapY, maxMapY)
                : null;

            int tilesProcessed = 0;

            for (int r = 0; r <= intRadius; r++)
            {
                int minD2 = r > 0 ? (r * r - r + 1) : 0;
                int maxD2 = r * r + r;

                for (int x = -r; x <= r; x++)
                {
                    int checkX = center.x + x;
                    if (checkX < 0) continue;

                    int x2 = x * x;
                    int maxY2 = maxD2 - x2;
                    if (maxY2 < 0) continue;

                    int maxAbsY = Mathf.Min(r, (int)Mathf.Sqrt(maxY2));
                    int minY2 = minD2 - x2;
                    int minAbsY = minY2 <= 0 ? 0 : ((int)Mathf.Sqrt(minY2 - 1) + 1);

                    for (int y = -maxAbsY; y <= maxAbsY; y++)
                    {
                        if (minAbsY > 0 && y == -minAbsY + 1) { y = minAbsY - 1; continue; }

                        int checkY = center.y + y;
                        if (checkY < 0) continue;

                        if (!IsBombWorldCurrent(bombWorld, bombSeed)) yield break;
                        WorldTile tile = bombWorld.GetTile(checkX, checkY);
                        if (tile == null) continue;

                        if (needActors && actorsByTile.TryGetValue(tile, out List<Actor> actorsOnTile))
                        {
                            for (int i = 0; i < actorsOnTile.Count; i++)
                            {
                                Actor actor = actorsOnTile[i];
                                if (actor == null || !actor.isAlive() || actor.current_tile != tile) continue;
                                if (!string.IsNullOrEmpty(traitAdd)) actor.addTrait(traitAdd);
                                if (zombie) ActionLibrary.turnIntoZombie(actor);
                            }
                        }

                        // Manu-Fix 033: infection-only blasts need the same per-frame tile budget.
                        if (!StopTerraform)
                        {
                            if (!coolThing)
                                MapAction.applyTileDamage(tile, radius, terry);
                            else
                            {
                                tile.setTopTileType(null);
                                tile.setTileType(tileType);
                                if (toptiletype != null) tile.setTopTileType(topType);
                            }
                        }

                        if (++tilesProcessed >= inttilesPerFrame)
                        {
                            tilesProcessed = 0;
                            yield return null;
                            if (!IsBombWorldCurrent(bombWorld, bombSeed)) yield break;
                            if (needActors)
                                actorsByTile = BuildTileActorLookup(bombWorld, minMapX, maxMapX, minMapY, maxMapY);
                        }
                    }
                }
            }

            if (tilesProcessed > 0) yield return null;
        }

        private static IEnumerator RepBombsCoroutine(WorldTile centerTile, float radius, float tilesPerFrame, string toptiletype, string tiletype, int ammountOfBombs, float smallestSize, float largestSize, string terraform = "czar_bomba", bool coolThing = false, int timeBetweenBombs = 3, string effect = "fx_explopsion_huge")
        {
            MapBox bombWorld = World.world;
            int bombSeed = MapBox.current_world_seed_id;
            if (centerTile == null || !IsBombWorldCurrent(bombWorld, bombSeed)) yield break;

            for (int i = 0; i < ammountOfBombs; i++)
            {
                if (!IsBombWorldCurrent(bombWorld, bombSeed)) yield break;
                EffectsLibrary.spawnAtTileRandomScale(effect, centerTile, smallestSize, largestSize);
                Instance.Explode(centerTile, radius, tilesPerFrame, toptiletype, tiletype, terraform, coolThing);
                yield return new WaitForSeconds(timeBetweenBombs);
            }
        }

        private IEnumerator ClusterNukeCoroutine(WorldTile pTile)
        {
            MapBox bombWorld = World.world;
            int bombSeed = MapBox.current_world_seed_id;
            if (pTile == null || !IsBombWorldCurrent(bombWorld, bombSeed)) yield break;
            for (int i = 0; i < 5; i++)
            {
                if (!IsBombWorldCurrent(bombWorld, bombSeed)) yield break;

                WorldTile randomTile = bombWorld.GetTile(pTile.x + Random.Range(-35, 36), pTile.y + Random.Range(-35, 36)) ?? pTile;
                EffectsLibrary.spawnAtTileRandomScale("fx_explosion_huge", randomTile, 0.4f, 0.6f);
                bombWorld.startShake(0.3f, 0.01f, 2f, true, true);
                StatManager.Instance?.DropBomb();
                Explode(randomTile, 50f, 1000f, null, null, "czar_bomba", false);

                yield return new WaitForSeconds(0.4f);
            }
        }

        public void ExplodeInIce(WorldTile centerTile, float radius)
        {
            if (centerTile == null) return;
            World.world.StartCoroutine(FreezeCoroutine(centerTile, radius));
        }

        public void ExplodeInFIRE(WorldTile centerTile, float radius)
        {
            if (centerTile == null) return;
            World.world.StartCoroutine(IgniteCoroutine(centerTile, radius));
        }

        private IEnumerator FreezeCoroutine(WorldTile centerTile, float radius) => RingCoroutine(centerTile, radius, t => t.freeze());

        private IEnumerator IgniteCoroutine(WorldTile centerTile, float radius) => RingCoroutine(centerTile, radius, t => t.setFireData(true));

        private static IEnumerator RingCoroutine(WorldTile centerTile, float radius, System.Action<WorldTile> apply)
        {
            MapBox bombWorld = World.world;
            int bombSeed = MapBox.current_world_seed_id;
            if (centerTile == null || !IsBombWorldCurrent(bombWorld, bombSeed)) yield break;
            Vector2Int center = centerTile.pos;
            int intRadius = Mathf.CeilToInt(radius);
            int inttilesPerFrame = 400;

            for (int r = 0; r <= intRadius; r++)
            {
                int tilesProcessed = 0;
                int minD2 = r > 0 ? (r * r - r + 1) : 0;
                int maxD2 = r * r + r;
                for (int x = -r; x <= r; x++)
                {
                    if (center.x + x < 0) continue;
                    int x2 = x * x;
                    int maxY2 = maxD2 - x2;
                    if (maxY2 < 0) continue;
                    int maxAbsY = Mathf.Min(r, (int)Mathf.Sqrt(maxY2));
                    int minY2 = minD2 - x2;
                    int minAbsY = minY2 <= 0 ? 0 : ((int)Mathf.Sqrt(minY2 - 1) + 1);
                    for (int y = -maxAbsY; y <= maxAbsY; y++)
                    {
                        if (minAbsY > 0 && y == -minAbsY + 1) { y = minAbsY - 1; continue; }

                        if (!IsBombWorldCurrent(bombWorld, bombSeed)) yield break;
                        WorldTile tile = bombWorld.GetTile(center.x + x, center.y + y);
                        if (tile != null)
                        {
                            apply(tile);
                            tilesProcessed++;
                        }

                        if (tilesProcessed >= inttilesPerFrame)
                        {
                            tilesProcessed = 0;
                            yield return null;
                            if (!IsBombWorldCurrent(bombWorld, bombSeed)) yield break;
                        }
                    }
                }
                yield return null;
                if (!IsBombWorldCurrent(bombWorld, bombSeed)) yield break;
            }
        }
    }
}
