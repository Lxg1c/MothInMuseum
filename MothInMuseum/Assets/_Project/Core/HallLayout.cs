using System;
using System.Collections.Generic;

namespace MothInMuseum.Core
{
    [Flags]
    public enum Lamps
    {
        None = 0,
        Ordinary = 1,
        Timed = 2,
        Spotlight = 4,
        All = Ordinary | Timed | Spotlight
    }

    public enum FlightTarget { None, Ordinary, Timed, Spotlight }

    public enum LampKind { Ordinary, Timed, Spotlight }

    public readonly struct HallPoint
    {
        public double X { get; }
        public double Y { get; }
        public double LengthSquared => X * X + Y * Y;

        public HallPoint(double x, double y)
        {
            X = x;
            Y = y;
        }

        public static HallPoint operator +(HallPoint a, HallPoint b) => new HallPoint(a.X + b.X, a.Y + b.Y);
        public static HallPoint operator -(HallPoint a, HallPoint b) => new HallPoint(a.X - b.X, a.Y - b.Y);
        public static HallPoint operator *(HallPoint value, double scale) => new HallPoint(value.X * scale, value.Y * scale);
    }

    public readonly struct HallArea
    {
        public double Left { get; }
        public double Top { get; }
        public double Right { get; }
        public double Bottom { get; }

        public HallArea(double left, double top, double right, double bottom)
        {
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
        }

        public bool Contains(HallPoint point) =>
            point.X >= Left && point.X <= Right && point.Y >= Top && point.Y <= Bottom;
    }

    [Serializable]
    public sealed class HallConfig
    {
        [Serializable]
        public struct Point
        {
            public double x, y;
            public HallPoint ToPoint() => new HallPoint(x, y);
        }

        [Serializable]
        public struct Area
        {
            public double left, top, right, bottom;
            public HallArea ToArea() => new HallArea(left, top, right, bottom);
        }

        [Serializable]
        public struct Light
        {
            public string type;
            public Point position, travel, axis;
            public double range, duration, angle;
            public int period, shutterOpen, shutterClosed;
            public bool startsLit;
        }

        public double width, height;
        public Area flightBounds, windArea, moonArea;
        public Point mothStart, lamp1, lamp2, lamp3, exit;
        public int litAtStart;
        public double speed, acceleration, timerSeconds, beamRange, beamHalfAngle, windSpeed, landingRadius;
        public int windEnterSteps, windLeaveSteps;
        public double ordinaryRange, timedRange;
        public Point timedTravel, beamAxis, collectible;
        public double parSeconds;
        public int timedPeriodSteps, availableLamps;
        public Area[] glassPanels, walls;
        public Light[] lights;
        public int[] demoSteps, demoLights;
        public int demoFrom, demoTo, layoutRevision;
        public int shutterOpenSteps, shutterClosedSteps;
        public bool edgePassage, searchInDark, mirror, passageTop, passageLeft;
    }

    public sealed class HallLamp
    {
        public LampKind Kind { get; }
        public HallPoint Anchor { get; }
        public HallPoint Travel { get; }
        public HallPoint Axis { get; }
        public double Range { get; }
        public double HalfAngle { get; }
        public int TimerSteps { get; }
        public int Period { get; }
        public int ShutterOpenSteps { get; }
        public int ShutterClosedSteps { get; }
        public bool StartsLit { get; }
        public bool Available { get; }
        private readonly double _cosine;

        internal HallLamp(HallConfig.Light config, bool available = true)
        {
            Kind = config.type switch
            {
                "ordinary" => LampKind.Ordinary,
                "timed" => LampKind.Timed,
                "spotlight" => LampKind.Spotlight,
                _ => throw new ArgumentException("Неизвестный тип лампы.")
            };
            Anchor = config.position.ToPoint();
            Travel = config.travel.ToPoint();
            var axis = config.axis.ToPoint();
            Axis = axis.LengthSquared > 0 ? axis * (1 / Math.Sqrt(axis.LengthSquared)) : new HallPoint(-1, 0);
            if (config.range < 0 || double.IsNaN(config.range) ||
                Kind == LampKind.Spotlight && (!(config.range > 0) || double.IsInfinity(config.range) ||
                    !(config.angle > 0) || config.angle >= 90))
                throw new ArgumentException("Некорректная зона света.");
            Range = config.range == 0 ? double.PositiveInfinity : config.range;
            HalfAngle = config.angle;
            _cosine = Math.Cos(HalfAngle * Math.PI / 180);
            if (Kind == LampKind.Timed && (!(config.duration > 0) || config.startsLit))
                throw new ArgumentException("Лампа с таймером начинает погашенной и требует длительности.");
            TimerSteps = Kind == LampKind.Timed ? checked((int)Math.Ceiling(config.duration * HallLayout.StepsPerSecond)) : 0;
            Period = config.period;
            if (Period < 0 || (Period == 0) != (Travel.LengthSquared == 0))
                throw new ArgumentException("Для движения лампы нужны смещение и период.");
            ShutterOpenSteps = config.shutterOpen;
            ShutterClosedSteps = config.shutterClosed;
            if (ShutterOpenSteps < 0 || ShutterClosedSteps < 0 || (ShutterOpenSteps == 0) != (ShutterClosedSteps == 0))
                throw new ArgumentException("Для заслонки нужны положительные длительности обоих состояний.");
            StartsLit = config.startsLit;
            Available = available;
        }

