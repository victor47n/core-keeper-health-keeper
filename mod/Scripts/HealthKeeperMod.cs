using System.Collections.Generic;
using System.Globalization;
using PlayerState;
using Pug.UnityExtensions;
using PugMod;
using PugTilemap;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.NetCode;
using UnityEngine;
using HealthKeeperOptions;
using Object = UnityEngine.Object;

// Health Keeper 0.6 (prototype) - for Core Keeper 1.3.1.
// Health bars above creatures, drawn only on the client of the player who has the mod.
//
// How it works:
// - Script-only: no AssetBundle or prefab. Bars are plain sprites built at runtime from a 1x1
//   white texture, so the game compiles the mod and no Unity SDK build is needed. They keep Unity's
//   default sprite material (Sprites-Default, unlit): copying a lit game material made them invisible.
// - Every frame the client ECS world is queried for entities with HealthCD. Each one that is drawn
//   on screen has a graphical object (EntityMonoBehaviour), found through
//   Manager.memory.TryGetEntityMono. The bar is parented to that object, so it moves with the
//   creature's sprite exactly (interpolation, render origin and camera all included).
// - Offsets, the hidden/immune rules and the per-creature corrections come from Enemy Health Bars
//   by moorowl (MIT, https://github.com/moorowl/HealthBars), which attaches its bars to the same
//   graphical objects through a prefab.
// - A "recent damage" segment shows how much the last hits took, then shrinks to the new value.
//
// Nothing here changes game state: if anything fails, the bars are hidden and the game goes on.

public class HealthKeeperMod : IMod
{
    // Also the config folder name: <game config>/mods/HealthKeeper/.
    public const string MOD_NAME = "HealthKeeper";
    public const string MOD_VERSION = "0.12";

    private World _registeredClientWorld;

    public void EarlyInit()
    {
        Debug.Log($"[{MOD_NAME}] Loading v{MOD_VERSION}");
        API.Client.OnWorldCreated += RegisterClientSystem;
        API.Client.OnWorldDestroyed += ForgetClientWorld;
    }

    public void Init()
    {
        HealthKeeperConfig.Reload();
        Debug.Log($"[{MOD_NAME}] Loaded v{MOD_VERSION} ({HealthKeeperConfig.Describe()})");
        ModOptionsMenu.Register("Health Keeper", "Health Keeper", new[]
        {
            Toggle("creatures", "Creatures", "Criaturas"),
            Toggle("otherPlayers", "Other players", "Outros jogadores"),
            Toggle("ownHealth", "Your health", "Sua vida"),
            Toggle("ownMana", "Your mana", "Sua mana"),
            Toggle("oreBoulders", "Ore boulder health", "Vida do minério"),
            Toggle("oreBoulderLootProgress", "Ore drop progress", "Progresso do minério"),
            Toggle("shields", "Crystal snail shell", "Casca do caramujo"),
            Toggle("showAtFullHealth", "Show at full health", "Mostrar com vida cheia"),
            Toggle("displayOverObjects", "Draw over walls", "Desenhar sobre paredes"),
            ModMenuOption.Choice("Extra height", "Altura extra",
                new[] { -0.5f, -0.25f, 0f, 0.25f, 0.5f, 0.75f, 1f }, "{0} tiles", "{0} blocos",
                () => HealthKeeperConfig.ExtraHeight, v => Set("extraHeight", v)),
        });
        RegisterClientSystem();
    }

    public void Shutdown()
    {
        API.Client.OnWorldCreated -= RegisterClientSystem;
        API.Client.OnWorldDestroyed -= ForgetClientWorld;
        _registeredClientWorld = null;
    }

    private void RegisterClientSystem()
    {
        World world;
        try
        {
            world = API.Client.World;
        }
        catch (System.Exception)
        {
            return; // ECS manager not ready yet; OnWorldCreated will call us again.
        }
        // Only the client world draws: a host also has a server world with every loaded creature.
        if (world == null || !world.IsCreated || !world.IsClient() || world == _registeredClientWorld)
        {
            return;
        }
        if (world.GetExistingSystemManaged<HealthKeeperSystem>() == null)
        {
            HealthKeeperSystem system = world.GetOrCreateSystemManaged<HealthKeeperSystem>();
            API.Client.AddMainThreadSystem(system);
        }
        _registeredClientWorld = world;
        Debug.Log($"[{MOD_NAME}] Health bars active on the client world.");
    }

    private void ForgetClientWorld()
    {
        _registeredClientWorld = null;
    }

    public void ModObjectLoaded(Object obj)
    {
    }

    public void Update()
    {
        ModOptionsMenu.Update();
    }

    // Menu options write the setting's config file, then apply it right away.
    private static ModMenuOption Toggle(string key, string english, string portuguese)
    {
        return ModMenuOption.Toggle(english, portuguese,
            () => HealthKeeperConfig.Entry<bool>(key) is IConfigEntry<bool> entry && entry.Value,
            value => Set(key, value));
    }

    private static void Set<T>(string key, T value)
    {
        IConfigEntry<T> entry = HealthKeeperConfig.Entry<T>(key);
        if (entry != null)
        {
            entry.Value = value;
            HealthKeeperConfig.Reload();
        }
    }
}

