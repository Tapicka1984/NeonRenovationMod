using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonRenovationMod
{
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "cz.tappy.neonrenovation";
        public const string Name = "Neon Renovation Mod";
        public const string Version = "0.2.0";

        internal static ManualLogSource Log;
        internal static string Folder => System.IO.Path.GetDirectoryName(typeof(Plugin).Assembly.Location);

        internal static ConfigEntry<float> Hours;
        internal static ConfigEntry<bool> SaveAfterPurchase;
        internal static ConfigEntry<bool> ShowWorkers;
        internal static ConfigEntry<string> FloorScene;
        internal static ConfigEntry<string> HostScene;
        internal static ConfigEntry<float> Brightness;
        internal static ConfigEntry<float> LampBrightness;
        internal static ConfigEntry<float> ZoomMin;
        internal static ConfigEntry<float> ZoomMax;
        internal static ConfigEntry<bool> DebugKeys;

        private void Awake()
        {
            Log = Logger;

            Hours = Config.Bind("Renovation", "Hours", 4f,
                "How long a renovation takes, in hours of real time. The time also runs while the game is closed.");
            SaveAfterPurchase = Config.Bind("Renovation", "SaveAfterPurchase", true,
                "Make an autosave right after a flat is bought.");
            ShowWorkers = Config.Bind("Renovation", "ShowWorkers", true,
                "Show the workers in front of the door during a renovation.");

            Brightness = Config.Bind("Flat", "Brightness", 1f,
                "Brightness multiplier of the new home. In the flat: Ctrl + numpad +/- or Ctrl + PageUp/PageDown.");
            LampBrightness = Config.Bind("Flat", "LampBrightness", 1f,
                "Lamp brightness multiplier. In the flat: Ctrl + Shift + numpad +/- or Ctrl + Shift + PageUp/PageDown.");
            ZoomMin = Config.Bind("Flat", "CameraZoomMin", 4.5f,
                "Closest camera zoom in the new home (game default 2).");
            ZoomMax = Config.Bind("Flat", "CameraZoomMax", 11f,
                "Farthest camera zoom in the new home (game default 5).");

            FloorScene = Config.Bind("Scenes", "ZoeysFloor", "NC_Z2_Residential_NeonRise_Floor_2",
                "Scene with Zoey's flat, her door and her mailbox.");
            HostScene = Config.Bind("Scenes", "HostScene", "NC_Z2_Residential_HighTide_Floor2",
                "Game scene the new home is built in.");

            DebugKeys = Config.Bind("Debug", "EnableDebugKeys", false,
                "Ctrl+F6 = finish the renovation now, Ctrl+F7 = open the catalogue, " +
                "Ctrl+Shift+F6 = log position, Ctrl+Shift+F7 = reset the mod in this save.");

            new Harmony(Guid).PatchAll();
            FlatLibrary.Load();
            ModSave.Init();
            SceneManager.sceneLoaded += OnSceneLoaded;

            var runner = new GameObject("NeonRenovationMod_Runner");
            runner.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(runner);
            runner.AddComponent<ModRunner>();

            ModLog.Write($"{Name} {Version} loaded.");
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ModLog.Write("Scene loaded: " + scene.name);
            HomeScene.OnSceneLoaded(scene);
            ZoeysFloor.OnSceneLoaded(scene);
        }
    }
}