        public HallPoint PositionAt(int step) => Period == 0 ? Anchor :
            Anchor - Travel * Math.Cos((double)(step % Period) / Period * (2 * Math.PI));

        public bool IsOpen(int step) =>
            ShutterOpenSteps == 0 || step % (ShutterOpenSteps + ShutterClosedSteps) < ShutterOpenSteps;

        public bool Reaches(HallPoint point, int step)
        {
            var relative = point - PositionAt(step);
            var squared = relative.LengthSquared;
            if (squared > Range * Range) return false;
            return Kind != LampKind.Spotlight || IsOpen(step) &&
                relative.X * Axis.X + relative.Y * Axis.Y >= Math.Sqrt(squared) * _cosine;
        }
    }

    public sealed class HallLayout
    {
        public const int StepsPerSecond = 60;
        public const double StepSeconds = 1d / StepsPerSecond;

        public double Width { get; }
        public double Height { get; }
        public HallArea FlightBounds { get; }
        public HallArea WindArea { get; }
        public HallArea MoonArea { get; }
        public HallPoint Start { get; }
        public HallPoint Lamp1 { get; }
        public HallPoint Lamp2 { get; }
        public HallPoint Lamp3 { get; }
        public HallPoint Exit { get; }
        public Lamps LitAtStart { get; }
        public double Speed { get; }
        public double Acceleration { get; }
        public int TimerSteps { get; }
        public double BeamRange { get; }
        public double BeamHalfAngle { get; }
        public HallPoint BeamAxis { get; }
        public HallPoint Collectible { get; }
        public int ParSteps { get; }
        public double WindSpeed { get; }
        public bool HasWind => WindSpeed > 0;
        public double LandingRadius { get; }
        public int WindEnterSteps { get; }
        public int WindLeaveSteps { get; }
        public double OrdinaryRange { get; }
        public double TimedRange { get; }
        public HallPoint TimedTravel { get; }
        public int TimedPeriodSteps { get; }
        public Lamps AvailableLamps { get; }
        public IReadOnlyList<HallArea> GlassPanels { get; }
        public IReadOnlyList<HallArea> Walls { get; }
        public IReadOnlyList<HallArea> Barriers { get; }
        public IReadOnlyList<HallLamp> Lights { get; }
        public IReadOnlyList<int> DemoSteps { get; }
        public IReadOnlyList<int> DemoLights { get; }
        public int DemoFrom { get; }
        public int DemoTo { get; }
        public int LayoutRevision { get; }
        public int ShutterOpenSteps { get; }
        public int ShutterClosedSteps { get; }
        public bool EdgePassage { get; }
        public bool SearchInDark { get; }
        public bool Mirror { get; }
        public bool PassageTop { get; }
        public bool PassageLeft { get; }
        private readonly double _beamCosine;

