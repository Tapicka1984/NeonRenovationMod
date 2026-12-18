using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ANToolkit;
using ANToolkit.Controllers;
using UnityEngine;

namespace NeonRenovationMod
{
    internal static class FlatBuilder
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private struct Lamp { public Component Light; public float Intensity; }

        private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private static readonly List<Lamp> lamps = new List<Lamp>();
        private static readonly Type lightType = Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
        private static Component ambient;
        private static float ambientIntensity;

        public static void Build(Flat flat, GameObject root, Material material)
        {
            int fallback = SortingLayer.NameToID("Default");
            int floorLayer = Layer("AboveBackground", fallback);
            int overlayLayer = Layer("OverDefault", fallback);
            PlayerController player = Game.Player;
            Renderer playerRenderer = player != null ? player.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r is MeshRenderer) : null;
            int objectLayer = playerRenderer != null ? playerRenderer.sortingLayerID : fallback;

            var sprites = new Dictionary<string, Sprite>();
            var missing = new HashSet<string>();
            AutoDoors.Clear();
            foreach (FlatObject o in flat.Objects)
            {
                Sprite sprite = GetSprite(flat, o, sprites);
                if (sprite == null) { missing.Add(o.Sprite); continue; }

                var go = new GameObject(o.Name);
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(o.X, o.Y, 0f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, o.Rot);
                go.transform.localScale = new Vector3(o.ScaleX, o.ScaleY, 1f);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                if (material != null) renderer.sharedMaterial = material;
                renderer.flipX = o.FlipX;
                renderer.flipY = o.FlipY;
                renderer.color = new Color(o.R, o.G, o.B, o.A);
                switch (o.Kind)
                {
                    case "floor":
                        renderer.sortingLayerID = floorLayer;
                        renderer.sortingOrder = o.Order;
                        break;
                    case "overlay":
                        renderer.sortingLayerID = overlayLayer;
                        renderer.sortingOrder = o.Order;
                        break;
                    default:
                        renderer.sortingLayerID = objectLayer;
                        renderer.sortingOrder = -(int)(o.SortY * 100f - o.SortOffset);
                        break;
                }
                if (o.Name.Contains("AutoDoor")) AutoDoors.Add(renderer);
            }

            foreach (FlatBox c in flat.Colliders)
            {
                var go = new GameObject(c.Name);
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3(c.X, c.Y, 0f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, c.Rot);
                go.AddComponent<BoxCollider>().size = new Vector3(c.W, c.H, 4f);
            }

