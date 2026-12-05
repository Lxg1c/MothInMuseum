using System;
using System.Collections.Generic;
using System.Globalization;
using MothInMuseum.Core;

namespace MothInMuseum.Gameplay
{
    internal sealed class MuseumText
    {
        private static readonly Dictionary<string, (string Russian, string English)> Phrases =
            new Dictionary<string, (string Russian, string English)>(StringComparer.Ordinal)
            {
                ["title"] = ("Моль в музее", "Moth in the Museum"),
                ["subtitle"] = ("Когда музей засыпает, свет указывает дорогу домой.", "When the museum falls asleep, light points the way home."),
                ["new"] = ("Новая игра", "New Game"),
                ["continue"] = ("Продолжить", "Continue"),
                ["settings"] = ("Настройки", "Settings"),
                ["restart"] = ("Перезапустить уровень", "Restart Level"),
                ["restartHint"] = ("R — начать заново", "R — restart level"),
                ["exit"] = ("Выйти из игры", "Quit Game"),
                ["language"] = ("Язык", "Language"),
                ["music"] = ("Музыка", "Music"),
                ["effects"] = ("Звуки", "Sound Effects"),
                ["halls"] = ("Залы музея", "Museum Halls"),
                ["playHall"] = ("Играть", "Play"),
                ["bestRun"] = ("Самое быстрое прохождение", "Fastest Run"),
                ["recordTime"] = ("Время", "Time"),
                ["recordStars"] = ("Звёзды", "Stars"),
                ["recordPoints"] = ("Очки", "Points"),
                ["completed"] = ("Пройден", "Complete"),
                ["unlocked"] = ("Открыт", "Unlocked"),
                ["locked"] = ("Закрыт", "Locked"),
                ["back"] = ("Назад", "Back"),
                ["level"] = ("Уровень", "Level"),
                ["goal"] = ("Выберись из музея", "Escape the museum"),
                ["pause"] = ("Пауза", "Pause"),
                ["won"] = ("Моль выбралась!", "The moth escaped!"),
                ["main"] = ("Выйти в главное меню", "Return to Main Menu"),
                ["lamp1Range"] = ("Обычная лампа притягивает моль внутри своего радиуса", "An ordinary lamp attracts the moth within its radius"),
                ["lamp2"] = ("Лампа с таймером", "Timed lamp"),
                ["lamp3"] = ("Прожектор", "Spotlight"),
                ["shutterOpen"] = ("Луч открыт", "Beam open"),
                ["shutterClosed"] = ("Заслонка закрыта", "Shutter closed"),
                ["glass"] = ("Стеклянная перегородка", "Glass partition"),
                ["glassStopsWind"] = ("Стекло задерживает поток воздуха", "Glass blocks the airflow"),
                ["wall"] = ("Стена. Моль огибает её", "Wall. The moth flies around it"),
                ["wallStopsWind"] = ("Стена укрывает от воздушного потока", "The wall shelters the moth from the wind"),
                ["hallWon"] = ("Зал пройден", "Hall cleared"),
                ["nextHall"] = ("Следующий зал", "Next hall"),
                ["starFound"] = ("Звёздочка найдена", "Collectible found"),
                ["starMissed"] = ("Звёздочка пропущена", "Collectible missed"),
                ["timeResult"] = ("Время / цель", "Time / goal"),
                ["scoreUnit"] = ("очков", "points"),
                ["lessonTitle1"] = ("Три лампы и стена", "Three lamps and a wall"),
                ["lessonBody1"] = ("Нажимай цифру лампы или щёлкай по ней. Метка показывает, что моль в радиусе. Передай её следующей лампе и облети стену.", "Press the lamp number or click it. The mark shows when the moth is in range. Switch lights to guide it around the wall."),
                ["lessonTitle2"] = ("Лампа с таймером", "The timed lamp"),
                ["lessonBody2"] = ("У лампы 2 виден отсчёт. Прежде чем она погаснет, включи следующий свет и погаси 2, когда моль войдёт в радиус цели.", "Lamp 2 shows a countdown. Turn on the next light, then turn off 2 once the moth is in range."),
                ["lessonTitle3"] = ("Поток, укрытие и луч", "Airflow, shelter and beam"),
                ["lessonBody3"] = ("Поток несёт моль влево. За стеной затишье. Оттуда прожектор подхватит моль, когда она внутри конуса.", "Air carries the moth left. The wall shelters it. From there the spotlight can catch the moth inside its beam."),
                ["lessonTitle4"] = ("Фонарь на рельсе", "The rail lantern"),
                ["lessonBody4"] = ("Включи лампу 2 на ходу. Когда фонарь подвезёт моль к конусу прожектора, передай её лучу.", "Switch on lamp 2 while it moves. Let it carry the moth into the spotlight beam, then change lights."),
                ["lessonDone"] = ("Понятно", "Got it"),
                ["seconds"] = ("с", "s"),
                ["window"] = ("Окно", "Window"),
            };

        public bool English { get; set; }

        public MuseumText(bool english) => English = english;

        public string RecordTime(int steps)
        {
            var culture = CultureInfo.GetCultureInfo(English ? "en-US" : "ru-RU");
            return (steps / (double)HallLayout.StepsPerSecond).ToString("0.00", culture) + " " + Get("seconds");
        }

        public string Get(string key)
        {
            var phrase = Phrases[key];
            return English ? phrase.English : phrase.Russian;
        }
    }
}
