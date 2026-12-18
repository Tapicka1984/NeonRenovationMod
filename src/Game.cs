using System;
using System.Collections;
using ANToolkit;
using ANToolkit.Cam;
using ANToolkit.Controllers;
using ANToolkit.Level;
using Asuna.CharManagement;
using Asuna.Dialogues;
using UnityEngine;

namespace NeonRenovationMod
{
    internal static class Game
    {
        public static PlayerController Player => Entity.GetPlayer<PlayerController>();

        public static bool InCutscene => InitCutsceneBehaviour.IsInCutscene || !NN_GameplayCutscene.GameplayRestraint;

        public static bool Free =>
            !LevelTransition.isLoading && !DialogueManager.IsInDialogue && !InCutscene && Player != null;

        public static void Notify(string text)
        {
            try { ImportantNotification.Create(text); }
            catch (Exception e) { ModLog.Write("Notification: " + e.Message); }
        }

        public static void Place(Vector3 position)
        {
            PlayerController player = Player;
            if (player == null) return;
            CharacterController body = player.GetComponent<CharacterController>();
            bool wasOn = body != null && body.enabled;
            if (wasOn) body.enabled = false;
            player.transform.position = position;
            if (wasOn) body.enabled = true;
            FollowUnit camera = FollowUnit.Instance;
            if (camera != null && camera.AttachedTo == player.transform)
            {
                camera.transform.position = new Vector3(position.x, position.y, camera.transform.position.z);
                camera.didSnap = false;
                camera.ShouldSnap = true;
            }
        }

        public static IEnumerator PlaceWhenLoaded(Vector3 position)
        {
            while (Player == null) yield return null;
            Place(position);
            while (LevelTransition.isLoading)
            {
                PlayerController player = Player;
                if (player != null && ((Vector2)(player.transform.position - position)).sqrMagnitude > 0.04f) Place(position);
                yield return null;
            }
        }

        public static GameObject CreateInteractable(string name, Vector3 position, Vector3 size, InteractionType type, Action<Interactable> onInteract)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.position = position;

            Interactable template = UnityEngine.Object.FindObjectOfType<Interactable>();
            if (template != null) go.layer = template.gameObject.layer;

            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;

            var interactable = go.AddComponent<Interactable>();
            interactable.TypeOfInteraction = type;
            interactable.ShowFeelerIcon = true;
            interactable.MaxDistance = 2.5f;
            interactable.LookAtInteracter = false;
            interactable.Interacted.AddListener(() =>
            {
                try { onInteract(interactable); }
                catch (Exception e)
                {
                    ModLog.Write($"{name}: {e}");
                    interactable.InteractionFinished();
                }
            });
            go.SetActive(true);
            return go;
        }
    }
}
