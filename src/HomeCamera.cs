using System;
using ANToolkit.Cam;
using UnityEngine;

namespace NeonRenovationMod
{
    internal static class HomeCamera
    {
        public static void Apply()
        {
            CameraScrollZoom zoom = UnityEngine.Object.FindObjectOfType<CameraScrollZoom>();
            if (zoom == null) return;
            zoom.minSize = Mathf.Max(0.5f, Plugin.ZoomMin.Value);
            zoom.maxSize = Mathf.Max(zoom.minSize, Plugin.ZoomMax.Value);
        }

        public static void BrightnessKeys()
        {
            if (!Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl)) return;
            int step = 0;
            if (Input.GetKeyDown(KeyCode.KeypadPlus) || Input.GetKeyDown(KeyCode.PageUp)) step = 1;
            if (Input.GetKeyDown(KeyCode.KeypadMinus) || Input.GetKeyDown(KeyCode.PageDown)) step = -1;
            if (step == 0) return;

            bool lamps = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            var entry = lamps ? Plugin.LampBrightness : Plugin.Brightness;
            entry.Value = (float)Math.Round(Mathf.Clamp(entry.Value + step * 0.1f, lamps ? 0f : 0.2f, 3f), 1);
            FlatBuilder.ApplyBrightness();
            PreviewBar.Toast((lamps ? "Lamps: " : "Brightness: ") + entry.Value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