        public HallLayout(HallConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            Width = Positive(config.width, nameof(config.width));
            Height = Positive(config.height, nameof(config.height));
            var room = new HallArea(0, 0, Width, Height);
            FlightBounds = config.flightBounds.ToArea();
            WindArea = config.windArea.ToArea();
            MoonArea = config.moonArea.ToArea();
            if (!IsAreaInside(FlightBounds, room) || !IsAreaInside(WindArea, room) || !IsAreaInside(MoonArea, room))
                throw new ArgumentException("Границы полёта, ветра и лунной зоны должны лежать внутри зала.");

            Start = config.mothStart.ToPoint();
            Lamp1 = config.lamp1.ToPoint();
            Lamp2 = config.lamp2.ToPoint();
            Lamp3 = config.lamp3.ToPoint();
            Exit = config.exit.ToPoint();
            LitAtStart = (Lamps)config.litAtStart;
            AvailableLamps = config.availableLamps == 0 ? Lamps.All : (Lamps)config.availableLamps;
            if ((AvailableLamps & ~Lamps.All) != 0 || (LitAtStart & ~AvailableLamps) != 0 ||
                (LitAtStart & Lamps.Timed) != 0)
                throw new ArgumentException("Начальное состояние ламп задано неверно. Лампа с таймером начинает погашенной.");

            Speed = Positive(config.speed, nameof(config.speed));
            Acceleration = Positive(config.acceleration, nameof(config.acceleration));
            WindSpeed = config.windSpeed == 0 ? 0 : Positive(config.windSpeed, nameof(config.windSpeed));
            if (HasWind && WindSpeed <= Speed) throw new ArgumentException("Поток должен быть сильнее собственного полёта.");

            var legacy = config.lights == null || config.lights.Length == 0;
            var timerSeconds = legacy ? Positive(config.timerSeconds, nameof(config.timerSeconds)) : Math.Max(1, config.timerSeconds);
            TimerSteps = checked((int)Math.Ceiling(timerSeconds * StepsPerSecond));
            BeamRange = legacy ? Positive(config.beamRange, nameof(config.beamRange)) : Math.Max(1, config.beamRange);
            BeamHalfAngle = legacy ? Positive(config.beamHalfAngle, nameof(config.beamHalfAngle)) : Math.Max(1, config.beamHalfAngle);
            if (BeamHalfAngle >= 90) throw new ArgumentException("Половина угла луча должна быть меньше 90°.");
            _beamCosine = Math.Cos(BeamHalfAngle * Math.PI / 180);
            var axis = config.beamAxis.ToPoint();
            BeamAxis = axis.LengthSquared > 0 ? axis * (1 / Math.Sqrt(axis.LengthSquared)) : new HallPoint(-1, 0);
            Collectible = config.collectible.ToPoint();
            ParSteps = config.parSeconds == 0 ? 0 : checked((int)Math.Ceiling(Positive(config.parSeconds, nameof(config.parSeconds)) * StepsPerSecond));
            if (ParSteps > 0 && !FlightBounds.Contains(Collectible))
                throw new ArgumentException("Звезда должна находиться внутри зала.");
            LandingRadius = Positive(config.landingRadius, nameof(config.landingRadius));
            OrdinaryRange = config.ordinaryRange == 0 ? double.PositiveInfinity : Positive(config.ordinaryRange, nameof(config.ordinaryRange));
            TimedRange = config.timedRange == 0 ? double.PositiveInfinity : Positive(config.timedRange, nameof(config.timedRange));
            TimedTravel = config.timedTravel.ToPoint();
            TimedPeriodSteps = config.timedPeriodSteps;
            if (TimedPeriodSteps < 0 || (TimedPeriodSteps == 0) != (TimedTravel.LengthSquared == 0))
                throw new ArgumentException("Для движения лампы нужны смещение и период.");
            GlassPanels = Array.ConvertAll(config.glassPanels ?? Array.Empty<HallConfig.Area>(), area => area.ToArea());
            Walls = Array.ConvertAll(config.walls ?? Array.Empty<HallConfig.Area>(), area => area.ToArea());
            var barriers = new List<HallArea>(GlassPanels);
            barriers.AddRange(Walls);
            Barriers = barriers.AsReadOnly();
            foreach (var panel in Barriers)
            {
                if (!IsAreaInside(panel, FlightBounds) || panel.Contains(Start) ||
                    panel.Contains(Exit))
                    throw new ArgumentException("Препятствие должно быть внутри зала и не перекрывать старт или выход.");
            }
            ShutterOpenSteps = config.shutterOpenSteps;
            ShutterClosedSteps = config.shutterClosedSteps;
            if (ShutterOpenSteps < 0 || ShutterClosedSteps < 0 || (ShutterOpenSteps == 0) != (ShutterClosedSteps == 0))
                throw new ArgumentException("Для заслонки нужны положительные длительности обоих состояний.");
            EdgePassage = config.edgePassage;
            Mirror = config.mirror;
            PassageTop = config.passageTop;
            PassageLeft = config.passageLeft;
            SearchInDark = config.searchInDark;
            WindEnterSteps = config.windEnterSteps;
            WindLeaveSteps = config.windLeaveSteps;
            if (WindEnterSteps < 1 || WindLeaveSteps < 1) throw new ArgumentException("Задержки ветра должны быть положительными.");

            if (!FlightBounds.Contains(Start)) throw new ArgumentException("Старт должен быть внутри зала.");
            Lights = legacy ? new[]
            {
                new HallLamp(new HallConfig.Light { type = "ordinary", position = config.lamp1,
                    range = config.ordinaryRange, startsLit = (LitAtStart & Lamps.Ordinary) != 0 }, (AvailableLamps & Lamps.Ordinary) != 0),
                new HallLamp(new HallConfig.Light { type = "timed", position = config.lamp2, range = config.timedRange,
                    duration = config.timerSeconds, travel = config.timedTravel, period = config.timedPeriodSteps }, (AvailableLamps & Lamps.Timed) != 0),
                new HallLamp(new HallConfig.Light { type = "spotlight", position = config.lamp3, range = config.beamRange,
                    angle = config.beamHalfAngle, axis = config.beamAxis, shutterOpen = config.shutterOpenSteps,
                    shutterClosed = config.shutterClosedSteps, startsLit = (LitAtStart & Lamps.Spotlight) != 0 }, (AvailableLamps & Lamps.Spotlight) != 0)
            } : Array.ConvertAll(config.lights, lamp => new HallLamp(lamp));
            foreach (var lamp in Lights)
            {
                if (!ValidLanding(lamp.Anchor) || !ValidLanding(lamp.Anchor - lamp.Travel) || !ValidLanding(lamp.Anchor + lamp.Travel))
                    throw new ArgumentException("Лампы и концы рельсов должны находиться в свободной зоне зала.");
            }
            DemoSteps = config.demoSteps ?? Array.Empty<int>();
            DemoLights = config.demoLights ?? Array.Empty<int>();
            DemoFrom = config.demoFrom;
            DemoTo = config.demoTo;
            LayoutRevision = config.layoutRevision;
            if (DemoSteps.Count != DemoLights.Count || DemoFrom < 0 ||
                (DemoTo != 0 && DemoTo <= DemoFrom) || (DemoTo == 0 && DemoSteps.Count != 0))
                throw new ArgumentException("В записи показа не совпадают шаги и лампы.");
            for (var index = 0; index < DemoSteps.Count; index++)
                if (DemoSteps[index] < 0 || DemoSteps[index] >= DemoTo ||
                    (index > 0 && DemoSteps[index] <= DemoSteps[index - 1]) ||
                    DemoLights[index] < 1 || DemoLights[index] > Lights.Count)
                    throw new ArgumentException("Показ должен использовать существующие лампы и возрастающие шаги.");
            if (!FlightBounds.Contains(Exit) || !MoonArea.Contains(Exit))
                throw new ArgumentException("Точка окна должна лежать в лунной области и в границах полёта.");
        }