// One file per setting: <game config>/mods/HealthKeeper/cfg-<setting>.json; edit its "value".
// The files are re-read every few seconds, so changes apply without restarting the game.
// (One file per setting because the game's config API serializes "value" with JsonUtility, which
// cannot write or read a mod-defined class there: a single cfg-settings.json was silently ignored.)
public class HealthKeeperSettings
{
    // Show bars on enemies, critters, merchants and cattle.
    public bool creatures = true;
    // Show bars on other players (never on yourself).
    public bool otherPlayers = true;
    // Also show a bar when health is full.
    public bool showAtFullHealth = false;
    // Seconds a bar stays after the last change; 0 keeps it while the creature is hurt.
    public float hideAfterSeconds = 0f;
    // Draw the bar over walls and other objects (true), or behind them like other sprites (false).
    public bool displayOverObjects = true;
    // Bar size in tiles.
    public float width = 1.0f;
    public float height = 0.125f;
    // Extra height above the default position, in tiles (negative moves it down).
    public float extraHeight = 0f;
    // Colors as hex (#RRGGBB or #RRGGBBAA).
    public string healthColor = "#D93A3A";
    public string damageColor = "#F2E6C9";
    public string immuneColor = "#8C8C8C";
    public string backgroundColor = "#1A1414CC";
    // Other players: same bar as creatures, colored by how much health is left.
    // Like creatures, it only shows while they are hurt unless this is on.
    public bool playerShowAtFullHealth = false;
    public string playerColor = "#5BC24A";     // above 70%
    public string playerMidColor = "#E8C33A";  // 40% to 70%
    public string playerLowColor = "#D93A3A";  // below 40%
    // Ore boulders: health bar while being mined, plus a thin bar below it that fills up
    // until the boulder drops its next piece of ore.
    public bool oreBoulders = true;
    public bool oreBoulderLootProgress = true;
    public string lootProgressColor = "#2E9BE6";
    // Crystal snails: thin bar under their health for the shell that has to break first.
    public bool shields = true;
    public string shieldColor = "#E6CF00";
    // Your own character: health bar (off by default, the game already shows it) and a mana bar
    // while you hold something that uses mana.
    public bool ownHealth = false;
    public bool ownMana = true;
    public string manaColor = "#3A7BE6";
    // Writes a status line to Player.log every few seconds (test builds: on by default).
    public bool debugLogging = true;
}

public static class HealthKeeperConfig
{
    private const string Section = "cfg";
    // Registered entries by key, for the in-game menu.
    private static readonly Dictionary<string, object> Entries = new Dictionary<string, object>();

    public static IConfigEntry<T> Entry<T>(string key)
    {
        return Entries.TryGetValue(key, out object entry) ? entry as IConfigEntry<T> : null;
    }
    private static IConfigEntry<bool> _creatures, _otherPlayers, _showAtFullHealth, _displayOverObjects, _debugLogging, _playerShowAtFullHealth;
    private static IConfigEntry<string> _playerColor, _playerMidColor, _playerLowColor, _lootProgressColor;
    private static IConfigEntry<bool> _oreBoulders, _oreBoulderLootProgress, _shields, _ownHealth, _ownMana;
    private static IConfigEntry<string> _shieldColor, _manaColor;
    private static IConfigEntry<float> _hideAfterSeconds, _width, _height, _extraHeight;
    private static IConfigEntry<string> _healthColor, _damageColor, _immuneColor, _backgroundColor;

    public static bool Creatures { get; private set; } = true;
    public static bool OtherPlayers { get; private set; } = true;
    public static bool ShowAtFullHealth { get; private set; }
    public static float HideAfterSeconds { get; private set; }
    public static bool DisplayOverObjects { get; private set; } = true;
    public static float Width { get; private set; } = 1f;
    public static float Height { get; private set; } = 0.125f;
    public static float ExtraHeight { get; private set; }
    public static Color HealthColor { get; private set; } = new Color(0.85f, 0.23f, 0.23f, 1f);
    public static Color DamageColor { get; private set; } = new Color(0.95f, 0.9f, 0.79f, 1f);
    public static Color ImmuneColor { get; private set; } = new Color(0.55f, 0.55f, 0.55f, 1f);
    public static Color BackgroundColor { get; private set; } = new Color(0.1f, 0.08f, 0.08f, 0.8f);
    public static bool DebugLogging { get; private set; } = true;
    public static bool PlayerShowAtFullHealth { get; private set; }
    public static Color PlayerColor { get; private set; } = new Color(0.36f, 0.76f, 0.29f, 1f);
    public static Color PlayerMidColor { get; private set; } = new Color(0.91f, 0.76f, 0.23f, 1f);
    public static Color PlayerLowColor { get; private set; } = new Color(0.85f, 0.23f, 0.23f, 1f);
    public static bool OreBoulders { get; private set; } = true;
    public static bool OreBoulderLootProgress { get; private set; } = true;
    public static Color LootProgressColor { get; private set; } = new Color(0.18f, 0.61f, 0.9f, 1f);
    public static bool Shields { get; private set; } = true;
    public static Color ShieldColor { get; private set; } = new Color(0.9f, 0.81f, 0f, 1f);
    public static bool OwnHealth { get; private set; }
    public static bool OwnMana { get; private set; } = true;
    public static Color ManaColor { get; private set; } = new Color(0.23f, 0.48f, 0.9f, 1f);

