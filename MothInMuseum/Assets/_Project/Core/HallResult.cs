namespace MothInMuseum.Core
{
    public readonly struct HallResult
    {
        public int Steps { get; }
        public int ParSteps { get; }
        public bool Found { get; }
        public bool Fast => ParSteps > 0 && Steps <= ParSteps;
        public int Stars => 1 + (Found ? 1 : 0) + (Fast ? 1 : 0);
        public int Points => 100 + (Found ? 50 : 0) + (Fast ? 25 : 0);

        public HallResult(int steps, int parSteps, bool found)
        {
            Steps = steps;
            ParSteps = parSteps;
            Found = found;
        }
    }
}
