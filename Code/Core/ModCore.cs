// Fixed by Oleg Kuvalda for WorldBox 0.51.2+
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public enum EraProgressMode
{
    Fast,
    Default,
    Slow,
    Realism
}

public enum BalanceMode
{
    Weak,
    VanillaFriendly,
    AssymetricalWarfare,
    OGModernBox,
    Carnage
}

public static class ModernBoxPrefs
{
    public static bool Updates { get; set; } = true;

    public static EraProgressMode EraMode { get; set; } = EraProgressMode.Default;
    public static BalanceMode Balance { get; set; } = BalanceMode.AssymetricalWarfare;

    public static float[] EraProgress => EraProgressTable[EraMode];
    public static float[] RenaissanceTime => RenaissanceTimeTable[EraMode];
    public static float[] HyperfutureTime => HyperfutureTimeTable[EraMode];

    private static readonly Dictionary<EraProgressMode, float[]> EraProgressTable =
        new Dictionary<EraProgressMode, float[]>
        {
            { EraProgressMode.Fast,     new float[] { 0, 20, 0, 150 } },
            { EraProgressMode.Default,  new float[] { 100, 120, 0, 700 } },
            { EraProgressMode.Slow,  new float[] { 250, 240, 0, 900 } },
            { EraProgressMode.Realism,  new float[] { 1000, 1200, 0, 2000 } },
        };

    private static readonly Dictionary<EraProgressMode, float[]> RenaissanceTimeTable =
        new Dictionary<EraProgressMode, float[]>
        {
            { EraProgressMode.Fast,     new float[] { 0, 15, 0, 120 } },
            { EraProgressMode.Default,  new float[] { 50, 80, 0, 300 } },
            { EraProgressMode.Slow,  new float[] { 150, 140, 0, 400 } },
            { EraProgressMode.Realism,  new float[] { 500, 700, 0, 1000 } },
        };

    private static readonly Dictionary<EraProgressMode, float[]> HyperfutureTimeTable =
        new Dictionary<EraProgressMode, float[]>
        {
            { EraProgressMode.Fast,     new float[] { 0, 50, 0, 190 } },
            { EraProgressMode.Default,  new float[] { 400, 520, 0, 1000 } },
            { EraProgressMode.Slow,  new float[] { 550, 740, 0, 1300 } },
            { EraProgressMode.Realism,  new float[] { 2000, 1800, 0, 2400 } },
        };

    public static void Save()
    {
        PlayerPrefs.SetInt("MB_Updates", Updates ? 1 : 0);
        PlayerPrefs.SetInt("MB_EraMode", (int)EraMode);
        PlayerPrefs.SetInt("MB_Balance", (int)Balance);
        PlayerPrefs.Save();
    }

    public static void Load()
    {
        Updates = PlayerPrefs.GetInt("MB_Updates", 1) == 1;
        EraMode = (EraProgressMode)PlayerPrefs.GetInt("MB_EraMode", (int)EraProgressMode.Default);
        Balance = (BalanceMode)PlayerPrefs.GetInt("MB_Balance", (int)BalanceMode.AssymetricalWarfare);

        ModernBoxLogger.Log($"ModernBoxPrefs: Updates = {Updates}");
        ModernBoxLogger.Log($"ModernBoxPrefs: EraMode = {EraMode}");
        ModernBoxLogger.Log($"ModernBoxPrefs: Balance = {Balance}");

        ModernBoxLogger.Log(
            $"EraProgress = [{string.Join(", ", EraProgress.Select(f => f.ToString()))}]"
        );
        ModernBoxLogger.Log(
            $"RenaissanceTime = [{string.Join(", ", RenaissanceTime.Select(f => f.ToString()))}]"
        );
    }

    public static ConstructionCost GetEraConstructionCost()
    {
        float[] v = EraProgress;
        return new ConstructionCost(
            Mathf.RoundToInt(v[0]),
            Mathf.RoundToInt(v[1]),
            Mathf.RoundToInt(v[2]),
            Mathf.RoundToInt(v[3])
        );
    }

    public static ConstructionCost GetRenaissanceConstructionCost()
    {
        float[] v = RenaissanceTime;
        return new ConstructionCost(
            Mathf.RoundToInt(v[0]),
            Mathf.RoundToInt(v[1]),
            Mathf.RoundToInt(v[2]),
            Mathf.RoundToInt(v[3])
        );
    }

