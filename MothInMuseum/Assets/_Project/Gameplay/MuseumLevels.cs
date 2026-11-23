using System;
using MothInMuseum.Core;
using UnityEngine;

namespace MothInMuseum.Gameplay
{
    internal sealed class MuseumLevel
    {
        public string Name { get; }
        public string EnglishName { get; }
        public string Backdrop { get; }
        public HallLayout Layout { get; }
        public bool IsExit { get; }

        public MuseumLevel(string name, string englishName, string backdrop, HallLayout layout, bool isExit = false)
        {
            Name = name;
            EnglishName = englishName;
            Backdrop = backdrop;
            Layout = layout;
            IsExit = isExit;
        }

        public string DisplayName(bool english) => english ? EnglishName : Name;
    }

    internal static class MuseumLevels
    {
        [Serializable]
        private sealed class Documents
        {
            public LevelDocument[] levels = Array.Empty<LevelDocument>();
        }

        [Serializable]
        private sealed class LevelDocument
        {
            public string name = "";
            public string englishName = "";
            public string backdrop = "";
            public HallConfig layout = new HallConfig();
        }

        public static MuseumLevel[] Load(HallLayout first)
        {
            var config = Resources.Load<TextAsset>("MuseumLevels");
            var documents = JsonUtility.FromJson<Documents>(config.text);
            var levels = new MuseumLevel[documents.levels.Length + 1];
            levels[0] = new MuseumLevel("Зал витрин", "Exhibit Hall", "ExhibitHall", first);
            for (var i = 0; i < documents.levels.Length; i++)
            {
                var level = documents.levels[i];
                levels[i + 1] = new MuseumLevel(level.name, level.englishName, level.backdrop,
                    new HallLayout(level.layout), i + 2 == levels.Length);
            }
            return levels;
        }
    }
}