    public static void Reload()
    {
        HealthKeeperSettings d = new HealthKeeperSettings();
        HealthKeeperSettings s = new HealthKeeperSettings
        {
            creatures = Read(ref _creatures, "creatures", d.creatures, "Show bars on enemies, critters, merchants and cattle."),
            otherPlayers = Read(ref _otherPlayers, "otherPlayers", d.otherPlayers, "Show bars on other players (never on yourself)."),
            showAtFullHealth = Read(ref _showAtFullHealth, "showAtFullHealth", d.showAtFullHealth, "Also show a bar at full health."),
            hideAfterSeconds = Read(ref _hideAfterSeconds, "hideAfterSeconds", d.hideAfterSeconds, "Hide a bar this long after the last change (0 = never)."),
            displayOverObjects = Read(ref _displayOverObjects, "displayOverObjects", d.displayOverObjects, "Draw bars over walls and objects."),
            width = Read(ref _width, "width", d.width, "Bar width in tiles."),
            height = Read(ref _height, "height", d.height, "Bar height in tiles."),
            extraHeight = Read(ref _extraHeight, "extraHeight", d.extraHeight, "Extra height above the default position, in tiles."),
            healthColor = Read(ref _healthColor, "healthColor", d.healthColor, "Hex color (#RRGGBB or #RRGGBBAA)."),
            damageColor = Read(ref _damageColor, "damageColor", d.damageColor, "Hex color of the recent damage segment."),
            immuneColor = Read(ref _immuneColor, "immuneColor", d.immuneColor, "Hex color while immune."),
            backgroundColor = Read(ref _backgroundColor, "backgroundColor", d.backgroundColor, "Hex color of the bar background."),
            playerShowAtFullHealth = Read(ref _playerShowAtFullHealth, "playerShowAtFullHealth", d.playerShowAtFullHealth, "Keep other players' bars visible at full health."),
            playerColor = Read(ref _playerColor, "playerColor", d.playerColor, "Hex color of other players' health above 70%."),
            playerMidColor = Read(ref _playerMidColor, "playerMidColor", d.playerMidColor, "Hex color of other players' health from 40% to 70%."),
            playerLowColor = Read(ref _playerLowColor, "playerLowColor", d.playerLowColor, "Hex color of other players' health below 40%."),
            oreBoulders = Read(ref _oreBoulders, "oreBoulders", d.oreBoulders, "Show a health bar on ore boulders while they are being mined."),
            oreBoulderLootProgress = Read(ref _oreBoulderLootProgress, "oreBoulderLootProgress", d.oreBoulderLootProgress, "Thin bar under an ore boulder's health: progress to its next ore drop."),
            lootProgressColor = Read(ref _lootProgressColor, "lootProgressColor", d.lootProgressColor, "Hex color of the ore drop progress bar."),
            shields = Read(ref _shields, "shields", d.shields, "Thin bar under a crystal snail's health for its shell."),
            shieldColor = Read(ref _shieldColor, "shieldColor", d.shieldColor, "Hex color of the shell bar."),
            ownHealth = Read(ref _ownHealth, "ownHealth", d.ownHealth, "Show a health bar over your own character too."),
            ownMana = Read(ref _ownMana, "ownMana", d.ownMana, "Show your mana over your character while holding something that uses mana."),
            manaColor = Read(ref _manaColor, "manaColor", d.manaColor, "Hex color of the mana bar."),
            debugLogging = Read(ref _debugLogging, "debugLogging", d.debugLogging, "Status line in Player.log every few seconds."),
        };
        Apply(s);
    }

    private static T Read<T>(ref IConfigEntry<T> entry, string key, T defaultValue, string description)
    {
        try
        {
            if (entry == null)
            {
                entry = API.Config.Register(HealthKeeperMod.MOD_NAME, Section, description, key, defaultValue);
                Entries[key] = entry;
            }
            return entry.Value;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[{HealthKeeperMod.MOD_NAME}] Could not read cfg-{key}.json, using the default: {e.Message}");
            return defaultValue;
        }
    }

    private static void Apply(HealthKeeperSettings s)
    {
        HealthKeeperSettings d = new HealthKeeperSettings();
        Creatures = s.creatures;
        OtherPlayers = s.otherPlayers;
        ShowAtFullHealth = s.showAtFullHealth;
        HideAfterSeconds = Clamp(s.hideAfterSeconds, 0f, 600f, d.hideAfterSeconds);
        DisplayOverObjects = s.displayOverObjects;
        Width = Clamp(s.width, 0.2f, 5f, d.width);
        Height = Clamp(s.height, 0.02f, 1f, d.height);
        ExtraHeight = Clamp(s.extraHeight, -3f, 5f, d.extraHeight);
        HealthColor = ParseColor(s.healthColor, d.healthColor);
        DamageColor = ParseColor(s.damageColor, d.damageColor);
        ImmuneColor = ParseColor(s.immuneColor, d.immuneColor);
        BackgroundColor = ParseColor(s.backgroundColor, d.backgroundColor);
        DebugLogging = s.debugLogging;
        PlayerShowAtFullHealth = s.playerShowAtFullHealth;
        PlayerColor = ParseColor(s.playerColor, d.playerColor);
        PlayerMidColor = ParseColor(s.playerMidColor, d.playerMidColor);
        PlayerLowColor = ParseColor(s.playerLowColor, d.playerLowColor);
        OreBoulders = s.oreBoulders;
        OreBoulderLootProgress = s.oreBoulderLootProgress;
        LootProgressColor = ParseColor(s.lootProgressColor, d.lootProgressColor);
        Shields = s.shields;
        ShieldColor = ParseColor(s.shieldColor, d.shieldColor);
        OwnHealth = s.ownHealth;
        OwnMana = s.ownMana;
        ManaColor = ParseColor(s.manaColor, d.manaColor);
    }

    private static float Clamp(float value, float min, float max, float fallback)
    {
        return float.IsNaN(value) || float.IsInfinity(value) ? fallback : math.clamp(value, min, max);
    }

    private static Color ParseColor(string value, string fallback)
    {
        if (!string.IsNullOrEmpty(value) && UnityEngine.ColorUtility.TryParseHtmlString(value.Trim(), out Color color))
        {
            return color;
        }
        UnityEngine.ColorUtility.TryParseHtmlString(fallback, out Color defaultColor);
        return defaultColor;
    }

    public static string Describe()
    {
        return string.Format(CultureInfo.InvariantCulture,
            "creatures={0} otherPlayers={1} showAtFullHealth={2} hideAfterSeconds={3} displayOverObjects={4} debugLogging={5}",
            Creatures, OtherPlayers, ShowAtFullHealth, HideAfterSeconds, DisplayOverObjects, DebugLogging);
    }
}

// Runs in the client world. Keeps one pooled bar per hurt creature, parented to its graphical object.
public class HealthKeeperSystem : SystemBase
{
    private const double ConfigRefreshInterval = 5.0;
    // The "recent damage" segment waits this long after a hit, then shrinks at this speed (fraction/s).
    private const float DamageHoldSeconds = 0.4f;
    private const float DamageShrinkSpeed = 1.5f;
    // A creature hidden in a bush or a wall only loses its bar after this long (avoids flicker).
    private const float HideDelay = 0.1f;
    // Stop for good only after this many errors in a row (a single bad frame while a world loads is normal).
    private const int MaxConsecutiveErrors = 10;
    // Height of the bar above the creature's feet, along the camera's "up" (tiles on screen).
    // The local offsets below only push the bar toward the camera (so it draws over objects);
    // in Enemy Health Bars the height came from its prefab, which this mod does not use.
    private const float BarLift = 1.15f;
    private const double DebugInterval = 5.0;