        public bool IsInSpotlight(HallPoint point)
        {
            var relative = point - Lamp3;
            var distance = Math.Sqrt(relative.LengthSquared);
            return distance <= BeamRange &&
                relative.X * BeamAxis.X + relative.Y * BeamAxis.Y >= distance * _beamCosine;
        }

        public HallPoint ToScreen(HallPoint point) => Mirror ? new HallPoint(Width - point.X, point.Y) : point;

        public bool IsShutterOpen(int step) =>
            ShutterOpenSteps == 0 || step % (ShutterOpenSteps + ShutterClosedSteps) < ShutterOpenSteps;

        public HallPoint PositionOf(FlightTarget target, int step = 0)
        {
            switch (target)
            {
                case FlightTarget.Ordinary: return Lamp1;
                case FlightTarget.Timed:
                    if (TimedPeriodSteps == 0) return Lamp2;
                    var phase = (double)(step % TimedPeriodSteps) / TimedPeriodSteps * (2 * Math.PI);
                    return Lamp2 - TimedTravel * Math.Cos(phase);
                case FlightTarget.Spotlight: return Lamp3;
                default: throw new ArgumentOutOfRangeException(nameof(target));
            }
        }

        public double WindLeftAt(double y) => WindLeftAt(y, y);

        public double WindLeftAt(double top, double bottom)
        {
            var left = WindArea.Left;
            foreach (var panel in Barriers)
            {
                if (bottom >= panel.Top && top <= panel.Bottom && panel.Left < WindArea.Right && panel.Right > left)
                    left = Math.Min(panel.Right, WindArea.Right);
            }
            return left;
        }

        public bool IsInWind(HallPoint point) =>
            HasWind && WindArea.Contains(point) && WindLeftAt(point.Y) < WindArea.Right &&
            point.X >= WindLeftAt(point.Y);

        private bool ValidLanding(HallPoint point)
        {
            if (!FlightBounds.Contains(point) || IsInWind(point)) return false;
            foreach (var area in Barriers)
                if (area.Contains(point)) return false;
            return true;
        }

        private static bool IsAreaInside(HallArea area, HallArea room) =>
            area.Left < area.Right && area.Top < area.Bottom &&
            room.Contains(new HallPoint(area.Left, area.Top)) && room.Contains(new HallPoint(area.Right, area.Bottom));

        private static double Positive(double value, string name)
        {
            if (!(value > 0) || double.IsInfinity(value)) throw new ArgumentOutOfRangeException(name);
            return value;
        }
    }
}
