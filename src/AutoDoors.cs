using System;
using System.Collections.Generic;
using ANToolkit;
using ANToolkit.Controllers;
using UnityEngine;

namespace NeonRenovationMod
{
    internal static class AutoDoors
    {
        private class Part { public SpriteRenderer sr; public Vector3 pos, scale; public float alpha; public char dir; public string leaf; }
        private class Door { public readonly List<Part> parts = new List<Part>(); public readonly Dictionary<string, float> edge = new Dictionary<string, float>(); public Bounds zone; public bool ready; public float open; }

        private static readonly Dictionary<string, Door> doors = new Dictionary<string, Door>();
        private const float Reach = 1.5f;
        private const float Speed = 2.8f;

        public static void Clear() => doors.Clear();

        public static void Add(SpriteRenderer sr)
        {
            string name = sr.gameObject.name;
            int i = name.IndexOf("AutoDoor", StringComparison.Ordinal);
            string rest = i >= 0 ? name.Substring(i + 8) : "";
            char dir = rest.Length > 0 && "LRUD".IndexOf(rest[0]) >= 0 && rest.Length > 1 && rest[1] == '#' ? rest[0] : 'F';
            string id, leaf;
            if (dir == 'F') { id = name; leaf = name; }
            else
            {
                string[] seg = rest.Split('#');
                id = seg.Length > 1 ? seg[1] : name;
                leaf = seg[0] + "#" + id;
            }
            if (!doors.TryGetValue(id, out Door d)) doors[id] = d = new Door();
            Transform t = sr.transform;
            d.parts.Add(new Part { sr = sr, pos = t.position, scale = t.localScale, alpha = sr.color.a, dir = dir, leaf = leaf });
        }

        private static void Init(Door d)
        {
            bool first = true;
            var leafBounds = new Dictionary<string, Bounds>();
            foreach (Part p in d.parts)
            {
                if (p.sr == null) continue;
                Bounds b = p.sr.bounds;
                if (first) { d.zone = b; first = false; } else d.zone.Encapsulate(b);
                if (leafBounds.TryGetValue(p.leaf, out Bounds lb)) { lb.Encapsulate(b); leafBounds[p.leaf] = lb; } else leafBounds[p.leaf] = b;
            }
            d.zone.Expand(new Vector3(Reach * 2f, Reach * 2f, 1000f));
            foreach (Part p in d.parts)
            {
                if (p.dir == 'F' || d.edge.ContainsKey(p.leaf)) continue;
                Bounds lb = leafBounds[p.leaf];
                d.edge[p.leaf] = p.dir == 'L' ? lb.min.x : p.dir == 'R' ? lb.max.x : p.dir == 'D' ? lb.min.y : lb.max.y;
            }
            d.ready = true;
        }

        public static void Tick()
        {
            if (doors.Count == 0) return;
            PlayerController pl = Entity.GetPlayer<PlayerController>();
            if (pl == null) return;
            Vector3 pos = pl.transform.position;
            foreach (Door d in doors.Values)
            {
                if (!d.ready)
                {
                    if (d.parts.Count == 0 || d.parts[0].sr == null || !d.parts[0].sr.gameObject.activeInHierarchy) continue;
                    Init(d);
                }
                bool near = d.zone.Contains(new Vector3(pos.x, pos.y, d.zone.center.z));
                float target = near ? 1f : 0f;
                if (Mathf.Approximately(d.open, target)) continue;
                d.open = Mathf.MoveTowards(d.open, target, Time.deltaTime * Speed);
                float f = 1f - d.open * 0.98f;
                foreach (Part p in d.parts)
                {
                    if (p.sr == null) continue;
                    if (p.dir == 'F')
                    {
                        Color c = p.sr.color; c.a = p.alpha * (1f - d.open); p.sr.color = c;
                        continue;
                    }
                    float e = d.edge[p.leaf];
                    Transform t = p.sr.transform;
                    if (p.dir == 'L' || p.dir == 'R')
                    {
                        t.position = new Vector3(e + (p.pos.x - e) * f, p.pos.y, p.pos.z);
                        t.localScale = new Vector3(p.scale.x * f, p.scale.y, p.scale.z);
                    }
                    else
                    {
                        t.position = new Vector3(p.pos.x, e + (p.pos.y - e) * f, p.pos.z);
                        t.localScale = new Vector3(p.scale.x, p.scale.y * f, p.scale.z);
                    }
                    p.sr.enabled = d.open < 0.97f;
                }
            }
        }
    }
}