    // Local offsets from Enemy Health Bars (ResourceBarContainer): over objects / behind objects.
    private static readonly Vector3 OffsetDisplayOver = new Vector3(0f, 1.625f, -2.4375f);
    private static readonly Vector3 OffsetDisplayBehind = new Vector3(0f, 0.1f, -1.6875f);

    // Per-creature corrections from Enemy Health Bars (ResourceBarAssignmentConverter).
    private static readonly Dictionary<ObjectID, Vector3> CreatureOffsets = new Dictionary<ObjectID, Vector3>
    {
        { ObjectID.CrystalBigSnail, new Vector3(0f, 0f, -0.75f) },
        { ObjectID.SmallTentacle, new Vector3(0f, 0f, -0.275f) },
        { ObjectID.MoldTentacle, new Vector3(0f, 0f, -0.45f) },
        { ObjectID.Wingling, new Vector3(1f / 16f, 0f, 0.45f) },
        { ObjectID.LavaButterfly, new Vector3(0f, 0f, 0.45f) },
        { ObjectID.Larva, new Vector3(0f, 0f, -0.3f) },
        { ObjectID.VoidLarva, new Vector3(0f, 0f, -0.3f) },
        { ObjectID.OrbitalTurret, new Vector3(0f, 0f, 0.1f) },
        { ObjectID.CavelingMerchant, new Vector3(-0.15f, 0f, 0f) },
        { ObjectID.CrystalMerchant, new Vector3(0f, 0f, 2f / 16f) },
        { ObjectID.CrabEnemy, new Vector3(0f, 0f, 3f / 16f) },
        { ObjectID.RobotPatroller, new Vector3(0f, 0f, 3f / 16f) },
        { ObjectID.AFPestElectric, new Vector3(0f, 0f, -6f / 16f) },
        { ObjectID.SnarePlant, new Vector3(0f, 0f, -4f / 16f) },
        { ObjectID.CicadaNymph, new Vector3(0f, 0f, -4f / 16f) },
        { ObjectID.BatMinion, new Vector3(0f, 0f, 3f / 16f) },
        { ObjectID.PickaxeMinion, new Vector3(0f, 0f, -2f / 16f) },
    };

    private class Bar
    {
        public GameObject Root;
        public SpriteRenderer Background;
        public SpriteRenderer Damage;
        public SpriteRenderer Fill;
        public SpriteRenderer SubBackground; // thin second bar: ore drop progress, shell or mana
        public SpriteRenderer Sub;
        public EntityMonoBehaviour Mono;  // graphical object the bar is parented to
        public float Shown;               // health fraction currently drawn
        public float DamageShown;         // trailing "recent damage" fraction
        public int LastHealth = -1;
        public float LastChange;
        public float HiddenFor;
        public int SeenFrame;
        public bool Logged;
    }

    private EntityQuery _healthQuery;
    private EntityQuery _localPlayerQuery;
    private readonly Dictionary<Entity, Bar> _bars = new Dictionary<Entity, Bar>();
    private readonly Stack<Bar> _pool = new Stack<Bar>();
    private readonly List<Entity> _stale = new List<Entity>();
    private readonly Dictionary<ObjectID, bool> _isCreature = new Dictionary<ObjectID, bool>();
    // Learned from the graphical object the first time an entity of that kind is drawn.
    private readonly Dictionary<ObjectID, bool> _isBoulder = new Dictionary<ObjectID, bool>();
    private const int TrackNone = 0, TrackPlayer = 1, TrackCreature = 2, TrackBoulder = 3, TrackMaybeBoulder = 4, TrackSelf = 5;
    private Transform _container;
    private Sprite _pixel;
    private double _nextConfigRefresh;
    private int _frame;
    private bool _failed;
    private int _consecutiveErrors;

    // Diagnostics for the status line.
    private double _nextDebug;
    private int _statHealth;
    private int _statTracked;
    private int _statWithMono;
    private int _statVisible;
    // Counted over the whole debug interval, not only on the sampled frame.
    private int _accCreated;
    private int _accFramesVisible;
    private int _accFull;
    private int _accHiddenUI;
    private readonly int[] _accHiddenBy = new int[6]; // index = HiddenReason
    private int _detailLogsLeft = 6;
    private const int HiddenNone = 0, HiddenFlag = 1, HiddenXScaler = 2, HiddenDead = 3, HiddenWall = 4, HiddenBush = 5;

    protected override void OnCreate()
    {
        base.OnCreate();
        _healthQuery = GetEntityQuery(new EntityQueryDesc
        {
            All = new[]
            {
                ComponentType.ReadOnly<HealthCD>(),
                ComponentType.ReadOnly<ObjectDataCD>(),
            },
            None = new[]
            {
                ComponentType.ReadOnly<BossCD>(),
                ComponentType.ReadOnly<EntityDestroyedCD>(),
            },
        });
        _localPlayerQuery = GetEntityQuery(
            ComponentType.ReadOnly<PlayerGhost>(),
            ComponentType.ReadOnly<GhostOwnerIsLocal>());
    }

    protected override void OnUpdate()
    {
        if (_failed || !World.IsClient())
        {
            return;
        }
        try
        {
            Draw();
            _consecutiveErrors = 0;
        }
        catch (System.Exception e)
        {
            // Never break the game over a visual: hide everything, and give up only if it keeps failing.
            _consecutiveErrors++;
            SafeHideAll();
            if (_consecutiveErrors == 1)
            {
                Debug.LogWarning($"[{HealthKeeperMod.MOD_NAME}] Health bars error (will retry): {e}");
            }
            if (_consecutiveErrors >= MaxConsecutiveErrors)
            {
                _failed = true;
                Debug.LogWarning($"[{HealthKeeperMod.MOD_NAME}] Health bars stopped after {MaxConsecutiveErrors} errors in a row.");
            }
        }
    }

