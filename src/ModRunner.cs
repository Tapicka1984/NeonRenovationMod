using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NeonRenovationMod
{
    internal class ModRunner : MonoBehaviour
    {
        private static ModRunner instance;
        private static readonly HashSet<string> reported = new HashSet<string>();

        private void Awake() => instance = this;

        public static void Run(IEnumerator routine)
        {
            if (instance != null) instance.StartCoroutine(Guard(routine));
        }

        public static void Later(float seconds, Action action) => Run(Delay(seconds, action));

        private static IEnumerator Delay(float seconds, Action action)
        {
            yield return new WaitForSecondsRealtime(seconds);
            action();
        }

        private static IEnumerator Guard(IEnumerator routine)
        {
            while (true)
            {
                try { if (!routine.MoveNext()) yield break; }
                catch (Exception e) { ModLog.Write("Error: " + e); yield break; }
                yield return routine.Current;
            }
        }

        private void Update()
        {
            Safe("renovation", Renovation.Tick);
            Safe("floor", ZoeysFloor.Tick);
            Safe("home", HomeScene.Tick);
            Safe("catalogue", Catalogue.Tick);
            if (Plugin.DebugKeys.Value) Safe("debug keys", DebugInput.Tick);
        }

        private static void Safe(string what, Action action)
        {
            try { action(); }
            catch (Exception e)
            {
                if (reported.Add(what + e.GetType().Name + e.Message)) ModLog.Write($"Error in {what}: {e}");
            }
        }
    }

    internal static class ModLog
    {
        private static readonly string File = Path.Combine(Plugin.Folder, "NeonRenovationMod.log");

        public static void Write(string message)
        {
            try { System.IO.File.AppendAllText(File, $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}"); }
            catch { }
            Plugin.Log?.LogInfo(message);
        }
    }
}
