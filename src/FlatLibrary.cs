using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace NeonRenovationMod
{
    internal class FlatObject
    {
        public string Name, Sprite, Kind;
        public float PivotX, PivotY, Ppu, X, Y, Rot, ScaleX, ScaleY, R, G, B, A, SortY;
        public bool FlipX, FlipY;
        public int Order, SortOffset;
    }

    internal class FlatBox { public string Name; public float X, Y, W, H, Rot; }
    internal class FlatMarker { public string Kind; public float X, Y, W, H; }
    internal class FlatLight { public string Name; public float X, Y, Radius, Inner, Intensity, Falloff, R, G, B; }

    internal class Flat
    {
        public string Folder, Id, Name, Description, Author;
        public int Price, Size, Bedrooms, Bathrooms, Order;
        public bool Balcony;
        public List<string> Features = new List<string>();
        public float AmbientR = 1, AmbientG = 1, AmbientB = 1, AmbientIntensity = 0.45f;
        public readonly List<FlatObject> Objects = new List<FlatObject>();
        public readonly List<FlatBox> Colliders = new List<FlatBox>();
        public readonly List<FlatMarker> Markers = new List<FlatMarker>();
        public readonly List<FlatLight> Lights = new List<FlatLight>();

        public string FilePath => Path.Combine(Folder, "flat.json");

        public string PlanPath
        {
            get
            {
                foreach (string name in new[] { "plan.png", "plan.jpg" })
                {
                    string path = Path.Combine(Folder, name);
                    if (File.Exists(path)) return path;
                }
                return null;
            }
        }

        public static Flat Read(string folder)
        {
            if (!(MiniJson.Parse(File.ReadAllText(Path.Combine(folder, "flat.json"))) is Dictionary<string, object> d))
                throw new FormatException("flat.json is not an object");

            Dictionary<string, object> ambient = MiniJson.D(d, "ambient");
            var flat = new Flat
            {
                Folder = folder,
                Id = MiniJson.S(d, "id") ?? Path.GetFileName(folder),
                Name = MiniJson.S(d, "name") ?? Path.GetFileName(folder),
                Description = MiniJson.S(d, "description") ?? "",
                Author = MiniJson.S(d, "author") ?? "",
                Price = MiniJson.I(d, "price"),
                Size = MiniJson.I(d, "size"),
                Bedrooms = MiniJson.I(d, "bedrooms"),
                Bathrooms = MiniJson.I(d, "bathrooms"),
                Balcony = MiniJson.B(d, "balcony"),
                Order = MiniJson.I(d, "order", 1000),
                Features = MiniJson.Strings(d, "features"),
                AmbientR = MiniJson.F(ambient, "r", 1), AmbientG = MiniJson.F(ambient, "g", 1), AmbientB = MiniJson.F(ambient, "b", 1),
                AmbientIntensity = MiniJson.F(ambient, "intensity", 0.45f)
            };

            foreach (var o in MiniJson.L(d, "objects"))
                flat.Objects.Add(new FlatObject
                {
                    Name = MiniJson.S(o, "name") ?? "Sprite", Sprite = MiniJson.S(o, "sprite") ?? "", Kind = MiniJson.S(o, "kind") ?? "object",
                    PivotX = MiniJson.F(o, "pivotX", 0.5f), PivotY = MiniJson.F(o, "pivotY", 0.5f), Ppu = MiniJson.F(o, "ppu", 100),
                    X = MiniJson.F(o, "x"), Y = MiniJson.F(o, "y"), Rot = MiniJson.F(o, "rot"),
                    ScaleX = MiniJson.F(o, "sx", 1), ScaleY = MiniJson.F(o, "sy", 1), FlipX = MiniJson.B(o, "flipX"), FlipY = MiniJson.B(o, "flipY"),
                    R = MiniJson.F(o, "r", 1), G = MiniJson.F(o, "g", 1), B = MiniJson.F(o, "b", 1), A = MiniJson.F(o, "a", 1),
                    Order = MiniJson.I(o, "order"), SortY = MiniJson.F(o, "sortY"), SortOffset = MiniJson.I(o, "sortOffset")
                });
            foreach (var c in MiniJson.L(d, "colliders"))
                flat.Colliders.Add(new FlatBox
                {
                    Name = MiniJson.S(c, "name") ?? "Wall", X = MiniJson.F(c, "x"), Y = MiniJson.F(c, "y"),
                    W = MiniJson.F(c, "w"), H = MiniJson.F(c, "h"), Rot = MiniJson.F(c, "rot")
                });
            foreach (var m in MiniJson.L(d, "markers"))
                flat.Markers.Add(new FlatMarker
                {
                    Kind = MiniJson.S(m, "kind") ?? "", X = MiniJson.F(m, "x"), Y = MiniJson.F(m, "y"),
                    W = MiniJson.F(m, "w", 1), H = MiniJson.F(m, "h", 1)
                });
            foreach (var l in MiniJson.L(d, "lights"))
                flat.Lights.Add(new FlatLight
                {
                    Name = MiniJson.S(l, "name") ?? "Lamp", X = MiniJson.F(l, "x"), Y = MiniJson.F(l, "y"),
                    Radius = MiniJson.F(l, "radius", 6), Inner = MiniJson.F(l, "inner", 1.5f), Intensity = MiniJson.F(l, "intensity", 0.5f),
                    Falloff = MiniJson.F(l, "falloff", 0.5f), R = MiniJson.F(l, "r", 1), G = MiniJson.F(l, "g", 0.92f), B = MiniJson.F(l, "b", 0.8f)
                });

            if (flat.Markers.All(m => m.Kind != "Spawn")) throw new FormatException("there is no Spawn marker");
            if (flat.Markers.All(m => m.Kind != "Exit")) throw new FormatException("there is no Exit marker");
            return flat;
        }
    }

    internal static class FlatLibrary
    {
        public static readonly List<Flat> All = new List<Flat>();

        public static string Folder => Path.Combine(Plugin.Folder, "flats");
        public static string SpriteFolder => Path.Combine(Plugin.Folder, "sprites");
        public static bool SpritesReady => File.Exists(Path.Combine(SpriteFolder, "GameSprites", "Basic", "White.png"));

        public static Flat Get(string id) => string.IsNullOrEmpty(id) ? null : All.FirstOrDefault(f => f.Id == id);

        public static void Load()
        {
            try
            {
                int unpacked = SpritePack.Unpack(Plugin.Folder);
                if (unpacked > 0) ModLog.Write($"Unpacked {unpacked} sprites.");
            }
            catch (Exception e) { ModLog.Write("Could not unpack the sprites: " + e.Message); }
            foreach (string problem in Load(Folder)) ModLog.Write(problem);
            ModLog.Write($"Flats: {All.Count} ({string.Join(", ", All.Select(f => f.Id))}).");
            if (!SpritesReady) ModLog.Write("The sprites are missing. Run get_sprites.bat in the mod folder.");
        }

        public static List<string> Load(string folder)
        {
            var problems = new List<string>();
            All.Clear();
            if (!Directory.Exists(folder))
            {
                problems.Add("The flats folder is missing.");
                return problems;
            }
            foreach (string dir in Directory.GetDirectories(folder))
            {
                if (!File.Exists(Path.Combine(dir, "flat.json"))) continue;
                try
                {
                    Flat flat = Flat.Read(dir);
                    if (Get(flat.Id) != null) problems.Add($"Skipped {Path.GetFileName(dir)}: the id '{flat.Id}' is already used.");
                    else All.Add(flat);
                }
                catch (Exception e) { problems.Add($"Skipped {Path.GetFileName(dir)}: {e.Message}"); }
            }
            List<Flat> sorted = All.OrderBy(f => f.Order).ThenBy(f => f.Price).ThenBy(f => f.Name).ToList();
            All.Clear();
            All.AddRange(sorted);
            return problems;
        }
    }
}