    protected override void OnDestroy()
    {
        SafeHideAll();
        if (_container != null)
        {
            Object.Destroy(_container.gameObject);
        }
        _bars.Clear();
        _pool.Clear();
        base.OnDestroy();
    }

    private void Draw()
    {
        double now = World.Time.ElapsedTime;
        if (now >= _nextConfigRefresh)
        {
            _nextConfigRefresh = now + ConfigRefreshInterval;
            HealthKeeperConfig.Reload();
        }

        // Manager.camera / Manager.memory read Manager.main, which does not exist yet on the main menu.
        Camera camera = Manager.main != null && Manager.camera != null ? Manager.camera.gameCamera : null;
        MemoryManager memory = Manager.main != null ? Manager.memory : null;
        if (camera == null || memory == null || _localPlayerQuery.CalculateEntityCount() != 1)
        {
            HideAll();
            return;
        }
        Entity localPlayer = _localPlayerQuery.GetSingletonEntity();
        bool hideUI = (Manager.prefs != null && Manager.prefs.hideInGameUI)
            || (Manager.main.player != null && Manager.main.player.guestMode);

        EnsureResources();
        _frame++;
        float time = UnityEngine.Time.time;
        float deltaTime = UnityEngine.Time.deltaTime;
        Quaternion facing = camera.transform.rotation;
        _statHealth = 0;
        _statTracked = 0;
        _statWithMono = 0;
        _statVisible = 0;

        using (NativeArray<Entity> entities = _healthQuery.ToEntityArray(Allocator.Temp))
        {
            foreach (Entity entity in entities)
            {
                _statHealth++;
                ObjectID objectId = default;
                int kind = entity == localPlayer
                    ? (HealthKeeperConfig.OwnHealth || HealthKeeperConfig.OwnMana ? TrackSelf : TrackNone)
                    : TrackKindOf(entity, out objectId);
                if (kind == TrackNone)
                {
                    continue;
                }
                _statTracked++;
                // Only entities the game is drawing right now have a graphical object.
                if (!memory.TryGetEntityMono(entity, out EntityMonoBehaviour mono) || mono == null
                    || !mono.entityExist || mono.entity != entity)
                {
                    continue;
                }
                if (kind == TrackMaybeBoulder)
                {
                    bool boulder = mono is OreBoulder;
                    _isBoulder[objectId] = boulder;
                    if (!boulder)
                    {
                        continue;
                    }
                    kind = TrackBoulder;
                }
                // PvP: no bars on players of another team.
                if (kind == TrackPlayer && mono is PlayerController other && other.pvpMode
                    && Manager.main.player != null && !other.IsPlayersOfSamePvPTeam(Manager.main.player))
                {
                    continue;
                }
                _statWithMono++;

                HealthCD health = EntityManager.GetComponentData<HealthCD>(entity);
                // The mono's values include max-health bonuses from conditions.
                int current = mono.GetCurrentHealth(in health);
                int max = math.max(1, mono.GetMaxHealth());
                if (max <= 1)
                {
                    continue;
                }
                // Cocoons sit at 1 health until they hatch.
                if (current == 1 && EntityManager.HasComponent<HatchWhenPlayerNearbyStateCD>(entity))
                {
                    current = 0;
                }
                if (current <= 0)
                {
                    continue;
                }
                float fraction = math.saturate(current / (float)max);
                bool full = current >= max;
                bool isPlayer = kind == TrackPlayer || kind == TrackSelf;
                bool showFull = isPlayer ? HealthKeeperConfig.PlayerShowAtFullHealth : HealthKeeperConfig.ShowAtFullHealth;
                bool wantMain = kind == TrackSelf ? HealthKeeperConfig.OwnHealth
                    : kind == TrackBoulder ? HealthKeeperConfig.OreBoulders
                    : true;
                // Thin second bar: ore drop progress, a crystal snail's shell, or your own mana.
                float sub = -1f;
                Color subColor = default;
                if (kind == TrackBoulder && HealthKeeperConfig.OreBoulderLootProgress)
                {
                    // Ore boulders have millions of health (12,960,480) that barely moves: the progress
                    // to the next ore drop is what changes while drilling.
                    sub = LootProgressOf(entity, health);
                    subColor = HealthKeeperConfig.LootProgressColor;
                }
                else if (kind == TrackCreature && HealthKeeperConfig.Shields && mono is CrystalBigSnail)
                {
                    sub = ShieldOf(entity, health);
                    subColor = HealthKeeperConfig.ShieldColor;
                }
                else if (kind == TrackSelf && HealthKeeperConfig.OwnMana)
                {
                    sub = ManaOf(entity, mono);
                    subColor = HealthKeeperConfig.ManaColor;
                }
                // Mana shows on its own while not full; ore progress shows on its own while the boulder
                // is being mined (with the health bar on top when both are on); the shell only under health.
                bool subAlone = (kind == TrackSelf && sub >= 0f && sub < 1f)
                    || (kind == TrackBoulder && sub >= 0f && !full);
                bool needBar = (wantMain && (!full || showFull)) || subAlone;

                _bars.TryGetValue(entity, out Bar bar);
                if (bar != null && bar.Root == null)
                {
                    // Our object was destroyed together with a graphical object it was parented to.
                    _bars.Remove(entity);
                    bar = null;
                }
                if (bar == null)
                {
                    if (!needBar)
                    {
                        continue; // no bar until it gets hurt
                    }
                    bar = Rent();
                    _accCreated++;
                    bar.Logged = false;
                    bar.Shown = fraction;
                    bar.DamageShown = fraction;
                    bar.LastHealth = current;
                    bar.LastChange = time;
                    _bars[entity] = bar;
                }
                Attach(bar, mono);

                if (current != bar.LastHealth)
                {
                    if (current < bar.LastHealth)
                    {
                        bar.DamageShown = math.max(bar.DamageShown, bar.Shown);
                    }
                    bar.LastHealth = current;
                    bar.LastChange = time;
                }
                bar.Shown = fraction;
                if (bar.DamageShown < fraction || time - bar.LastChange > DamageHoldSeconds)
                {
                    bar.DamageShown = math.max(fraction, bar.DamageShown - DamageShrinkSpeed * deltaTime);
                }
                bool solid = kind == TrackBoulder; // drills throw dust over boulders

                int hiddenReason = HiddenReasonOf(entity, mono);
                bool hiddenNow = hiddenReason != HiddenNone;
                _accHiddenBy[hiddenReason]++;
                if (full)
                {
                    _accFull++;
                }
                if (hideUI)
                {
                    _accHiddenUI++;
                }
                bar.HiddenFor = hiddenNow ? bar.HiddenFor + deltaTime : 0f;
                bool hiddenByTime = !isPlayer && HealthKeeperConfig.HideAfterSeconds > 0f
                    && time - bar.LastChange > HealthKeeperConfig.HideAfterSeconds;
                bool shown = !hideUI && bar.HiddenFor <= HideDelay;
                bool mainVisible = shown && wantMain && (!full || showFull) && !hiddenByTime;
                if (kind == TrackCreature && (sub <= 0f || sub >= 1f))
                {
                    sub = -1f; // shell intact or already broken
                }
                if (!mainVisible && !subAlone)
                {
                    sub = -1f;
                }
                bool visible = mainVisible || (shown && subAlone);
                bar.SeenFrame = _frame;
                if (visible)
                {
                    _statVisible++;
                    _accFramesVisible++;
                }
                Layout(bar, entity, mono, facing, visible, mainVisible, isPlayer, solid, sub, subColor);
                if (visible && !bar.Logged && HealthKeeperConfig.DebugLogging && _detailLogsLeft > 0)
                {
                    bar.Logged = true;
                    _detailLogsLeft--;
                    LogBarDetail(bar, mono, camera, current, max);
                }
            }
        }

        // Entities that died, despawned or stopped being drawn give their bar back to the pool.
        _stale.Clear();
        foreach (KeyValuePair<Entity, Bar> pair in _bars)
        {
            if (pair.Value.SeenFrame != _frame)
            {
                _stale.Add(pair.Key);
            }
        }
        foreach (Entity entity in _stale)
        {
            Return(_bars[entity]);
            _bars.Remove(entity);
        }

        if (HealthKeeperConfig.DebugLogging && now >= _nextDebug)
        {
            _nextDebug = now + DebugInterval;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[{0}] status ({1}): withHealth={2} tracked={3} drawnByGame={4} barsVisible={5} bars={6} pooled={7} {8} | last {9}s: created={10} visibleFrames={11} fullFrames={12} uiHiddenFrames={13} hiddenFrames flag={14} xscaler={15} dead={16} wall={17} bush={18}",
                HealthKeeperMod.MOD_NAME, World.Name, _statHealth, _statTracked, _statWithMono, _statVisible,
                _bars.Count, _pool.Count, "material=Sprites-Default", DebugInterval, _accCreated, _accFramesVisible, _accFull,
                _accHiddenUI, _accHiddenBy[HiddenFlag], _accHiddenBy[HiddenXScaler], _accHiddenBy[HiddenDead],
                _accHiddenBy[HiddenWall], _accHiddenBy[HiddenBush]));
            _accCreated = 0;
            _accFramesVisible = 0;
            _accFull = 0;
            _accHiddenUI = 0;
            System.Array.Clear(_accHiddenBy, 0, _accHiddenBy.Length);
        }
    }

    // Players, creatures (plus Azeos' stone, as in Enemy Health Bars) and ore boulders.
    // Ore boulders are only recognised by their graphical object: until one has been seen,
    // an unknown kind of object comes back as TrackMaybeBoulder.
    private int TrackKindOf(Entity entity, out ObjectID id)
    {
        id = EntityManager.GetComponentData<ObjectDataCD>(entity).objectID;
        if (EntityManager.HasComponent<PlayerGhost>(entity))
        {
            return HealthKeeperConfig.OtherPlayers ? TrackPlayer : TrackNone;
        }
        if (!_isCreature.TryGetValue(id, out bool creature))
        {
            ObjectInfo info = PugDatabase.GetObjectInfo(id, 0);
            creature = id == ObjectID.BirdBossStone || (info != null && info.objectType == ObjectType.Creature);
            _isCreature[id] = creature;
        }
        if (creature)
        {
            return HealthKeeperConfig.Creatures ? TrackCreature : TrackNone;
        }
        if (!HealthKeeperConfig.OreBoulders && !HealthKeeperConfig.OreBoulderLootProgress)
        {
            return TrackNone;
        }
        if (_isBoulder.TryGetValue(id, out bool boulder))
        {
            return boulder ? TrackBoulder : TrackNone;
        }
        return TrackMaybeBoulder;
    }

    // One line per bar (first few only): where the bar ended up compared to the creature and camera.
    private void LogBarDetail(Bar bar, EntityMonoBehaviour mono, Camera camera, int current, int max)
    {
        Transform root = bar.Root.transform;
        Vector3 screen = camera.WorldToViewportPoint(root.position);
        Debug.Log(string.Format(CultureInfo.InvariantCulture,
            "[{0}] bar detail: mono={1} hp={2}/{3} barPos={4} monoPos={5} local={6} lossyScale={7} viewport={8} activeInHierarchy={9} layer={10} fillEnabled={11} fillScale={12} material={13} camPos={14} camRot={15}",
            HealthKeeperMod.MOD_NAME, mono.name, current, max, root.position, mono.transform.position, root.localPosition,
            root.lossyScale, screen, bar.Root.activeInHierarchy, bar.Root.layer, bar.Fill.enabled,
            bar.Fill.transform.lossyScale, bar.Fill.sharedMaterial != null ? bar.Fill.sharedMaterial.name : "null",
            camera.transform.position, camera.transform.eulerAngles));
    }

    // Same rules as Enemy Health Bars: hidden graphics, dead players, creatures in a bush or a wall.
    private int HiddenReasonOf(Entity entity, EntityMonoBehaviour mono)
    {
        if (mono.isHidden)
        {
            return HiddenFlag;
        }
        if (mono.XScaler != null && !mono.XScaler.gameObject.activeSelf)
        {
            return HiddenXScaler;
        }
        if (EntityManager.HasComponent<PlayerStateCD>(entity)
            && PlayerController.IsDyingOrDead(EntityManager.GetComponentData<PlayerStateCD>(entity)))
        {
            return HiddenDead;
        }
        if (mono is WormSegment || mono is OreBoulder)
        {
            bool inWall = Manager.multiMap != null
                && Manager.multiMap.GetTileLayerLookup().HasTile(mono.WorldPosition.RoundToInt2(), TileType.wall);
            return inWall ? HiddenWall : HiddenNone;
        }
        if (EntityManager.HasComponent<StateInfoCD>(entity)
            && EntityManager.GetComponentData<StateInfoCD>(entity).IsCurrentState(StateID.Bush))
        {
            return HiddenBush;
        }
        return HiddenNone;
    }

    private bool IsImmune(Entity entity)
    {
        return EntityManager.HasComponent<ImmuneToDamageCD>(entity)
            && EntityManager.GetComponentData<ImmuneToDamageCD>(entity).Value == ImmuneToDamageState.Immune;
    }

    // Parents the bar to the creature's graphical object. Graphical objects are pooled by the game:
    // a bar always follows the object currently drawing its entity.
    private void Attach(Bar bar, EntityMonoBehaviour mono)
    {
        if (bar.Mono == mono && bar.Root.transform.parent == mono.transform)
        {
            return;
        }
        bar.Mono = mono;
        bar.Root.transform.SetParent(mono.transform, false);
    }

    private void Layout(Bar bar, Entity entity, EntityMonoBehaviour mono, Quaternion facing, bool visible, bool mainVisible,
        bool isPlayer, bool solid, float sub, Color subColor)
    {
        if (bar.Root.activeSelf != visible)
        {
            bar.Root.SetActive(visible);
        }
        if (!visible)
        {
            return;
        }

        Transform root = bar.Root.transform;
        ObjectID id = EntityManager.GetComponentData<ObjectDataCD>(entity).objectID;
        bool over = HealthKeeperConfig.DisplayOverObjects || mono is WormSegment || mono is OreBoulder;
        Vector3 offset = GetBottom(entity, mono) + GetBaseOffset(id, mono) + (over ? OffsetDisplayOver : OffsetDisplayBehind);
        root.localPosition = offset;
        root.rotation = facing;
        // Lift along the camera's up so the bar sits above the head on screen (camera is tilted 45°).
        root.position += facing * Vector3.up * (BarLift + HealthKeeperConfig.ExtraHeight);
        // Cancel the graphical object's own scale so the bar size is in tiles.
        Vector3 parentScale = root.parent != null ? root.parent.lossyScale : Vector3.one;
        root.localScale = new Vector3(SafeInverse(parentScale.x), SafeInverse(parentScale.y), SafeInverse(parentScale.z));

        float width = HealthKeeperConfig.Width;
        float height = HealthKeeperConfig.Height;
        float border = height * 0.25f;
        float inner = width - border * 2f;
        float innerHeight = height - border * 2f;

        bar.Background.enabled = mainVisible;
        Color background = HealthKeeperConfig.BackgroundColor;
        if (solid)
        {
            background.a = 1f; // no see-through background where dust flies over the bar
        }
        bar.Background.color = background;
        bar.Background.transform.localScale = new Vector3(width, height, 1f);
        bar.Background.transform.localPosition = Vector3.zero;

        Color fill = IsImmune(entity) ? HealthKeeperConfig.ImmuneColor
            : isPlayer ? PlayerColorFor(bar.Shown) : HealthKeeperConfig.HealthColor;
        SetSegment(bar.Damage, inner, innerHeight, mainVisible ? bar.DamageShown : 0f, HealthKeeperConfig.DamageColor, -0.001f);
        SetSegment(bar.Fill, inner, innerHeight, mainVisible ? bar.Shown : 0f, fill, -0.002f);

        // Thin strip right under the health bar (or in its place when only the strip is shown).
        bool showSub = sub >= 0f;
        bar.SubBackground.enabled = showSub;
        bar.Sub.enabled = showSub;
        if (showSub)
        {
            float subHeight = math.max(innerHeight * 0.75f, 0.03f);
            float subOuter = subHeight + border * 2f;
            float y = mainVisible ? -(height * 0.5f + subOuter * 0.5f) : 0f;
            bar.SubBackground.color = background;
            bar.SubBackground.transform.localScale = new Vector3(width, subOuter, 1f);
            bar.SubBackground.transform.localPosition = new Vector3(0f, y, 0f);
            SetSegment(bar.Sub, inner, subHeight, sub, subColor, -0.002f);
            bar.Sub.transform.localPosition += new Vector3(0f, y, 0f);
        }
    }

    // Crystal snails: the shell takes the health above healthThreshold (Enemy Health Bars' TryGetNormalizedShield).
    private float ShieldOf(Entity entity, HealthCD health)
    {
        if (!EntityManager.HasComponent<EnemyActAsDestructibleCD>(entity))
        {
            return -1f;
        }
        float threshold = EntityManager.GetComponentData<EnemyActAsDestructibleCD>(entity).healthThreshold;
        int broken = (int)(threshold * health.maxHealth);
        int shell = health.maxHealth - broken;
        return shell > 0 ? math.saturate((health.health - broken) / (float)shell) : -1f;
    }

    // Your mana, only while holding something that uses it.
    private float ManaOf(Entity entity, EntityMonoBehaviour mono)
    {
        if (!(mono is PlayerController player) || !EntityManager.HasComponent<ManaCD>(entity))
        {
            return -1f;
        }
        if (!PugDatabase.HasComponent<ConsumesManaCD>(player.GetHeldObject().objectID))
        {
            return -1f;
        }
        ManaCD mana = EntityManager.GetComponentData<ManaCD>(entity);
        return mana.maxMana > 0 ? math.saturate(mana.mana / (float)mana.maxMana) : -1f;
    }

    // Ore boulders drop a piece of ore every damageToDealToDropLoot points of damage (as in Enemy Health Bars).
    private float LootProgressOf(Entity entity, HealthCD health)
    {
        if (!EntityManager.HasComponent<DropsLootWhenDamagedCD>(entity))
        {
            return -1f;
        }
        float step = EntityManager.GetComponentData<DropsLootWhenDamagedCD>(entity).damageToDealToDropLoot;
        if (step <= 0f)
        {
            return -1f;
        }
        return math.saturate(1f - (health.health % step) / step);
    }

    // Other players: green above 70%, yellow from 40% to 70%, red below 40%.
    private static Color PlayerColorFor(float fraction)
    {
        if (fraction > 0.7f)
        {
            return HealthKeeperConfig.PlayerColor;
        }
        return fraction >= 0.4f ? HealthKeeperConfig.PlayerMidColor : HealthKeeperConfig.PlayerLowColor;
    }

    // Bottom of the sprite, relative to the graphical object (Enemy Health Bars' EntityMonoUtils.GetBottom).
    private static Vector3 GetBottom(Entity entity, EntityMonoBehaviour mono)
    {
        Vector3 bottom = Vector3.up * 0.5f;
        ObjectInfo objectInfo = mono.objectInfo;
        if (objectInfo == null || objectInfo.centerIsAtEntityPosition)
        {
            return bottom;
        }
        EntityUtility.GetPrefabSizeAndOffset(entity, objectInfo, out var size, out var prefabOffset);
        var span = size - prefabOffset;
        if (span.x > 1)
        {
            bottom.x += (span.x - 1) / 2f;
        }
        return bottom;
    }

    private static Vector3 GetBaseOffset(ObjectID id, EntityMonoBehaviour mono)
    {
        if (CreatureOffsets.TryGetValue(id, out Vector3 offset))
        {
            return offset;
        }
        if (mono is WormSegment)
        {
            return new Vector3(0f, 0f, -0.5f);
        }
        if (mono is BombScarab)
        {
            return new Vector3(0f, 0f, 0.1f);
        }
        if (mono is OreBoulder)
        {
            return new Vector3(0f, 0f, 10f / 16f);
        }
        return Vector3.zero;
    }

    private static float SafeInverse(float value)
    {
        return math.abs(value) > 0.0001f ? 1f / value : 1f;
    }

    // Segments grow from the left edge of the bar.
    private static void SetSegment(SpriteRenderer segment, float inner, float innerHeight, float fraction, Color color, float depth)
    {
        float segmentWidth = math.max(0f, inner * fraction);
        segment.enabled = segmentWidth > 0.001f;
        segment.color = color;
        segment.transform.localScale = new Vector3(segmentWidth, innerHeight, 1f);
        segment.transform.localPosition = new Vector3(-inner * 0.5f + segmentWidth * 0.5f, 0f, depth);
    }

    private void EnsureResources()
    {
        if (_container == null)
        {
            GameObject container = new GameObject("HealthKeeperBars");
            Object.DontDestroyOnLoad(container);
            container.SetActive(true);
            _container = container.transform;
        }
        if (_pixel == null)
        {
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.filterMode = FilterMode.Point;
            texture.Apply();
            // 1 pixel per unit: a scale of (w, h) draws a w x h tile rectangle.
            _pixel = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }
    }

    private Bar Rent()
    {
        while (_pool.Count > 0)
        {
            Bar pooled = _pool.Pop();
            if (pooled.Root != null)
            {
                return pooled;
            }
        }
        Bar bar = new Bar();
        bar.Root = new GameObject("HealthKeeperBar");
        bar.Root.transform.SetParent(_container, false);
        bar.Background = CreateRenderer(bar.Root.transform, "Background", 32700);
        bar.Damage = CreateRenderer(bar.Root.transform, "Damage", 32701);
        bar.Fill = CreateRenderer(bar.Root.transform, "Fill", 32702);
        bar.SubBackground = CreateRenderer(bar.Root.transform, "SubBackground", 32700);
        bar.Sub = CreateRenderer(bar.Root.transform, "Sub", 32702);
        return bar;
    }

    private int _topSortingLayer = int.MinValue;

    private int TopSortingLayer()
    {
        if (_topSortingLayer == int.MinValue)
        {
            SortingLayer[] layers = SortingLayer.layers;
            SortingLayer top = layers[layers.Length - 1];
            _topSortingLayer = top.id;
            Debug.Log($"[{HealthKeeperMod.MOD_NAME}] bars use sorting layer '{top.name}' ({layers.Length} layers).");
        }
        return _topSortingLayer;
    }

    private SpriteRenderer CreateRenderer(Transform parent, string name, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = _pixel;
        // Topmost sorting layer, so dust and other particles never cover the bar.
        renderer.sortingLayerID = TopSortingLayer();
        renderer.sortingOrder = order;
        return renderer;
    }

    // Detaches the bar from the graphical object (which the game may reuse for another entity).
    private void Return(Bar bar)
    {
        if (bar.Root == null)
        {
            return; // destroyed with the graphical object it was parented to
        }
        bar.Root.SetActive(false);
        bar.Root.transform.SetParent(_container, false);
        bar.Mono = null;
        bar.LastHealth = -1;
        bar.HiddenFor = 0f;
        _pool.Push(bar);
    }

    private void SafeHideAll()
    {
        try
        {
            HideAll();
        }
        catch (System.Exception)
        {
            _bars.Clear();
        }
    }

    private void HideAll()
    {
        foreach (Bar bar in _bars.Values)
        {
            Return(bar);
        }
        _bars.Clear();
    }
}
