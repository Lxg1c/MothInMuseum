using System;
using System.Collections.Generic;
using System.Linq;

namespace MothInMuseum.Core
{
    public enum AttemptState { Flying, Paused, Departing, Won }

    public sealed class HallSimulation
    {
        public const int DepartureSteps = 45;
        public const int WindowPassStep = 30;

        private readonly HallLayout _layout;
        private readonly bool[] _lit;
        private readonly int[] _lampOffSteps;
        private readonly int[] _lampPulseSteps;
        private int _lastProcessedStep;
        private int _stepsInsideWind;
        private int _stepsOutsideWind;
        private HallPoint _departureStart;
        private int _departureStep;
        private int _darkStartStep;
        private HallPoint _darkAnchor;

        public int NextStep { get; private set; }
        public HallPoint Position { get; private set; }
        public HallPoint Velocity { get; private set; }
        public Lamps Lit => (_lit.Length > 0 && _lit[0] ? Lamps.Ordinary : Lamps.None) |
            (_lit.Length > 1 && _lit[1] ? Lamps.Timed : Lamps.None) |
            (_lit.Length > 2 && _lit[2] ? Lamps.Spotlight : Lamps.None);
        public int TargetIndex { get; private set; }
        public FlightTarget Target => TargetIndex < 0 ? FlightTarget.None : _layout.Lights[TargetIndex].Kind switch
        {
            LampKind.Ordinary => FlightTarget.Ordinary,
            LampKind.Timed => FlightTarget.Timed,
            _ => FlightTarget.Spotlight
        };
        public AttemptState State { get; private set; }
        public bool InWind { get; private set; }
        public bool WindEmphasis { get; private set; }
        public int TimerStepsRemaining => _lit.Length > 1 ? Remaining(1) : 0;
        public double TimerFraction => (double)TimerStepsRemaining / _layout.TimerSteps;
        public int DepartureStep => _departureStep;
        public bool ShutterOpen => _layout.IsShutterOpen(_lastProcessedStep);
        public HallPoint TimedLampPosition => _layout.PositionOf(FlightTarget.Timed, _lastProcessedStep);
        public bool CollectedStar { get; private set; }
        public int CollectStep { get; private set; }
        public bool LightsChanged { get; private set; }
        public bool ShutterChanged { get; private set; }
        public HallResult Result => new HallResult(NextStep, _layout.ParSteps, CollectedStar);

        public HallSimulation(HallLayout layout)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _lit = new bool[layout.Lights.Count];
            _lampOffSteps = new int[layout.Lights.Count];
            _lampPulseSteps = new int[layout.Lights.Count];
            Restart();
        }

        public void Restart()
        {
            Position = _layout.Start;
            Velocity = default;
            for (var index = 0; index < _lit.Length; index++)
            {
                var lamp = _layout.Lights[index];
                _lit[index] = lamp.Available && lamp.StartsLit;
                _lampOffSteps[index] = 0;
                _lampPulseSteps[index] = -60;
            }
            State = AttemptState.Flying;
            NextStep = 0;
            _lastProcessedStep = 0;
            _stepsInsideWind = 0;
            _stepsOutsideWind = 0;
            _departureStep = 0;
            _darkStartStep = -1;
            CollectedStar = false;
            CollectStep = -60;
            LightsChanged = false;
            ShutterChanged = false;
            _departureStart = default;
            InWind = _layout.IsInWind(Position);
            WindEmphasis = false;
            TargetIndex = SelectTarget();
            if (_layout.MoonArea.Contains(Position)) BeginDeparture();
        }

        public void Pause()
        {
            if (State == AttemptState.Flying) State = AttemptState.Paused;
        }

        public void Resume()
        {
            if (State == AttemptState.Paused) State = AttemptState.Flying;
        }

