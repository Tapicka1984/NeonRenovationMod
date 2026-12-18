using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ANToolkit;
using ANToolkit.Cam;
using ANToolkit.Controllers;
using ANToolkit.Level;
using ANToolkit.Save;
using ANToolkit.Utility;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonRenovationMod
{
    internal static class HomeScene
    {
        public enum Return { None, Door, Catalogue }

        private static Flat preview;
        private static Return returning;
        private static bool built;

        public static bool InPreview => preview != null;
        public static bool Active => InPreview || ModSave.Current.InHome;

        public static void Reset()
        {
            preview = null;
            returning = Return.None;
            PreviewBar.Hide();
        }

        public static void EnterHome(Flat flat)
        {
            if (!CanBuild(flat)) return;
            preview = null;
            ModSave.Current.Flat = flat.Id;
            ModSave.Current.InHome = true;
            PermaSingleton<LevelTransition>.Instance.ToLevel(Plugin.HostScene.Value);
        }

        public static void EnterPreview(Flat flat)
        {
            if (!CanBuild(flat)) return;
            ModSave.Current.InHome = false;
            preview = flat;
            PermaSingleton<LevelTransition>.Instance.ToLevel(Plugin.HostScene.Value);
        }

        public static void Leave()
        {
            if (LevelTransition.isLoading) return;
            returning = InPreview ? Return.Catalogue : Return.Door;
            PreviewBar.Hide();
            PermaSingleton<LevelTransition>.Instance.ToLevel(Plugin.FloorScene.Value);
        }

        private static bool CanBuild(Flat flat)
        {
            if (LevelTransition.isLoading) return false;
            if (flat != null && FlatLibrary.SpritesReady) return true;
            Story.Thought(flat == null ? Texts.FlatMissing : Texts.SpritesMissing);
            return false;
        }

        public static void OnSceneLoaded(Scene scene)
        {
            built = false;
            AutoDoors.Clear();
            PreviewBar.Hide();
            if (scene.name == Plugin.HostScene.Value && Active)
            {
                Flat flat = preview ?? Renovation.Home;
                if (flat != null && FlatLibrary.SpritesReady)
                {
                    ModRunner.Run(Build(scene, flat));
                    return;
                }
                ModLog.Write("The flat of this save cannot be built, going back to Zoey's floor.");
                returning = Return.Door;
                ModRunner.Run(GoBack());
                return;
            }

            Flat lastPreview = preview;
            Return kind = returning;
            preview = null;
            returning = Return.None;
            ModSave.Current.InHome = false;
            if (scene.name != Plugin.FloorScene.Value || kind == Return.None) return;
            ModRunner.Run(Game.PlaceWhenLoaded(kind == Return.Door ? ZoeysFloor.InFrontOfDoor : ZoeysFloor.InFrontOfMailbox));
            if (kind == Return.Catalogue) Catalogue.Open(lastPreview);
        }

        private static IEnumerator GoBack()
        {
            while (LevelTransition.isLoading) yield return null;
            PermaSingleton<LevelTransition>.Instance.ToLevel(Plugin.FloorScene.Value);
        }

        private static IEnumerator Build(Scene scene, Flat flat)
        {
            bool show = InPreview;
            FlatMarker spawn = flat.Markers.First(m => m.Kind == "Spawn");
            var start = new Vector3(spawn.X, spawn.Y, 0f);
            Game.Place(start);
            yield return null;

            GameObject[] roots = scene.GetRootGameObjects();
            List<SpriteRenderer> renderers = roots.SelectMany(r => r.GetComponentsInChildren<SpriteRenderer>(true)).ToList();
            Material material = renderers.Select(r => r.sharedMaterial).FirstOrDefault(m => m != null && m.shader != null && m.shader.name.Contains("Sprite-Lit"))
                ?? renderers.Select(r => r.sharedMaterial).FirstOrDefault(m => m != null);
            List<Component> lights = FlatBuilder.FindGlobalLights(roots);
            foreach (GameObject root in roots)
                if (root.GetComponentInChildren<PlayerController>(true) == null && root.GetComponentInChildren<Camera>(true) == null)
                    root.SetActive(false);

            var home = new GameObject("NeonRenovation_" + flat.Id);
            SceneManager.MoveGameObjectToScene(home, scene);
            FlatBuilder.Build(flat, home, material);
            FlatBuilder.SetupLights(flat, home, lights);
            foreach (FlatMarker m in flat.Markers) Hook(home, m, show);

            FollowUnit camera = FollowUnit.Instance;
            if (camera != null) camera.ClampPosition = false;
            HomeCamera.Apply();
            built = true;
            if (show) SaveManager.CanSave.Add("NeonRenovation_Preview");

            yield return Game.PlaceWhenLoaded(start);
            if (show) PreviewBar.Show(flat);
            else Game.Notify(Texts.Welcome(flat.Name));
        }

        private static void Hook(GameObject home, FlatMarker m, bool show)
        {
            var position = new Vector3(m.X, m.Y, 0f);
            var size = new Vector3(Mathf.Max(0.5f, m.W), Mathf.Max(0.5f, m.H), 1f);
            GameObject go = null;
            switch (m.Kind)
            {
                case "Exit":
                    go = Game.CreateInteractable("NeonRenovation_Exit", position, size, InteractionType.Door, it => { it.InteractionFinished(); Leave(); });
                    break;
                case "Bed":
                    if (!show) go = Game.CreateInteractable("NeonRenovation_Bed", position, size, InteractionType.Generic, it => HomeServices.Sleep(it.InteractionFinished));
                    break;
                case "Shower":
                    if (!show) go = Game.CreateInteractable("NeonRenovation_Shower", position, size, InteractionType.Generic, it => HomeServices.Shower(it.InteractionFinished));
                    break;
            }
            if (go != null) go.transform.SetParent(home.transform, true);
        }

        public static void Tick()
        {
            if (!built) return;
            AutoDoors.Tick();
            HomeCamera.BrightnessKeys();
            PreviewBar.Tick();
        }

        [HarmonyPatch(typeof(DisplayLevelName), "Display")]
        private static class HideHostName
        {
            private static bool Prefix() => !Active;
        }
    }
}
