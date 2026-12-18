using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ANToolkit.Controllers;
using ANToolkit.Level;
using Asuna.CharManagement;
using Asuna.Dialogues;
using Asuna.Missions;
using Asuna.NewMissions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonRenovationMod
{
    internal static class ZoeysFloor
    {
        private const string Id = "NeonRenovation";
        private const string DoorName = "Zoey's Door";
        private const string MailboxDialogue = "Apartment_Mailbox_Default";

        private static readonly Vector3 doorPosition = new Vector3(-0.87f, -6.32f, 0f);
        private static readonly Rect storyFlat = Rect.MinMaxRect(-9.5f, -6f, 11.5f, 6f);

        public static readonly Vector3 InFrontOfDoor = new Vector3(-0.87f, -7.4f, 0f);
        public static readonly Vector3 InFrontOfMailbox = new Vector3(-2.2f, -7.4f, 0f);

        private static bool here;
        private static DoorEntity door;
        private static GameObject handle;
        private static DoorRule rule = new DoorRule();

        public static void OnSceneLoaded(Scene scene)
        {
            here = scene.name == Plugin.FloorScene.Value;
            door = null;
            handle = null;
            rule = new DoorRule();
            Workers.Forget();
            if (here) ModRunner.Run(Setup());
        }

        private static IEnumerator Setup()
        {
            yield return null;
            yield return null;
            door = Object.FindObjectsOfType<DoorEntity>()
                .Where(d => d.name == DoorName || Vector2.Distance(d.transform.position, doorPosition) < 0.5f)
                .OrderBy(d => Vector2.Distance(d.transform.position, doorPosition)).FirstOrDefault();
            if (door == null) ModLog.Write("Zoey's door was not found.");
            AddLetter();
            if (Renovation.InProgress) Workers.Spawn();

            if (ModSave.Current.LetterAnnounced || FlatLibrary.All.Count == 0) yield break;
            yield return new WaitForSeconds(2f);
            while (here && !Game.Free) yield return null;
            if (!here || ModSave.Current.LetterAnnounced) yield break;
            ModSave.Current.LetterAnnounced = true;
            Game.Notify(Texts.LetterNotice);
        }

        public static void OnRenovationFinished()
        {
            if (here) Workers.Leave();
        }

        public static void Tick()
        {
            if (!here) return;
            Workers.Tick();
            if (door != null) UpdateDoor();
        }

        private static void UpdateDoor()
        {
            PlayerController player = Game.Player;
            if (player == null || DialogueManager.IsInDialogue || LevelTransition.isLoading) return;

            bool inDoorway = door.CharactersInTrigger.Contains(player);
            bool inside = player.transform.position.y > door.transform.position.y;
            bool far = Vector2.Distance(player.transform.position, door.transform.position) > 4f;
            bool twoHomes = Renovation.InProgress || Renovation.Homes.Count > 0;
            bool someoneElse = door.CharactersInTrigger.Count > (inDoorway ? 1 : 0);
            if (!rule.Update(inside, inDoorway, far, twoHomes && !someoneElse && !Game.InCutscene)) return;
            bool close = rule.Closed;
            if (close && handle == null)
                handle = Game.CreateInteractable("NeonRenovation_Door", doorPosition + new Vector3(0f, -0.45f, 0f), new Vector3(1.5f, 1.4f, 1f), InteractionType.Door, OpenDoorMenu);
            if (handle != null) handle.SetActive(close);
            if (close) door.ForceClosed.Add(Id);
            else door.ForceClosed.Remove(Id);
        }

        private static void OpenDoorMenu(Interactable it)
        {
            Flat enter = null;
            string time = Renovation.Clock(Renovation.Remaining);
            var choices = new List<Story.Choice>
            {
                new Story.Choice(MissionInStoryHome() ? Texts.StoryHomeMission : Texts.StoryHome, () => rule.StoryChosen = true)
            };
            foreach (Flat home in Renovation.Homes)
                choices.Add(new Story.Choice(Texts.NewHome(home.Name), () => enter = home));
            if (Renovation.InProgress)
                choices.Add(new Story.Choice(Texts.NewHomeBusy(Renovation.PendingName, time), () => Story.Play(Texts.WorkZone(time), Texts.WorkerName, null)));
            choices.Add(new Story.Choice(Texts.StayOutside, null, true));
            Story.Play(new[] { Texts.DoorQuestion }, "Zoey", Character.Player, choices, () =>
            {
                it.InteractionFinished();
                if (enter != null) HomeScene.EnterHome(enter);
            });
        }

        private static bool MissionInStoryHome() =>
            Object.FindObjectsOfType<TaskTarget>().Any(t => t.enabled && storyFlat.Contains(t.transform.position)
                && t.Tasks.Any(task => task != null && NewMission.HasAnyTask(task, TaskCompletion.InProgress)));

        private static void AddLetter()
        {
            Dialogue mailbox = Resources.FindObjectsOfTypeAll<Dialogue>().FirstOrDefault(d => d.name == MailboxDialogue);
            DialogueLine line = mailbox != null ? mailbox.GetLine("line_0") : null;
            if (line == null)
            {
                ModLog.Write("Zoey's mailbox was not found.");
                return;
            }
            line.RemoveChoice(Id);
            var letter = new DialogueChoice { ChoiceID = Id, Text = Texts.LetterTitle, SortingPriority = 50, IgnoreLocalization = true };
            letter.OnChosen.AddListener(OpenLetter);
            line.AddChoice(letter);
        }

        private static void OpenLetter()
        {
            if (!FlatLibrary.SpritesReady || FlatLibrary.All.Count == 0)
            {
                Story.Thought(Texts.SpritesMissing);
                return;
            }
            if (Renovation.InProgress)
            {
                Story.Play(Texts.LetterBusy(Renovation.PendingName, Renovation.Clock(Renovation.Remaining)), Texts.Company, null,
                    new List<Story.Choice> { new Story.Choice(Texts.Close, null, true) });
                return;
            }
            bool open = false;
            List<string> homes = Renovation.Homes.Select(h => h.Name).ToList();
            string[] lines = homes.Count > 0
                ? Texts.LetterAgain(homes, homes.Count == FlatLibrary.All.Count)
                : Texts.Letter(FlatLibrary.All.Count, Renovation.Clock(System.TimeSpan.FromHours(Plugin.Hours.Value)));
            Story.Play(lines, Texts.Company, null, new List<Story.Choice>
            {
                new Story.Choice(Texts.OpenCatalogue, () => open = true),
                new Story.Choice(Texts.Later, null, true)
            }, () => { if (open) Catalogue.Open(null); });
        }
    }
}
