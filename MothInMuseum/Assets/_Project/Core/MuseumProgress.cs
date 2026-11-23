using System;

namespace MothInMuseum.Core
{
    public readonly struct HallRecord
    {
        public int Steps { get; }
        public int Stars { get; }
        public int Points { get; }
        public bool IsValid => Steps > 0 && Stars >= 1 && Stars <= 3 && Points >= 0;

        public HallRecord(int steps, int stars, int points)
        {
            Steps = steps;
            Stars = stars;
            Points = points;
        }

        public HallRecord(HallResult result) : this(result.Steps, result.Stars, result.Points) { }
    }

    public sealed class MuseumProgress
    {
        private readonly HallRecord[] _records;

        public int LevelCount { get; }
        public int Completed { get; private set; }
        public int Unlocked => Math.Min(LevelCount, Completed + 1);

        public MuseumProgress(int levelCount, int completed)
        {
            if (levelCount < 1) throw new ArgumentOutOfRangeException(nameof(levelCount));
            LevelCount = levelCount;
            Completed = Math.Max(0, Math.Min(completed, levelCount));
            _records = new HallRecord[levelCount];
        }

        public bool CanEnter(int level) => level >= 1 && level <= Unlocked;

        public bool Complete(int level)
        {
            if (!CanEnter(level) || level != Completed + 1) return false;
            Completed = level;
            return true;
        }

        public bool TryGetBest(int level, out HallRecord record)
        {
            record = level >= 1 && level <= Completed ? _records[level - 1] : default;
            return record.IsValid;
        }

        public bool RecordBest(int level, HallRecord record)
        {
            if (level < 1 || level > Completed || !record.IsValid) return false;
            if (TryGetBest(level, out var best) && best.Steps <= record.Steps) return false;
            _records[level - 1] = record;
            return true;
        }
    }
}
