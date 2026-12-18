using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ANToolkit.Save;
using Asuna.CharManagement;
using Asuna.Trading;
using UnityEngine;

namespace NeonRenovationMod
{
    internal static class Renovation
    {
        private static float nextCheck;

        public static Flat Home => FlatLibrary.Get(ModSave.Current.Flat);
        public static List<Flat> Homes => FlatLibrary.All.Where(Owns).ToList();
        public static bool Owns(Flat flat) => flat != null && ModSave.Current.Owned.Contains(flat.Id);
        public static bool InProgress => ModSave.Current.Pending.Length > 0;
        public static string PendingName => FlatLibrary.Get(ModSave.Current.Pending)?.Name ?? "new home";

        public static TimeSpan Remaining => TimeLeft(ModSave.Current, DateTime.UtcNow, Plugin.Hours.Value);

        public static TimeSpan TimeLeft(ModState state, DateTime now, float hours)
        {
            TimeSpan left = state.ReadyAt - now;
            TimeSpan longest = TimeSpan.FromHours(Math.Max(0f, hours));
            if (left > longest) left = longest;
            return left > TimeSpan.Zero ? left : TimeSpan.Zero;
        }

        public static string Clock(TimeSpan time)
        {
            int minutes = (int)Math.Ceiling(time.TotalMinutes);
            if (minutes <= 1) return "1 minute";
            if (minutes < 60) return minutes + " minutes";
            if (minutes % 60 > 0) return minutes / 60 + " h " + minutes % 60 + " min";
            return minutes == 60 ? "1 hour" : minutes / 60 + " hours";
        }

        public static string Money(int amount) => amount.ToString("N0", new CultureInfo("de-DE"));

        public static string Wallet => CurrencyHelper.GetString(Character.Player);

        public static bool CanPay(Flat flat) => CurrencyHelper.CanPay(flat.Price);

        public static bool Buy(Flat flat)
        {
            if (InProgress || flat == null || Owns(flat)) return false;
            if (!CurrencyHelper.Pay(flat.Price, Character.Player))
            {
                ModLog.Write("Payment failed.");
                return false;
            }
            ModSave.Current.Pending = flat.Id;
            ModSave.Current.ReadyAt = DateTime.UtcNow.AddHours(Math.Max(0f, Plugin.Hours.Value));
            ModLog.Write($"Bought {flat.Id} for {flat.Price}, ready at {ModSave.Current.ReadyAt:u}.");
            if (Plugin.SaveAfterPurchase.Value) SaveManager.AutoSave();
            return true;
        }

        public static void FinishNow()
        {
            if (InProgress) ModSave.Current.ReadyAt = DateTime.UtcNow;
            nextCheck = 0f;
        }

        public static void Finish(ModState state)
        {
            state.Add(state.Pending);
            if (!state.InHome) state.Flat = state.Pending;
            state.Pending = "";
        }

        public static void Tick()
        {
            if (!InProgress || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.5f;
            if (Remaining > TimeSpan.Zero || !Game.Free || Catalogue.IsOpen) return;

            string id = ModSave.Current.Pending;
            Finish(ModSave.Current);
            ModLog.Write($"Renovation finished: {id}.");
            Game.Notify(Texts.Ready(FlatLibrary.Get(id)?.Name ?? id));
            ZoeysFloor.OnRenovationFinished();
        }
    }
}
