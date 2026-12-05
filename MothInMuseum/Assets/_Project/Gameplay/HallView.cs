using System;
using MothInMuseum.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace MothInMuseum.Gameplay
{
    internal sealed class HallView
    {
        private const double MothWidth = 56;
        private const double MothHeight = 48;
        private static readonly HallPoint MothPivot = new HallPoint(39, 26.25);

        private readonly HallLayout _layout;
        private readonly MuseumText _text;
        private readonly VisualElement _fade;
        private readonly VisualElement _room;
        private readonly VisualElement _scenery;
        private readonly HallDrawing _drawing;
        private readonly Image _mothArt;
        private readonly Image[] _lampArt;
        private readonly Button _menuAction;
        private readonly VisualElement _overlay;
        private readonly Label _overlayTitle;
        private readonly Button _overlayAction;
        private readonly Button _settingsAction;
        private readonly Button _nextAction;
        private readonly VisualElement _resultDetails;
        private readonly Label _stars;
        private readonly Label _score;
        private readonly Label _collection;
        private readonly Label _time;
        private readonly Button _pause;
        private readonly Label _restartHint;
        private readonly Label[] _timers;
        private readonly Button[] _lamps;
        private readonly bool _readOnly;
        private Button _lastFocusedControl;
        private AttemptState? _lastState;
        private readonly int[] _timerTenths;
        private int _mothFacing = 1;
        private bool _showOpeningFade = true;

        public HallView(VisualElement root, MuseumLevel level, MuseumText text,
            Action<int> onLamp, Action onPause, Action onMenu, Action onNext = null, bool readOnly = false,
            bool showHeader = true, Action onSettings = null)
        {
            var layout = level.Layout;
            _layout = layout;
            _text = text;
            _readOnly = readOnly;
            _lampArt = new Image[layout.Lights.Count];
            _lamps = new Button[layout.Lights.Count];
            _timers = new Label[layout.Lights.Count];
            _timerTenths = new int[layout.Lights.Count];
            root.AddToClassList("prototype");

            var header = Element("prototype-header");
            header.pickingMode = PickingMode.Ignore;
            var titleGroup = Element("title-group");
            titleGroup.pickingMode = PickingMode.Ignore;
            var titleLine = Element("hall-title-line");
            var title = new Label(level.DisplayName(text.English)) { name = "title" };
            MuseumMenuView.ApplyHeadingFont(title);
            titleLine.Add(title);
            var actions = Element("hall-header-actions");
            actions.pickingMode = PickingMode.Ignore;
            titleGroup.Add(titleLine);
            header.Add(titleGroup);
            _pause = new Button(onPause) { name = "pause", tooltip = $"{text.Get("pause")} (Esc)", tabIndex = layout.Lights.Count + 1 };
            _pause.AddToClassList("pause-button");
            for (var i = 0; i < 2; i++)
            {
                var bar = Element("pause-bar");
                bar.pickingMode = PickingMode.Ignore;
                _pause.Add(bar);
            }
            if (!_readOnly) actions.Add(_pause);
            header.Add(actions);

            var slot = Element("room-slot");
            _room = Element("room");
            _scenery = Element("room-drawing");
            _scenery.pickingMode = PickingMode.Ignore;
            if (layout.Mirror) _scenery.style.scale = new Scale(new Vector2(-1, 1));
            _room.Add(_scenery);
            var hasScenery = AddScenery(level, out var fanGuard);
            _mothArt = MakeArt(MothFrames.At(0));
            _drawing = new HallDrawing(layout, hasScenery, _mothArt != null, fanGuard != null, level.IsExit);
            _scenery.Add(_drawing);
            if (fanGuard != null) AddFanGuard(fanGuard);
            if (_mothArt != null)
            {
                AddArt(_mothArt, layout.Start, MothWidth, MothHeight);
                _mothArt.style.transformOrigin = new TransformOrigin(
                    Length.Percent((float)(100 * MothPivot.X / MothWidth)),
                    Length.Percent((float)(100 * MothPivot.Y / MothHeight)));
            }
            for (var index = 0; index < layout.Lights.Count; index++)
            {
                var slotIndex = index;
                var lamp = layout.Lights[index];
                var kindText = lamp.Kind == LampKind.Ordinary ? "lamp1Range" : lamp.Kind == LampKind.Timed ? "lamp2" : "lamp3";
                _lamps[index] = Lamp(index + 1, text.Get(kindText), lamp.PositionAt(0), () => onLamp(slotIndex));
                if (lamp.Kind == LampKind.Timed)
                {
                    var timer = new Label { pickingMode = PickingMode.Ignore };
                    timer.AddToClassList("lamp-countdown");
                    timer.style.display = DisplayStyle.None;
                    _lamps[index].parent.Add(timer);
                    _timers[index] = timer;
                }
            }
            if (level.IsExit && !hasScenery)
            {
                var exit = new Label(text.Get("window"));
                exit.AddToClassList("exit-label");
                exit.pickingMode = PickingMode.Ignore;
                Place(exit, layout.Exit);
                _room.Add(exit);
            }
            _pause.RegisterCallback<FocusInEvent>(_ => _lastFocusedControl = _pause);

            for (var barrier = 0; barrier < layout.Barriers.Count; barrier++)
            {
                var panel = layout.Barriers[barrier];
                var solid = barrier >= layout.GlassPanels.Count;
                var hit = Element("glass-tooltip");
                var stopsWind = layout.HasWind && panel.Right > layout.WindArea.Left &&
                    panel.Left < layout.WindArea.Right && panel.Top < layout.WindArea.Bottom &&
                    panel.Bottom > layout.WindArea.Top;
                hit.tooltip = text.Get(solid ? (stopsWind ? "wallStopsWind" : "wall") : (stopsWind ? "glassStopsWind" : "glass"));
                var left = layout.Mirror ? layout.ToScreen(new HallPoint(panel.Right, panel.Top)).X : panel.Left;
                hit.style.left = Length.Percent((float)(left / layout.Width * 100));
                hit.style.top = Length.Percent((float)(panel.Top / layout.Height * 100));
                hit.style.width = Length.Percent((float)((panel.Right - panel.Left) / layout.Width * 100));
                hit.style.height = Length.Percent((float)((panel.Bottom - panel.Top) / layout.Height * 100));
                _room.Add(hit);
            }

            _fade = Element("room-fade");
            _fade.pickingMode = PickingMode.Ignore;
            _room.Add(_fade);
            _overlay = Element("overlay");
            var card = Element("overlay-card");
            _overlayTitle = new Label();
            MuseumMenuView.ApplyHeadingFont(_overlayTitle);
            _overlayTitle.AddToClassList("overlay-title");
            card.Add(_overlayTitle);
            _resultDetails = Element("result-details");
            _stars = new Label();
            _stars.AddToClassList("result-stars");
            _score = new Label();
            _score.AddToClassList("result-score");
            _collection = new Label();
            _time = new Label();
            _resultDetails.Add(_stars);
            _resultDetails.Add(_score);
            _resultDetails.Add(_collection);
            _resultDetails.Add(_time);
            card.Add(_resultDetails);
            _overlayAction = new Button(onPause) { text = text.Get("continue") };
            _overlayAction.AddToClassList("primary-action");
            card.Add(_overlayAction);
            if (onSettings != null)
            {
                _settingsAction = new Button(onSettings) { text = text.Get("settings") };
                _settingsAction.AddToClassList("menu-modal-secondary");
                card.Add(_settingsAction);
            }
            if (onNext != null)
            {
                _nextAction = new Button(onNext) { text = text.Get("nextHall") };
                _nextAction.AddToClassList("primary-action");
                card.Add(_nextAction);
            }
            _menuAction = new Button(onMenu) { text = text.Get("main") };
            _menuAction.AddToClassList("menu-modal-secondary");
            card.Add(_menuAction);
            _overlay.Add(card);
            _room.Add(_overlay);
            slot.Add(_room);
            slot.RegisterCallback<GeometryChangedEvent>(ResizeRoom);
            root.Add(slot);
            if (showHeader) root.Add(header);
            if (!_readOnly)
            {
                _restartHint = new Label(text.Get("restartHint")) { pickingMode = PickingMode.Ignore };
                _restartHint.AddToClassList("hall-restart-hint");
                root.Add(_restartHint);
            }
        }

        public void Render(HallSimulation state, bool focusSettings = false)
        {
            _drawing.Render(state);
            RenderMoth(state);
            for (var index = 0; index < _lamps.Length; index++)
            {
                var lamp = _layout.Lights[index];
                if (lamp.Period != 0)
                {
                    var position = state.LampPosition(index);
                    Place(_lamps[index].parent, position);
                    if (_lampArt[index] != null)
                    {
                        var (offset, width, height) = ArtGeometry(lamp.Kind);
                        PlaceWorld(_lampArt[index], position + offset - new HallPoint(width * .5, height * .5));
                    }
                }
                RenderTimer(state, index);
                SetLampState(_lamps[index], state, index);
            }
            var darkness = _layout.EdgePassage && state.State == AttemptState.Departing
                ? Mathf.InverseLerp(27, HallSimulation.DepartureSteps, state.DepartureStep)
                : !_readOnly && _showOpeningFade && state.State == AttemptState.Flying ? 1 - Mathf.Clamp01(state.NextStep / 13f) : 0;
            _fade.style.opacity = darkness;
            if (_lastState == state.State) return;
            var wasPaused = _lastState == AttemptState.Paused;
            _lastState = state.State;
            var flying = state.State == AttemptState.Flying;
            var paused = state.State == AttemptState.Paused;
            var won = state.State == AttemptState.Won;
            _overlay.style.display = !_readOnly && (paused || won) ? DisplayStyle.Flex : DisplayStyle.None;
            _pause.SetEnabled(!_readOnly && flying);
            foreach (var lamp in _lamps) lamp.SetEnabled(!_readOnly && flying);

            if (_readOnly) return;
            _restartHint.style.display = flying ? DisplayStyle.Flex : DisplayStyle.None;

            if (flying)
            {
                if (wasPaused) (_lastFocusedControl ?? _lamps[0]).Focus();
                return;
            }
            if (!paused && !won) return;

            _overlayTitle.text = _text.Get(won ? (_layout.EdgePassage ? "hallWon" : "won") : "pause");
            _overlayAction.style.display = won ? DisplayStyle.None : DisplayStyle.Flex;
            if (_settingsAction != null) _settingsAction.style.display = paused ? DisplayStyle.Flex : DisplayStyle.None;
            _resultDetails.style.display = won ? DisplayStyle.Flex : DisplayStyle.None;
            if (_nextAction != null) _nextAction.style.display = won ? DisplayStyle.Flex : DisplayStyle.None;
            _menuAction.EnableInClassList("primary-action", won && _nextAction == null);
            if (won)
            {
                var result = state.Result;
                _stars.text = new string('★', result.Stars) + new string('☆', 3 - result.Stars);
                _score.text = $"{result.Points} {_text.Get("scoreUnit")}";
                _collection.text = _text.Get(result.Found ? "starFound" : "starMissed");
                _time.text = $"{_text.Get("timeResult")} {FormatTime(result.Steps)} / {FormatTime(result.ParSteps)}";
                (_nextAction ?? _menuAction).Focus();
            }
            else (focusSettings ? _settingsAction ?? _overlayAction : _overlayAction).Focus();
        }

        private bool AddScenery(MuseumLevel level, out Image fanGuard)
        {
            fanGuard = null;
            var backdrop = LoadArt(level.Backdrop) ?? LoadArt("MuseumBackdrop");
            var window = level.IsExit ? LoadArt("OpenWindow") : null;
            var guard = LoadArt("FanGuard");
            var fan = guard ?? LoadArt("Fan");
            if (backdrop == null || (_layout.HasWind && fan == null))
                return false;

            for (var index = 0; index < _lampArt.Length; index++)
            {
                var kind = _layout.Lights[index].Kind;
                _lampArt[index] = LoadArt(kind == LampKind.Ordinary ? "OrdinaryLamp" : kind == LampKind.Timed ? "TimedLamp" : "Spotlight");
                if (_lampArt[index] == null) return false;
            }
            backdrop.scaleMode = ScaleMode.ScaleAndCrop;
            AddArt(backdrop, new HallPoint(_layout.Width * 0.5, _layout.Height * 0.5), _layout.Width, _layout.Height);
            if (window != null) AddArt(window, _layout.Exit + new HallPoint(1, -21), 105, 166);
            for (var index = 0; index < _lampArt.Length; index++)
            {
                var lamp = _layout.Lights[index];
                var art = _lampArt[index];
                var (offset, width, height) = ArtGeometry(lamp.Kind);
                AddArt(art, lamp.PositionAt(0) + offset, width, height);
                if (lamp.Kind != LampKind.Spotlight) continue;
                art.style.transformOrigin = new TransformOrigin(Length.Percent(7.5f), Length.Percent(26.5f));
                var beamAngle = (float)Math.Atan2(lamp.Axis.Y, lamp.Axis.X) * Mathf.Rad2Deg - 180;
                art.style.rotate = new Rotate(new Angle(beamAngle));
            }
            if (!_layout.HasWind) return true;

            fanGuard = guard;
            var wind = _layout.WindArea;
            if (guard == null) AddArt(fan, new HallPoint(wind.Right + 24, (wind.Top + wind.Bottom) * 0.5 + 11), 99, 118);
            return true;
        }

        private static (HallPoint Offset, double Width, double Height) ArtGeometry(LampKind kind) => kind switch
        {
            LampKind.Ordinary => (new HallPoint(0, -36), 76, 72),
            LampKind.Timed => (new HallPoint(0, -28), 45, 57),
            _ => (new HallPoint(31, 20), 73, 85)
        };

        private void AddFanGuard(Image guard)
        {
            var wind = _layout.WindArea;
            AddArt(guard, new HallPoint(wind.Right + 23, (wind.Top + wind.Bottom) * 0.5 + 14.5), 104, 124);
        }

        private static Image LoadArt(string name) => MakeArt(Resources.Load<Texture2D>("Slice/" + name));

        private static Image MakeArt(Texture2D texture) => texture == null ? null : new Image
        {
            image = texture,
            scaleMode = ScaleMode.ScaleToFit,
            pickingMode = PickingMode.Ignore
        };

        private void AddArt(Image image, HallPoint center, double width, double height)
        {
            image.style.position = Position.Absolute;
            image.style.width = Length.Percent((float)(width / _layout.Width * 100));
            image.style.height = Length.Percent((float)(height / _layout.Height * 100));
            _scenery.Add(image);
            PlaceWorld(image, center - new HallPoint(width * 0.5, height * 0.5));
        }

        private void RenderMoth(HallSimulation state)
        {
            if (_mothArt == null) return;
            var departing = state.State == AttemptState.Departing;
            var step = state.NextStep + state.DepartureStep;
            var bobStrength = departing || state.InWind
                ? 0f
                : 1f - Mathf.Clamp01((float)Math.Sqrt(state.Velocity.LengthSquared) / 24);
            var bob = 2.6 * Mathf.Sin(step * 0.11f) * bobStrength;
            _mothArt.style.display = state.State == AttemptState.Won ? DisplayStyle.None : DisplayStyle.Flex;
            PlaceWorld(_mothArt, state.Position - MothPivot + new HallPoint(0, bob));
            if (departing) _mothFacing = _layout.PassageLeft ? -1 : 1;
            else if (state.NextStep == 0) _mothFacing = 1;
            else if (Math.Abs(state.Velocity.X) >= 12) _mothFacing = Math.Sign(state.Velocity.X);

            var frame = MothFrames.At(step);
            if (_mothArt.image != frame) _mothArt.image = frame;

            var depth = _layout.EdgePassage ? 0 : Mathf.InverseLerp(HallSimulation.WindowPassStep,
                HallSimulation.DepartureSteps, state.DepartureStep);
            var size = Mathf.Lerp(1, 0.26f, depth);
            var pitch = departing ? (_layout.PassageTop ? -80 : _layout.EdgePassage ? 0 : -9)
                : Mathf.Clamp((float)state.Velocity.Y * 0.18f, -22, 22) * _mothFacing;
            _mothArt.style.scale = new Scale(new Vector2(_mothFacing * size, size));
            _mothArt.style.rotate = new Rotate(new Angle(pitch));
            _mothArt.style.opacity = 1 - depth * depth;
        }

        private void RenderTimer(HallSimulation state, int index)
        {
            var timer = _timers[index];
            if (timer == null) return;
            var tenths = (state.Remaining(index) + 5) / 6;
            if (_timerTenths[index] == tenths) return;

            _timerTenths[index] = tenths;
            timer.style.display = tenths > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            var separator = _text.English ? "." : ",";
            timer.text = $"{tenths / 10}{separator}{tenths % 10} {_text.Get("seconds")}";
        }

        private Button Lamp(int number, string name, HallPoint position, Action action)
        {
            var anchor = Element("lamp-control");
            anchor.pickingMode = PickingMode.Ignore;
            Place(anchor, position);
            var button = new Button(action) { name = $"lamp-{number}", tooltip = $"{name} ({number})", tabIndex = number };
            button.AddToClassList("lamp-button");
            var numeral = new Label(number.ToString()) { pickingMode = PickingMode.Ignore };
            numeral.AddToClassList("lamp-number");
            button.Add(numeral);
            var indicator = Element("lamp-indicator");
            indicator.pickingMode = PickingMode.Ignore;
            button.Add(indicator);
            var blocked = Element("lamp-indicator-bar");
            blocked.pickingMode = PickingMode.Ignore;
            indicator.Add(blocked);
            var target = Element("lamp-target-marker");
            target.pickingMode = PickingMode.Ignore;
            button.Add(target);
            var reach = Element("lamp-reach-marker");
            reach.pickingMode = PickingMode.Ignore;
            button.Add(reach);
            button.RegisterCallback<FocusInEvent>(_ => _lastFocusedControl = button);
            anchor.Add(button);
            _room.Add(anchor);
            return button;
        }

        private void Place(VisualElement element, HallPoint position)
        {
            PlaceWorld(element, _layout.ToScreen(position));
        }

        private void PlaceWorld(VisualElement element, HallPoint position)
        {
            element.style.left = Length.Percent((float)(position.X / _layout.Width * 100));
            element.style.top = Length.Percent((float)(position.Y / _layout.Height * 100));
        }

        private string FormatTime(int steps)
        {
            var tenths = (steps + 5) / 6;
            var separator = _text.English ? "." : ",";
            return $"{tenths / 10}{separator}{tenths % 10} {_text.Get("seconds")}";
        }

        private void ResizeRoom(GeometryChangedEvent evt)
        {
            _room.style.width = evt.newRect.width;
            _room.style.height = evt.newRect.height;
        }

        public void SetLessonOpen(bool open)
        {
            if (open)
            {
                _showOpeningFade = false;
                _fade.style.opacity = 0;
            }
            if (_restartHint != null)
                _restartHint.style.display = !open && _lastState == AttemptState.Flying ? DisplayStyle.Flex : DisplayStyle.None;
            _pause.SetEnabled(!open);
            foreach (var lamp in _lamps) lamp.SetEnabled(!open);
        }

        public string LastFocusedControlName
        {
            get => _lastFocusedControl?.name;
            set => _lastFocusedControl = value == _pause.name ? _pause : Array.Find(_lamps, lamp => lamp.name == value);
        }

        public void FocusFirstLamp() => _lamps[0].Focus();

        private static void SetLampState(Button button, HallSimulation state, int index)
        {
            var lit = state.IsLit(index);
            button.EnableInClassList("lamp-on", lit);
            button.EnableInClassList("lamp-blocked", lit && !state.IsOpen(index));
            button.EnableInClassList("lamp-target", state.TargetIndex == index);
            button.EnableInClassList("lamp-reachable", state.CanReach(index) && state.State == AttemptState.Flying);
        }

        private static VisualElement Element(string className)
        {
            var element = new VisualElement();
            element.AddToClassList(className);
            return element;
        }
    }
}
