using System;
using System.Collections.Generic;
using Asuna.CharManagement;
using Asuna.Dialogues;
using UnityEngine;

namespace NeonRenovationMod
{
    internal static class Story
    {
        public class Choice
        {
            public string Text;
            public Action OnChosen;
            public bool Cancel;

            public Choice(string text, Action onChosen = null, bool cancel = false)
            {
                Text = text;
                OnChosen = onChosen;
                Cancel = cancel;
            }
        }

        public static void Thought(string text, Action onEnd = null) =>
            Play(new[] { "<i>" + text + "</i>" }, "Zoey", Character.Player, null, onEnd);

        public static void Narrate(params string[] lines) => Play(lines, "", null);

        public static void Play(string[] lines, string speaker, Character character, List<Choice> choices = null, Action onEnd = null)
        {
            Dialogue dialogue = ScriptableObject.CreateInstance<Dialogue>();
            dialogue.name = "NeonRenovation_Dialogue";
            dialogue.IgnoreLocalization = true;
            for (int i = 0; i < lines.Length; i++)
                dialogue.Lines.Add(new DialogueLine
                {
                    LineID = "line_" + i,
                    Text = lines[i],
                    NextID = i + 1 < lines.Length ? "line_" + (i + 1) : "",
                    TextColor = Color.white,
                    DisplayNameTag = speaker.Length > 0,
                    DisplaySpriteInTextbox = character != null,
                    Character = character,
                    NameOverride = speaker,
                    Speaker = speaker,
                    BrowExpression = "Idle",
                    EyeExpression = "Idle",
                    MouthExpression = "Idle"
                });

            for (int i = 0; choices != null && i < choices.Count; i++)
            {
                Choice source = choices[i];
                var choice = new DialogueChoice { ChoiceID = "choice_" + i, Text = source.Text, CancelBind = source.Cancel, SortingPriority = -i };
                if (source.OnChosen != null) choice.OnChosen.AddListener(() => source.OnChosen());
                dialogue.Lines[lines.Length - 1].persistentChoices.Add(choice);
            }

            dialogue.OnDialogueEnd.AddListener(() =>
            {
                try { onEnd?.Invoke(); }
                catch (Exception e) { ModLog.Write("After dialogue: " + e); }
                UnityEngine.Object.Destroy(dialogue);
            });
            dialogue.Play();
        }
    }
}