        public bool IsLit(int index) => _lit[index];
        public bool IsOpen(int index) => _layout.Lights[index].IsOpen(_lastProcessedStep);
        public HallPoint LampPosition(int index) => _layout.Lights[index].PositionAt(_lastProcessedStep);
        public int Remaining(int index) => IsLit(index) ? Math.Max(0, _lampOffSteps[index] - _lastProcessedStep) : 0;
        public double Pulse(int index) => Math.Max(0, 1 - (NextStep - _lampPulseSteps[index]) / 40d);
        public bool CanReach(int index) => _layout.Lights[index].Reaches(Position, _lastProcessedStep);

        public void Step(Lamps toggles = Lamps.None) => StepCore(null, (int)toggles);
        public void StepLights(IReadOnlyCollection<int> toggles) => StepCore(toggles, 0);

        private void StepCore(IReadOnlyCollection<int> toggles, int legacyMask)
        {
            LightsChanged = false;
            ShutterChanged = false;
            if (State == AttemptState.Departing)
            {
                AdvanceDeparture();
                return;
            }
            if (State != AttemptState.Flying) return;

            var previousStep = _lastProcessedStep;
            _lastProcessedStep = NextStep;
            var anyLight = false;
            for (var index = 0; index < _lit.Length; index++)
            {
                var lamp = _layout.Lights[index];
                if (!lamp.Available) continue;
                var previousLight = _lit[index];
                if (lamp.Kind == LampKind.Timed && _lit[index] && NextStep >= _lampOffSteps[index])
                    _lit[index] = false;
                var toggled = toggles?.Contains(index) ?? (index < 3 && (legacyMask & (1 << index)) != 0);
                if (toggled)
                {
                    _lit[index] = !_lit[index];
                    _lampPulseSteps[index] = NextStep;
                    if (_lit[index] && lamp.Kind == LampKind.Timed) _lampOffSteps[index] = NextStep + lamp.TimerSteps;
                }
                LightsChanged |= toggled || previousLight != _lit[index];
                ShutterChanged |= _lit[index] && lamp.IsOpen(previousStep) != lamp.IsOpen(NextStep);
                anyLight |= _lit[index];
            }

            TargetIndex = SelectTarget();
            UpdateWind();
            if (anyLight) _darkStartStep = -1;
            var previous = Position;
            AdvanceFlight(anyLight);
            CheckCollectible(previous);
            NextStep++;
            if (_layout.MoonArea.Contains(Position)) BeginDeparture();
        }

        private void CheckCollectible(HallPoint previous)
        {
            if (_layout.ParSteps == 0 || CollectedStar) return;
            var motion = Position - previous;
            var offset = _layout.Collectible - previous;
            var distanceSquared = motion.LengthSquared;
            var t = distanceSquared > 0 ? Math.Max(0, Math.Min(1,
                (offset.X * motion.X + offset.Y * motion.Y) / distanceSquared)) : 0;
            CollectedStar = (offset - motion * t).LengthSquared <= 19 * 19;
            if (CollectedStar) CollectStep = NextStep;
        }

        private void BeginDeparture()
        {
            State = AttemptState.Departing;
            _departureStart = Position;
            Velocity = default;
            TargetIndex = -1;
        }

        private void AdvanceDeparture()
        {
            var step = ++_departureStep;
            var exit = _layout.Exit;
            if (_layout.EdgePassage)
            {
                var progress = (double)step / DepartureSteps;
                var curve = progress * progress * (3 - 2 * progress);
                Position = _layout.PassageTop
                    ? new HallPoint(_departureStart.X + (exit.X - _departureStart.X) * curve,
                        _departureStart.Y + (-54 - _departureStart.Y) * progress)
                    : new HallPoint(_departureStart.X + ((_layout.PassageLeft ? -54 : _layout.Width + 54) - _departureStart.X) * progress,
                        _departureStart.Y + (exit.Y - _departureStart.Y) * curve);
            }
            else if (step <= WindowPassStep)
            {
                Position = _departureStart + (exit - _departureStart) * ((double)step / WindowPassStep);
            }
            else
            {
                var progress = (double)(step - WindowPassStep) / (DepartureSteps - WindowPassStep);
                Position = exit + new HallPoint(4, -12) * progress;
            }

            if (step == DepartureSteps) State = AttemptState.Won;
        }

