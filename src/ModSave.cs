using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using ANToolkit.Save;

namespace NeonRenovationMod
{
    internal class ModState
    {
        public readonly List<string> Owned = new List<string>();
        public string Flat = "";
        public string Pending = "";
        public DateTime ReadyAt = DateTime.MinValue;
        public bool InHome;
        public bool LetterAnnounced;

        public void Add(string flat)
        {
            if (!string.IsNullOrEmpty(flat) && !Owned.Contains(flat)) Owned.Add(flat);
        }

        public string ToJson()
        {
            var sb = new StringBuilder("{\n");
            sb.Append("  \"owned\": [").Append(string.Join(", ", Owned.Select(MiniJson.Quote))).Append("],\n");
            sb.Append("  \"flat\": ").Append(MiniJson.Quote(Flat)).Append(",\n");
            sb.Append("  \"pending\": ").Append(MiniJson.Quote(Pending)).Append(",\n");
            sb.Append("  \"readyAtUtc\": ").Append(MiniJson.Quote(Pending.Length > 0 ? ReadyAt.ToString("o", CultureInfo.InvariantCulture) : "")).Append(",\n");
            sb.Append("  \"inHome\": ").Append(InHome ? "true" : "false").Append(",\n");
            sb.Append("  \"letterAnnounced\": ").Append(LetterAnnounced ? "true" : "false").Append("\n}\n");
            return sb.ToString();
        }

        public static ModState FromJson(string json)
        {
            var state = new ModState();
            if (!(MiniJson.Parse(json) is Dictionary<string, object> d)) return state;
            state.Flat = MiniJson.S(d, "flat") ?? "";
            foreach (string id in MiniJson.Strings(d, "owned")) state.Add(id);
            state.Add(state.Flat);
            state.Pending = MiniJson.S(d, "pending") ?? "";
            state.InHome = MiniJson.B(d, "inHome");
            state.LetterAnnounced = MiniJson.B(d, "letterAnnounced");
            if (DateTime.TryParse(MiniJson.S(d, "readyAtUtc") ?? "", CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime ready)) state.ReadyAt = ready;
            return state;
        }
    }

    internal static class ModSave
    {
        public static ModState Current = new ModState();

        private static string Dir => Path.Combine(Plugin.Folder, "saves");

        public static void Init()
        {
            Directory.CreateDirectory(Dir);

            SaveManager.PreNewGameStarted.AddListener(save =>
            {
                Current = new ModState();
                HomeScene.Reset();
                ModLog.Write("New game.");
            });
            SaveManager.PreGameLoaded.AddListener(save =>
            {
                Current = Read(save?.Name);
                HomeScene.Reset();
                Catalogue.Close();
                ModLog.Write($"Loaded save '{save?.Name}': owns '{string.Join(", ", Current.Owned)}', in progress '{Current.Pending}'.");
            });
            SaveManager.OnSaveWrite.AddListener(save => { if (save != null) Write(save.Name); });
            SaveManager.OnSaveDelete.AddListener(name => { try { File.Delete(PathFor(name)); } catch { } });
        }

        private static ModState Read(string save)
        {
            try
            {
                string path = PathFor(save);
                if (File.Exists(path)) return ModState.FromJson(File.ReadAllText(path));
            }
            catch (Exception e) { ModLog.Write("Could not read the mod save: " + e.Message); }
            return new ModState();
        }

        private static void Write(string save)
        {
            try { File.WriteAllText(PathFor(save), Current.ToJson()); }
            catch (Exception e) { ModLog.Write("Could not write the mod save: " + e.Message); }
        }

        private static string PathFor(string save)
        {
            string safe = string.IsNullOrEmpty(save) ? "_default" : save;
            foreach (char c in Path.GetInvalidFileNameChars()) safe = safe.Replace(c, '_');
            return Path.Combine(Dir, safe + ".json");
        }
    }
}
