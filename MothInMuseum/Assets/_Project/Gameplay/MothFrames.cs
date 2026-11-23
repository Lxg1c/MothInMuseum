using UnityEngine;

namespace MothInMuseum.Gameplay
{
    internal static class MothFrames
    {
        private static readonly int[] FlightPoses = { 0, 1, 2, 1 };
        private static Texture2D[] _frames;

        public static Texture2D At(int step)
        {
            _frames ??= new[]
            {
                Resources.Load<Texture2D>("Slice/MothUp"),
                Resources.Load<Texture2D>("Slice/MothMid"),
                Resources.Load<Texture2D>("Slice/MothDown")
            };
            return _frames[FlightPoses[(step / 4) % FlightPoses.Length]] ?? Resources.Load<Texture2D>("Slice/Moth");
        }
    }
}
