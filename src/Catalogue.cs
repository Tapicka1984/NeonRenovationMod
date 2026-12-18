using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ANToolkit;
using ANToolkit.Cam;
using ANToolkit.Controllers;
using ANToolkit.Level;
using ANToolkit.UI;
using Asuna.Dialogues;
using TMPro;
using UnityEngine;

namespace NeonRenovationMod
{
    internal static class Catalogue
    {
        private const string Id = "NeonRenovation_Catalogue";
        private const int RowsVisible = 8;

        private static Ui ui;
        private static RectTransform page, dialog;
        private static PlayerController frozen;
        private static int left, right = -1, scroll;
        private static bool comparing, asking, leaving;

        public static bool IsOpen => ui != null;

        private static List<Flat> Flats => FlatLibrary.All;

        public static void Open(Flat start)
        {
            if (IsOpen || Flats.Count == 0) return;
            MenuManager.CanPause.Add(Id);
            InputManager.Enabled.Add(Id);
            PlayerInteract.CanInteract.Add(Id);
            ui = new Ui("NeonRenovation_Catalogue", 4000);
            ui.Fill(Color.black);
            page = ui.Group("Page");
            dialog = ui.Group("Dialog");
            comparing = asking = leaving = false;
            left = Mathf.Max(0, Flats.IndexOf(start ?? Renovation.Home ?? Flats[0]));
            right = -1;
            Freeze();
            Draw();
        }

        private static void Freeze()
        {
            PlayerController player = Game.Player;
            if (player == null || player == frozen) return;
            frozen = player;
            player.AddInputRestraint(Id);
            CameraScrollZoom zoom = Object.FindObjectOfType<CameraScrollZoom>();
            if (zoom != null) zoom.EnabledRestraint.Add(Id);
        }

        public static void Close()
        {
            if (!IsOpen) return;
            ui.Destroy();
            ui = null;
            ModRunner.Run(Release());
        }

        private static IEnumerator Release()
        {
            yield return null;
            while (Input.GetKey(KeyCode.Escape) || Input.GetMouseButton(0)) yield return null;
            yield return null;
            yield return null;
            if (IsOpen) yield break;
            if (frozen != null) frozen.RemoveInputRestraint(Id);
            frozen = null;
            CameraScrollZoom zoom = Object.FindObjectOfType<CameraScrollZoom>();
            if (zoom != null) zoom.EnabledRestraint.Remove(Id);
            PlayerInteract.CanInteract.Remove(Id);
            InputManager.Enabled.Remove(Id);
            MenuManager.CanPause.Remove(Id);
        }

