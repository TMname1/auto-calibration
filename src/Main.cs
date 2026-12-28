using System.Reflection;
using HarmonyLib;
using UnityModManagerNet;
using UnityEngine;

namespace DeathCalibrationMod
{
    /// <summary>
    /// Mod 入口。由 UnityModManager 通过 Info.json 的 EntryMethod 调用。
    /// </summary>
    public static class Main
    {
        public static UnityModManager.ModEntry Mod { get; private set; }
        public static Harmony Harmony { get; private set; }
        public static Settings Settings { get; private set; } = null!;

        private static GameObject guiHost;

        public static bool Load(UnityModManager.ModEntry modEntry)
        {
            Mod = modEntry;
            Settings = UnityModManager.ModSettings.Load<Settings>(modEntry);

            modEntry.OnToggle = OnToggle;
            modEntry.OnGUI = Settings.OnGUI;
            modEntry.OnSaveGUI = Settings.OnSaveGUI;

            Harmony = new Harmony(modEntry.Info.Id);
            modEntry.Logger.Log("Death Calibration Mod loaded.");
            return true;
        }

        private static bool OnToggle(UnityModManager.ModEntry modEntry, bool value)
        {
            if (value)
            {
                try
                {
                    Harmony.PatchAll(Assembly.GetExecutingAssembly());
                }
                catch (System.Exception e)
                {
                    modEntry.Logger.Log("PatchAll failed: " + e);
                    return false;
                }

                if (guiHost == null)
                {
                    guiHost = new GameObject("DeathCalibrationModGui");
                    Object.DontDestroyOnLoad(guiHost);
                    guiHost.AddComponent<GuiManager>();
                }

                modEntry.Logger.Log("Enabled.");
            }
            else
            {
                Harmony.UnpatchAll(modEntry.Info.Id);
                if (guiHost != null)
                {
                    Object.Destroy(guiHost);
                    guiHost = null!;
                }
                TimingTracker.Reset();
                modEntry.Logger.Log("Disabled.");
            }

            return true;
        }
    }
}