    public static float ScaleBalance(float value)
    {
        switch (Balance)
        {
            case BalanceMode.Weak:
                return value * 0.15f;
            case BalanceMode.VanillaFriendly:
                return value * 0.5f;
            case BalanceMode.AssymetricalWarfare:
                return value * 0.65f;
            case BalanceMode.OGModernBox:
                return value * 1.5f;
            case BalanceMode.Carnage:
                return value * 3.5f;
            default:
                return value;
        }
    }
}

public static class ModernBoxLogger
{
    private static readonly string version = "5.01";
    private static readonly string logFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "MBOX_LOGS");
    private static readonly string currentLogPath = Path.Combine(logFolder, "modernbox.log");
    private static readonly string previousLogPath = Path.Combine(logFolder, "modernbox_prev.log");

    static ModernBoxLogger()
    {
        InitializeLogger();
    }

    private static void InitializeLogger()
    {
        try
        {
            Directory.CreateDirectory(logFolder);

            if (File.Exists(currentLogPath))
            {
                if (File.Exists(previousLogPath))
                    File.Delete(previousLogPath);

                File.Move(currentLogPath, previousLogPath);
            }

            using (StreamWriter writer = new StreamWriter(currentLogPath, false))
            {
                writer.WriteLine("===============================================");
                writer.WriteLine($"==============MODERNBOX {version}==================");
                writer.WriteLine("==============BY TUXXEGO========================");
                writer.WriteLine("===============================================");
                writer.WriteLine("BEGIN LOGGING:");
                writer.WriteLine("===============================================\n");
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[ModernBoxLogger] Failed to initialize logger: " + e);
        }
    }

    public static void Log(string message)
    {
        string finalMessage = $"[ModernBox] {message}";
        Debug.Log(finalMessage);
        AppendEntry(finalMessage);
    }

    public static void Warning(string message)
    {
        string finalMessage = $"[ModernBox] WARNING: {message}";
        Debug.LogWarning(finalMessage);
        AppendEntry(finalMessage);
    }

    public static void Error(string message)
    {
        string finalMessage = $"[ModernBox] ERROR: {message}";
        Debug.LogError(finalMessage);
        AppendEntry(finalMessage);
    }

    private static void AppendEntry(string message)
    {
        try
        {
            using (StreamWriter writer = new StreamWriter(currentLogPath, true))
            {
                writer.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}");
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[ModernBoxLogger] Failed to write to log file: " + e);
        }
    }
}

namespace ModernBox
{
    [Serializable]
    public class SavedSettings
    {
        public string settingVersion = "5.01";

        public Dictionary<string, bool> boolOptions = new Dictionary<string, bool>
        {
            {"namesOption", true},
            {"othernamesOption", true},
            {"MIRVOption", false},
            {"CyberwareOption", true},
            {"NukeOption", true}, // also unused now.
            {"StimsOption", false},
            {"Update_Checker", true},
            {"HeliOption", false}, // Goes unused. Not anymore
            {"AirshipOption", false}, // Goes unused.
            {"TankOption", false}, // Goes unused.
            {"MIRVBomberOption", false}, // Goes unused.
            {"HumveeOption", false}, // Goes unused.
            {"FighterJetOption", false}, // Goes unused.
            {"BoiOption", false}, // Goes unused.
            {"GunshipOption", false}, // Goes unused.
            {"RailgunOption", false}, // Goes unused
            {"SoldierOption", false}, // Goes unused
            {"STRONGMIRVOption", false},
            {"Debug_Log", true},
            {"PipeGunOption", true},
            {"MinimapFigures", true},
            {"newversion", true},
            {"Developer_Mode", false},
            {"IdeologiesOption", true},
            {"FactoriesOption", true},
            {"GunOption", true},
            {"DronesOption", true},
            {"ShakeOption", true},
            {"P9000Option", false},
            {"TerranOption", true},
            {"ChemOption", true},
            {"BallsOption", true},
            {"HyperfutureOption", true},
            {"MedievalOption", true},
            {"RenaissanceOption", true},
            {"ModernOption", true},
            {"DreadOption", true},
            {"TIEFighterOption", true},
            {"ATATOption", true},
            {"GoliathOption", true},
            {"MechagodzillaOption", true},
            {"EarthquakerOption", true},
            {"SpaceMarineOption", true},
            {"PersistenceOption", true},
            {"AutoSaveOption", true},
        };
    }

    [Serializable]
    public class InputOption
    {
        public bool active = true;
        public string value;
    }
}