        public static void Tick()
        {
            if (!IsOpen) return;
            if (leaving)
            {
                if (HomeScene.InPreview && !LevelTransition.isLoading) Close();
                return;
            }
            Freeze();
            ui.Tick(asking ? 1 : 0);
            if (!IsOpen || leaving) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (asking) CloseDialog();
                else if (comparing) ToggleCompare();
                else Close();
                return;
            }
            if (asking) return;
            int step = 0;
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) step = 1;
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) step = -1;
            if (step != 0) Turn(comparing, step);
            if (!comparing && Input.GetKeyDown(KeyCode.Return)) Walk(left);
            float wheel = Input.mouseScrollDelta.y;
            if (!comparing && wheel != 0f && Flats.Count > RowsVisible)
            {
                scroll = Mathf.Clamp(scroll - (wheel > 0f ? 1 : -1), 0, Flats.Count - RowsVisible);
                Draw();
            }
        }

        private static void Turn(bool second, int step)
        {
            if (second) right = (right + step + Flats.Count) % Flats.Count;
            else left = (left + step + Flats.Count) % Flats.Count;
            if (left < scroll) scroll = left;
            if (left >= scroll + RowsVisible) scroll = left - RowsVisible + 1;
            Draw();
        }

        private static void ToggleCompare()
        {
            comparing = !comparing;
            if (comparing && (right < 0 || right == left)) right = (left + 1) % Flats.Count;
            Draw();
        }

        private static void Draw()
        {
            ui.Clear(page);
            ui.Text(page, 60, 38, 900, 60, "<b>HOME <color=#5CC8FF>&</color> GLOW</b>  <color=#9A9FB5>catalogue</color>", 42, Ui.Ink);
            ui.Text(page, 1060, 46, 600, 50, "Your money: <color=#FFD54A>" + Renovation.Wallet + "</color>", 30, Ui.Ink, TextAlignmentOptions.TopRight);
            ui.Button(page, 1700, 34, 160, 56, "Close", 28, Close);
            if (comparing) DrawCompare();
            else DrawSingle();
        }

        private static bool IsPending(Flat flat) => flat.Id == ModSave.Current.Pending;

        private static string PriceTag(Flat flat) =>
            $"<color={(Renovation.Owns(flat) || IsPending(flat) ? "#9A9FB5" : Renovation.CanPay(flat) ? "#FFD54A" : "#FF7A7A")}>{Renovation.Money(flat.Price)}</color>";

        private static void DrawSingle()
        {
            for (int i = scroll; i < Flats.Count && i < scroll + RowsVisible; i++)
            {
                int index = i;
                Flat flat = Flats[i];
                float y = 130 + (i - scroll) * 102;
                UiButton row = ui.Button(page, 60, y, 430, 92, "", 28, () => { left = index; Draw(); }, i == left ? Ui.Selected : Ui.Panel, i == left ? Ui.Selected : Ui.PanelHover);
                Transform box = row.Rect;
                if (i == left) ui.Rectangle(box, 0, 0, 6, 92, Ui.Accent);
                ui.Text(box, 24, 12, 380, 38, flat.Name, 29, Ui.Ink);
                ui.Text(box, 24, 52, 220, 32, Renovation.Owns(flat) ? "<color=#5CC8FF>your home</color>" : IsPending(flat) ? "<color=#FFB45C>being built</color>" : flat.Size + " m<sup>2</sup>", 23, Ui.Dim);
                ui.Text(box, 210, 50, 200, 34, PriceTag(flat), 26, Ui.Ink, TextAlignmentOptions.TopRight);
            }
            if (Flats.Count > RowsVisible)
                ui.Text(page, 60, 130 + RowsVisible * 102, 430, 30, "Scroll for more", 20, Ui.Dim, TextAlignmentOptions.Top);

            Flat f = Flats[left];
            ui.Picture(page, 520, 130, 880, 808, Plan(f), "No picture yet");

            ui.Text(page, 1440, 130, 420, 60, "<b>" + f.Name + "</b>", 42, Ui.Ink);
            ui.Text(page, 1440, 190, 420, 50, PriceTag(f), 38, Ui.Ink);
            ui.Rectangle(page, 1440, 250, 420, 2, Ui.PanelHover);
            float at = 270;
            foreach (KeyValuePair<string, string> fact in Facts(f))
            {
                ui.Text(page, 1440, at, 220, 36, fact.Key, 26, Ui.Dim);
                ui.Text(page, 1640, at, 220, 36, fact.Value, 26, Ui.Ink, TextAlignmentOptions.TopRight);
                at += 40;
            }
            ui.Rectangle(page, 1440, at + 8, 420, 2, Ui.PanelHover);
            at += 26;
            foreach (string feature in f.Features.Take(5))
            {
                ui.Rectangle(page, 1440, at + 12, 10, 10, Ui.Accent);
                ui.Text(page, 1464, at, 396, 34, feature, 25, Ui.Ink);
                at += 36;
            }
            ui.Text(page, 1440, at + 14, 420, 938 - at - 50, f.Description, 24, Ui.Dim, TextAlignmentOptions.TopLeft, true);
            if (f.Author.Length > 0) ui.Text(page, 1440, 906, 420, 32, "Designed by " + f.Author, 21, Ui.Dim);

            ui.Button(page, 520, 966, 280, 72, "Walk through", 30, () => Walk(left));
            if (Flats.Count > 1) ui.Button(page, 820, 966, 280, 72, "Compare", 30, ToggleCompare);
            BuyButton(1440, 966, 420, left);
            ui.Text(page, 60, 990, 430, 30, "Arrows: next flat    Enter: walk through    Esc: close", 18, Ui.Dim);
        }

        private static void DrawCompare()
        {
            DrawColumn(60, left, false);
            DrawColumn(990, right, true);
            ui.Button(page, 820, 1000, 280, 56, "Back to the list", 26, ToggleCompare);
        }

        private static void DrawColumn(float x, int index, bool second)
        {
            Flat f = Flats[index], other = Flats[second ? left : right];
            ui.Button(page, x, 120, 70, 64, "<", 36, () => Turn(second, -1));
            ui.Button(page, x + 800, 120, 70, 64, ">", 36, () => Turn(second, 1));
            ui.Text(page, x + 80, 120, 710, 64, "<b>" + f.Name + "</b>", 38, Ui.Ink, TextAlignmentOptions.Center);
            ui.Picture(page, x, 196, 870, 480, Plan(f), "No picture yet");

            List<KeyValuePair<string, string>> mine = Facts(f), theirs = Facts(other);
            mine.Insert(0, new KeyValuePair<string, string>("Price", Renovation.Money(f.Price)));
            theirs.Insert(0, new KeyValuePair<string, string>("Price", Renovation.Money(other.Price)));
            for (int i = 0; i < mine.Count; i++)
            {
                float y = 688 + i * 37;
                if (i % 2 == 0) ui.Rectangle(page, x, y, 870, 37, Ui.Panel);
                ui.Text(page, x + 20, y + 1, 300, 36, mine[i].Key, 25, Ui.Dim, TextAlignmentOptions.Left);
                ui.Text(page, x + 330, y + 1, 520, 36, mine[i].Value, 25, mine[i].Value == theirs[i].Value ? Ui.Dim : Ui.Ink, TextAlignmentOptions.Right);
            }
            ui.Text(page, x + 20, 878, 830, 36, string.Join(", ", f.Features), 22, Ui.Dim);
            ui.Button(page, x, 920, 425, 66, "Walk through", 28, () => Walk(index));
            BuyButton(x + 445, 920, 425, index, 66);
        }

        private static List<KeyValuePair<string, string>> Facts(Flat f) => new List<KeyValuePair<string, string>>
        {
            new KeyValuePair<string, string>("Size", f.Size + " m<sup>2</sup>"),
            new KeyValuePair<string, string>("Bedrooms", f.Bedrooms == 0 ? "studio" : f.Bedrooms.ToString()),
            new KeyValuePair<string, string>("Bathrooms", f.Bathrooms.ToString()),
            new KeyValuePair<string, string>("Balcony", f.Balcony ? "yes" : "no")
        };

        private static Texture2D Plan(Flat flat)
        {
            string path = flat.PlanPath;
            return path != null ? FlatBuilder.GetTexture(path) : null;
        }

        private static void BuyButton(float x, float y, float w, int index, float h = 72)
        {
            Flat f = Flats[index];
            if (Renovation.Owns(f)) ui.Button(page, x, y, w, h, "You own this home", 28, null, enabled: false);
            else if (IsPending(f)) ui.Button(page, x, y, w, h, "Being built", 28, null, enabled: false);
            else if (Renovation.InProgress) ui.Button(page, x, y, w, h, "The workers are busy", 28, null, enabled: false);
            else if (!Renovation.CanPay(f)) ui.Button(page, x, y, w, h, "Not enough money", 28, null, enabled: false);
            else ui.Button(page, x, y, w, h, "Buy for " + Renovation.Money(f.Price), 30, () => Ask(f), Ui.Buy, Ui.BuyHover);
        }

        private static void Ask(Flat f)
        {
            asking = true;
            ui.Clear(dialog);
            string time = Renovation.Clock(System.TimeSpan.FromHours(Plugin.Hours.Value));
            string text = $"<b>{f.Name}</b> for <color=#FFD54A>{Renovation.Money(f.Price)}</color>\n\n" +
                $"The work takes {time} of real time, also while the game is closed. Nobody can enter the new home until it's done. Your story home stays open the whole time.";
            if (Renovation.Homes.Count > 0) text += "\n\nYou keep every home you already have.";
            ui.Rectangle(dialog, -2000, -2000, 6000, 6000, new Color(0f, 0f, 0f, 0.75f));
            ui.Rectangle(dialog, 558, 318, 804, 444, Ui.Accent);
            ui.Rectangle(dialog, 560, 320, 800, 440, Ui.Panel);
            ui.Text(dialog, 610, 360, 700, 290, text, 29, Ui.Ink, TextAlignmentOptions.TopLeft, true);
            ui.Button(dialog, 610, 670, 340, 66, "Start the work", 29, () => Buy(f), Ui.Buy, Ui.BuyHover, 1);
            ui.Button(dialog, 970, 670, 340, 66, "Not yet", 29, CloseDialog, Ui.PanelHover, Ui.Selected, 1);
        }

        private static void CloseDialog()
        {
            asking = false;
            ui.Clear(dialog);
        }

        private static void Buy(Flat f)
        {
            CloseDialog();
            if (!Renovation.Buy(f))
            {
                Draw();
                return;
            }
            Close();
            Game.Notify(Texts.Started(f.Name, Renovation.Clock(Renovation.Remaining)));
            Workers.Spawn();
        }

        private static void Walk(int index)
        {
            leaving = true;
            HomeScene.EnterPreview(Flats[index]);
            if (!HomeScene.InPreview) leaving = false;
        }
    }

    internal static class PreviewBar
    {
        private static Ui ui;
        private static Ui toast;
        private static float toastUntil;

        public static void Show(Flat flat)
        {
            Hide();
            ui = new Ui("NeonRenovation_Preview", 900);
            RectTransform group = ui.Group("Bar");
            ui.Rectangle(group, 510, 24, 900, 66, new Color(0.05f, 0.06f, 0.1f, 0.92f));
            ui.Text(group, 534, 24, 560, 66, $"Show flat: <b>{flat.Name}</b>  <color=#FFD54A>{Renovation.Money(flat.Price)}</color>", 28, Ui.Ink, TextAlignmentOptions.Left);
            ui.Button(group, 1110, 32, 290, 50, "Back to the catalogue", 24, HomeScene.Leave, Ui.PanelHover, Ui.Selected);
        }

        public static void Hide()
        {
            ui?.Destroy();
            ui = null;
        }

        public static void Toast(string text)
        {
            toast?.Destroy();
            toast = new Ui("NeonRenovation_Toast", 901);
            RectTransform group = toast.Group("Toast");
            toast.Rectangle(group, 760, 110, 400, 60, new Color(0.05f, 0.06f, 0.1f, 0.92f));
            toast.Text(group, 760, 110, 400, 60, text, 28, Ui.Ink, TextAlignmentOptions.Center);
            toastUntil = Time.unscaledTime + 1.5f;
        }

        public static void Tick()
        {
            if (toast != null && Time.unscaledTime > toastUntil)
            {
                toast.Destroy();
                toast = null;
            }
            if (ui == null) return;
            bool visible = !MenuManager.IsPaused && !DialogueManager.IsInDialogue;
            if (ui.Root.activeSelf != visible) ui.Root.SetActive(visible);
            if (visible) ui.Tick(0);
        }
    }
}