        private void AdvanceFlight(bool anyLight)
        {
            if (TargetIndex < 0)
            {
                if (_layout.SearchInDark && !anyLight) SearchForLight();
                else Move(default);
                return;
            }

            var targetPosition = LampPosition(TargetIndex);
            var offset = targetPosition - Position;
            var distanceSquared = offset.LengthSquared;
            if (distanceSquared <= _layout.LandingRadius * _layout.LandingRadius)
            {
                Position = targetPosition;
                Velocity = default;
                return;
            }

            Move(offset * (_layout.Speed / Math.Sqrt(distanceSquared)));
        }

        private void SearchForLight()
        {
            if (_darkStartStep < 0 || (Position - _darkAnchor).LengthSquared > 80 * 80)
            {
                _darkStartStep = NextStep;
                _darkAnchor = Position;
            }

            var phase = (NextStep - _darkStartStep) % 270 * (2 * Math.PI / 270);
            var point = _darkAnchor + new HallPoint(42 * Math.Sin(phase), 17 * Math.Sin(phase * 2));
            var desired = (point - Position) * 4;
            var maxSpeed = _layout.Speed * 0.48;
            var speed = Math.Sqrt(desired.LengthSquared);
            Move(speed > maxSpeed ? desired * (maxSpeed / speed) : desired);
        }

        private int SelectTarget()
        {
            var target = -1;
            var best = double.PositiveInfinity;
            for (var index = 0; index < _lit.Length; index++)
            {
                if (!_lit[index] || !CanReach(index)) continue;
                var squared = (LampPosition(index) - Position).LengthSquared;
                if (squared >= best) continue;
                target = index;
                best = squared;
            }
            return target;
        }

        private void UpdateWind()
        {
            InWind = _layout.IsInWind(Position);
            if (InWind)
            {
                _stepsOutsideWind = 0;
                if (_stepsInsideWind < _layout.WindEnterSteps) _stepsInsideWind++;
                if (_stepsInsideWind == _layout.WindEnterSteps) WindEmphasis = true;
            }
            else
            {
                _stepsInsideWind = 0;
                if (_stepsOutsideWind < _layout.WindLeaveSteps) _stepsOutsideWind++;
                if (_stepsOutsideWind == _layout.WindLeaveSteps) WindEmphasis = false;
            }
        }

        private void Move(HallPoint desired)
        {
            var delta = desired - Velocity;
            var distance = Math.Sqrt(delta.LengthSquared);
            var velocity = distance > 0
                ? Velocity + delta * Math.Min(1, _layout.Acceleration * HallLayout.StepSeconds / distance)
                : Velocity;
            var wind = InWind ? new HallPoint(-_layout.WindSpeed, 0) : default;
            var position = Position + (velocity + wind) * HallLayout.StepSeconds;
            var bounds = _layout.FlightBounds;
            var x = Clamp(position.X, bounds.Left, bounds.Right, velocity.X, out var vx);
            var y = Clamp(position.Y, bounds.Top, bounds.Bottom, velocity.Y, out var vy);
            foreach (var glass in _layout.Barriers)
            {
                if (Position.Y > glass.Top && Position.Y < glass.Bottom)
                {
                    if (Position.X <= glass.Left && x > glass.Left) { x = glass.Left; vx = 0; }
                    if (Position.X >= glass.Right && x < glass.Right) { x = glass.Right; vx = 0; }
                }
                if (x > glass.Left && x < glass.Right)
                {
                    if (Position.Y <= glass.Top && y > glass.Top) { y = glass.Top; vy = 0; }
                    if (Position.Y >= glass.Bottom && y < glass.Bottom) { y = glass.Bottom; vy = 0; }
                }
            }
            Velocity = new HallPoint(vx, vy);
            Position = new HallPoint(x, y);
        }

        private static double Clamp(double value, double min, double max, double velocity, out double resultVelocity)
        {
            resultVelocity = (value < min && velocity < 0) || (value > max && velocity > 0) ? 0 : velocity;
            return Math.Max(min, Math.Min(max, value));
        }
    }
}
