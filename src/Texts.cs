using System.Collections.Generic;

namespace NeonRenovationMod
{
    internal static class Texts
    {
        public const string Company = "Home & Glow Renovations";
        public const string LetterTitle = "<color=#5CC8FF>Home & Glow:</color> Renovate your flat";
        public const string LetterNotice = "<b><color=#5CC8FF>New mail:</color></b> a renovation offer. Check the mailbox by your door.";

        public static string[] Letter(int flats, string hours) => new[]
        {
            "<i>Dear Zoey Madison! Same four walls, same leaking tap, same view of the neighbour's laundry? " + Company + " can fix that.</i>",
            "<i>Pick one of our " + flats + " homes, pay once, and " + hours + " later you move in. Furnished, cleaned and cat friendly.</i>",
            "<i>Open the catalogue to compare the homes or walk through the show flats. Your old flat stays exactly as it is.</i>"
        };

        public static string[] LetterAgain(List<string> homes, bool all) => new[]
        {
            "<i>Dear Zoey Madison! " + (all
                ? "You now own every home we have. Our workers named a cement mixer after you."
                : "We hope you enjoy your " + (homes.Count > 2 ? homes.Count + " homes" : string.Join(" and your ", homes))
                    + ". Room for one more? Every home you buy stays yours.") + "</i>"
        };

        public static string[] LetterBusy(string home, string time) => new[]
        {
            "<i>Dear Zoey Madison! Work on your " + home + " is going well. Ready in " + time + ". Please don't feed the workers.</i>"
        };

        public const string OpenCatalogue = "Open the catalogue";
        public const string Later = "Maybe later";
        public const string Close = "Close";

        public const string DoorQuestion = "<i>Home. Which one, though?</i>";
        public const string StoryHome = "Enter story home";
        public const string StoryHomeMission = "Enter story home <color=#FFD54A>(mission)</color>";
        public static string NewHome(string name) => "Enter new home <color=#5CC8FF>(" + name + ")</color>";
        public static string NewHomeBusy(string name, string time) => "Enter new home <color=#9A9A9A>(" + name + ", ready in " + time + ")</color>";
        public const string StayOutside = "Stay outside";

        public const string WorkerName = "Worker";
        public static string[] WorkZone(string time) => new[] { "Whoa, no. This is a work zone. Come back in " + time + "." };
        public static string[] WorkerTalk(int worker, string time) => worker == 0
            ? new[]
            {
                "Work zone, miss. Your new place needs another " + time + ".",
                "The old flat is fine, go right in. We don't touch that one."
            }
            : new[]
            {
                "Careful, the paint is still wet. Everything in there is still wet.",
                "Give us " + time + ". Then it's all yours."
            };
        public static string WorkerBark(string time) => "Work zone! Ready in " + time + ".";
        public const string WorkerDone = "All done, miss. Enjoy!";

        public static string Started(string name, string time) => "<b><color=#5CC8FF>" + name + "</color></b> is being built. Ready in " + time + ".";
        public static string Ready(string name) => "<b><color=#5CC8FF>Your new home is ready!</color></b> " + name + " is waiting behind your door.";
        public static string Welcome(string name) => "<b><color=#FFE7B8>" + name + "</color></b>, home.";

        public const string FlatMissing = "The key doesn't fit anymore... (Neon Renovation Mod: the folder of this flat is missing.)";
        public const string SpritesMissing = "The furniture hasn't arrived yet... (Neon Renovation Mod: run get_sprites.bat in the mod folder first.)";

        public const string SleepQuestion = "Go to sleep until morning?";
        public const string SleepYes = "Sleep";
        public const string SleepNo = "Not yet";
        public const string WokeUp = "Mmh... I could get used to this bed.";
    }
}
