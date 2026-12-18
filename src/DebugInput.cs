using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonRenovationMod
{
    internal static class DebugInput
    {
        public static void Tick()
        {
            if (!Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl)) return;
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

            if (Input.GetKeyDown(KeyCode.F6))
            {
                if (!shift) Renovation.FinishNow();
                else if (Game.Player != null) ModLog.Write($"{SceneManager.GetActiveScene().name} {Game.Player.transform.position}");
            }
            if (Input.GetKeyDown(KeyCode.F7))
            {
                if (shift)
                {
                    ModSave.Current = new ModState();
                    ModLog.Write("Mod state of this save was reset.");
                }
                else if (Game.Free && !Catalogue.IsOpen && SceneManager.GetActiveScene().name == Plugin.FloorScene.Value) Catalogue.Open(null);
            }
        }
    }
}
