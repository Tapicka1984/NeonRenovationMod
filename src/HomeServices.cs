using System;
using ANToolkit;
using ANToolkit.Save;
using ANToolkit.UI;
using Asuna.Weather;
using NeonNights.Minigames;
using UnityEngine.Events;

namespace NeonRenovationMod
{
    internal static class HomeServices
    {
        private const int WakeUpHour = 8;

        public static void Sleep(Action onDone)
        {
            Popup.Create(new PopupData
            {
                Message = Texts.SleepQuestion,
                YesLabel = Texts.SleepYes,
                NoLabel = Texts.SleepNo,
                OnYes = () => FallAsleep(onDone),
                OnNo = onDone
            });
        }

        private static void FallAsleep(Action onDone)
        {
            EZFade fade = ScreenFade.FadeOut(0.8f);
            Once(fade.OnFadedIn, () =>
            {
                if (DNCTime.Instance != null) DNCTime.Instance.SetTime(WakeUpHour, 0, 0, forceEvents: true);
                SaveManager.AutoSave();
                ScreenFade.FadeIn(0.8f, fade);
                Story.Thought(Texts.WokeUp);
                onDone();
            });
        }

        public static void Shower(Action onDone)
        {
            Once(ShowerManager.OnShowerComplete, onDone);
            ShowerManager.Create(rounds: 2, canCancel: true, playMusic: true);
        }

        private static void Once(UnityEvent source, Action action)
        {
            UnityAction handler = null;
            handler = () =>
            {
                source.RemoveListener(handler);
                action();
            };
            source.AddListener(handler);
        }
    }
}