            foreach (string name in missing) ModLog.Write("Missing sprite: " + name);
            ModLog.Write($"Built {flat.Id}: {flat.Objects.Count} objects, {missing.Count} sprites missing, {flat.Colliders.Count} walls.");
        }

        private static int Layer(string name, int fallback)
        {
            int id = SortingLayer.NameToID(name);
            return SortingLayer.IsValid(id) ? id : fallback;
        }

        private static Sprite GetSprite(Flat flat, FlatObject o, Dictionary<string, Sprite> cache)
        {
            string key = $"{o.Sprite}|{o.PivotX}|{o.PivotY}|{o.Ppu}";
            if (cache.TryGetValue(key, out Sprite sprite)) return sprite;
            Texture2D texture = GetTexture(Path.Combine(flat.Folder, o.Sprite)) ?? GetTexture(Path.Combine(FlatLibrary.SpriteFolder, o.Sprite));
            if (texture != null)
                sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(o.PivotX, o.PivotY),
                    o.Ppu > 0 ? o.Ppu : 100f, 0, SpriteMeshType.FullRect);
            cache[key] = sprite;
            return sprite;
        }

        public static Texture2D GetTexture(string path)
        {
            path = path.Replace('/', Path.DirectorySeparatorChar);
            if (textures.TryGetValue(path, out Texture2D texture) && texture != null) return texture;
            if (!File.Exists(path)) return null;
            texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path), true)) return null;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.hideFlags = HideFlags.DontUnloadUnusedAsset;
            textures[path] = texture;
            return texture;
        }

        public static List<Component> FindGlobalLights(IEnumerable<GameObject> roots)
        {
            var found = new List<Component>();
            PropertyInfo kind = lightType?.GetProperty("lightType");
            if (kind == null) return found;
            foreach (GameObject root in roots)
                foreach (Component c in root.GetComponentsInChildren(lightType, true))
                    if (kind.GetValue(c)?.ToString() == "Global") found.Add(c);
            return found;
        }

        public static void SetupLights(Flat flat, GameObject root, List<Component> hostLights)
        {
            lamps.Clear();
            ambient = null;
            ambientIntensity = flat.AmbientIntensity;
            if (lightType == null) { UseUnlit(root); return; }
            try
            {
                ambient = hostLights.FirstOrDefault();
                if (ambient != null)
                {
                    ambient.transform.SetParent(root.transform, true);
                    ambient.gameObject.SetActive(true);
                }
                else ambient = CreateLight(root, "Ambient", Vector3.zero, "Global");
                Set(ambient, "m_Color", "color", new Color(flat.AmbientR, flat.AmbientG, flat.AmbientB));

                foreach (FlatLight l in flat.Lights)
                {
                    Component c = CreateLight(root, l.Name, new Vector3(l.X, l.Y, 0f), "Point", light =>
                    {
                        Set(light, "m_PointLightOuterRadius", "pointLightOuterRadius", Mathf.Max(0.1f, l.Radius));
                        Set(light, "m_PointLightInnerRadius", "pointLightInnerRadius", Mathf.Clamp(l.Inner, 0f, l.Radius));
                        Set(light, "m_FalloffIntensity", "falloffIntensity", Mathf.Clamp01(l.Falloff));
                        Set(light, "m_Color", "color", new Color(l.R, l.G, l.B));
                    });
                    lamps.Add(new Lamp { Light = c, Intensity = l.Intensity });
                }
                ApplyBrightness();
            }
            catch (Exception e)
            {
                ModLog.Write("Lights: " + (e.InnerException ?? e));
                UseUnlit(root);
            }
        }

        public static void ApplyBrightness()
        {
            if (ambient != null) Set(ambient, "m_Intensity", "intensity", ambientIntensity * Plugin.Brightness.Value);
            foreach (Lamp lamp in lamps)
                if (lamp.Light != null) Set(lamp.Light, "m_Intensity", "intensity", lamp.Intensity * Plugin.LampBrightness.Value);
        }

        private static Component CreateLight(GameObject root, string name, Vector3 position, string kind, Action<Component> setup = null)
        {
            var go = new GameObject("Light " + name);
            go.SetActive(false);
            go.transform.SetParent(root.transform, false);
            go.transform.position = position;
            Component light = go.AddComponent(lightType);
            FieldInfo type = lightType.GetField("m_LightType", Any);
            type?.SetValue(light, Enum.Parse(type.FieldType, kind));
            lightType.GetField("m_ApplyToSortingLayers", Any)?.SetValue(light, SortingLayer.layers.Select(l => l.id).ToArray());
            setup?.Invoke(light);
            go.SetActive(true);
            return light;
        }

        private static void Set(Component c, string field, string property, object value)
        {
            FieldInfo f = c.GetType().GetField(field, Any);
            if (f != null && f.FieldType.IsInstanceOfType(value)) { f.SetValue(c, value); return; }
            PropertyInfo p = c.GetType().GetProperty(property);
            if (p != null && p.CanWrite) p.SetValue(c, value);
        }

        private static void UseUnlit(GameObject root)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (shader == null) return;
            var material = new Material(shader);
            foreach (SpriteRenderer r in root.GetComponentsInChildren<SpriteRenderer>(true)) r.sharedMaterial = material;
        }
    }
}
