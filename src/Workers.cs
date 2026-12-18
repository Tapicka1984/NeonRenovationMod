using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ANToolkit.Controllers;
using Asuna.CharManagement;
using Asuna.Items;
using UnityEngine;

namespace NeonRenovationMod
{
    internal static class Workers
    {
        private static readonly string[] names = { "Char_FatGuy_Construction_Worker_1", "Char_FatGuy_Construction_Worker_2" };
        private static readonly string[] clothes = { "Apl_FatGuy Construction Helmet", "Apl_FatGuy Construction top", "Apl_FatGuy Construction bottom" };
        private static readonly Vector3[] places = { new Vector3(0.75f, -7.65f, 0f), new Vector3(1.75f, -8.35f, 0f) };

        private static readonly List<GameObject> spawned = new List<GameObject>();
        private static CharacterHandler foreman;
        private static float nextBark;

        public static void Forget()
        {
            spawned.Clear();
            foreman = null;
            nextBark = 0f;
        }

        public static void Spawn()
        {
            if (!Plugin.ShowWorkers.Value || spawned.Count > 0) return;
            for (int i = 0; i < names.Length; i++)
            {
                try { SpawnWorker(i); }
                catch (Exception e) { ModLog.Write($"{names[i]}: {e}"); }
            }
            AddProp("sign.png", new Vector3(-1.72f, -7.05f, 0f), 0.95f);
            AddProp("cone.png", new Vector3(0.12f, -7.1f, 0f), 0.62f);
            AddProp("cone.png", new Vector3(2.55f, -8.55f, 0f), 0.62f);
        }

        private static void SpawnWorker(int index)
        {
            Character character = Character.GetBaseByObjectName(names[index]);
            CharacterHandler handler = character != null ? CharacterHandler.Create(character, shouldClone: true) : null;
            if (handler == null)
            {
                ModLog.Write($"{names[index]} is not in this version of the game.");
                return;
            }
            GameObject go = handler.gameObject;
            go.name = "NeonRenovation_Worker" + index;
            StandStill(go);
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
            {
                if (c is CharacterController) c.enabled = false;
                else c.isTrigger = true;
            }
            Transform detection = go.transform.Find("DetectionHandler");
            if (detection != null) detection.gameObject.SetActive(false);
            go.transform.position = places[index];
            go.transform.eulerAngles = Vector3.zero;
            spawned.Add(go);
            if (index == 0) foreman = handler;

            foreach (string name in clothes)
            {
                if (handler.Character.EquippedItems.GetAll<Equipment>().Any(e => e.name.Replace("(Clone)", "") == name)) continue;
                var item = Item.Create(name) as Equipment;
                if (item != null) handler.Character.EquipItem(item);
            }

            GameObject talk = Game.CreateInteractable("NeonRenovation_Talk" + index, places[index] + new Vector3(0f, 0.5f, 0f), new Vector3(1f, 1.6f, 1f), InteractionType.Talk,
                it => Story.Play(Texts.WorkerTalk(index, Renovation.Clock(Renovation.Remaining)), Texts.WorkerName, null, null, it.InteractionFinished));
            spawned.Add(talk);
            ModRunner.Run(Settle(handler, places[index], MoveDirection.Left));
        }

        private static void StandStill(GameObject go)
        {
            foreach (Behaviour b in go.GetComponents<Behaviour>())
                if (b != null && b.GetType().Name == "FollowerEntity") b.enabled = false;
        }

        private static IEnumerator Settle(CharacterHandler handler, Vector3 place, MoveDirection direction)
        {
            for (int i = 0; i < 4; i++)
            {
                yield return null;
                if (handler == null) yield break;
                StandStill(handler.gameObject);
                handler.transform.position = place;
            }
            CharController controller = handler.GetComponent<CharController>();
            if (controller == null) yield break;
            controller.StartFacing = direction;
            controller.FacingDirection = direction;
        }

        private static void AddProp(string file, Vector3 position, float height)
        {
            Texture2D texture = FlatBuilder.GetTexture(Path.Combine(Plugin.Folder, "art", file));
            if (texture == null) return;
            SpriteRenderer sample = UnityEngine.Object.FindObjectsOfType<SpriteRenderer>()
                .FirstOrDefault(r => r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name.Contains("Sprite-Lit"));
            MeshRenderer player = Game.Player != null ? Game.Player.GetComponentInChildren<MeshRenderer>() : null;

            var go = new GameObject("NeonRenovation_" + Path.GetFileNameWithoutExtension(file));
            go.transform.position = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.05f), texture.height / height);
            if (sample != null) renderer.sharedMaterial = sample.sharedMaterial;
            if (player != null) renderer.sortingLayerID = player.sortingLayerID;
            renderer.sortingOrder = -(int)(position.y * 100f);
            spawned.Add(go);
        }

        public static void Tick()
        {
            if (foreman == null || !Renovation.InProgress || Time.time < nextBark || !Game.Free || Catalogue.IsOpen) return;
            if (Vector2.Distance(Game.Player.transform.position, foreman.transform.position) > 3.5f) return;
            nextBark = Time.time + 90f;
            foreman.Bark(Texts.WorkerBark(Renovation.Clock(Renovation.Remaining)));
        }

        public static void Leave()
        {
            if (spawned.Count == 0) return;
            if (foreman != null) foreman.Bark(Texts.WorkerDone);
            List<GameObject> leaving = spawned.ToList();
            Forget();
            ModRunner.Later(4f, () =>
            {
                foreach (GameObject go in leaving) if (go != null) UnityEngine.Object.Destroy(go);
            });
        }
    }
}
