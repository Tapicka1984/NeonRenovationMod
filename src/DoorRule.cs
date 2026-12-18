namespace NeonRenovationMod
{
    internal class DoorRule
    {
        private bool letIn;

        public bool StoryChosen;
        public bool Closed { get; private set; }

        public bool Update(bool inside, bool inDoorway, bool far, bool asks)
        {
            if (far || inside && !inDoorway) StoryChosen = false;
            if (inside || StoryChosen) letIn = true;
            else if (!inDoorway) letIn = false;

            bool close = asks && !letIn;
            if (close == Closed) return false;
            Closed = close;
            return true;
        }
    }
}
