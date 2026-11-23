using System;
using MothInMuseum.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace MothInMuseum.Gameplay
{
    internal sealed class HallDrawing : VisualElement
    {
        private static readonly Color Slate = new Color32(23, 31, 50, 255);
        private static readonly Color Frame = new Color32(67, 77, 98, 255);
        private static readonly Color Copper = new Color32(153, 118, 73, 255);
        private static readonly Color Gold = new Color32(255, 198, 107, 255);
        private static readonly Color Air = new Color32(142, 196, 222, 255);
        private static readonly Color Moon = new Color32(124, 162, 254, 255);
        private static readonly Color Pearl = new Color32(255, 244, 205, 255);
        private static readonly Color Blade = new Color32(173, 111, 60, 255);
        private static readonly Color BeamNear = new Color32(255, 213, 149, 255);
        private static readonly Color BeamFar = new Color32(236, 159, 100, 255);
        private const int BeamLengthSteps = 24;
        private const int BeamAngleSteps = 40;
        private const int LightTransitionSteps = 11;

        private readonly HallLayout _layout;
        private readonly bool _hasScenery;
        private readonly bool _hasMothArt;
        private readonly bool _hasFanGuard;
        private readonly bool _isMuseumExit;
        private readonly float[] _lampLevels;
        private readonly Vertex[][] _beams;
        private readonly ushort[] _beamIndices = new ushort[BeamLengthSteps * BeamAngleSteps * 6];
        private HallSimulation _state;
        private float _scale;
        private float _scaleX;
        private float _scaleY;
        private int _visualStep = -1;

        public HallDrawing(HallLayout layout, bool hasScenery, bool hasMothArt, bool hasFanGuard, bool isMuseumExit)
        {
            _layout = layout;
            _hasScenery = hasScenery;
            _hasMothArt = hasMothArt;
            _hasFanGuard = hasFanGuard;
            _isMuseumExit = isMuseumExit;
            _lampLevels = new float[layout.Lights.Count];
            _beams = new Vertex[layout.Lights.Count][];
            for (var index = 0; index < layout.Lights.Count; index++)
                if (layout.Lights[index].Kind == LampKind.Spotlight) _beams[index] = BuildBeam(layout.Lights[index]);
            pickingMode = PickingMode.Ignore;
            AddToClassList("room-drawing");
            generateVisualContent += Draw;
        }

        public void Render(HallSimulation state)
        {
            var step = state.NextStep + state.DepartureStep;
            var reset = _visualStep < 0 || step < _visualStep || step == 0;
            var change = (float)(step - _visualStep) / LightTransitionSteps;
            for (var i = 0; i < _lampLevels.Length; i++)
            {
                var target = state.IsLit(i) && state.IsOpen(i) ? 1f : 0f;
                _lampLevels[i] = reset ? target : Mathf.MoveTowards(_lampLevels[i], target, change);
            }
            _visualStep = step;
            _state = state;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            if (_state == null || contentRect.width < 1 || contentRect.height < 1) return;

            _scaleX = contentRect.width / (float)_layout.Width;
            _scaleY = contentRect.height / (float)_layout.Height;
            _scale = Mathf.Min(_scaleX, _scaleY);
            var painter = context.painter2D;
            if (!_hasScenery) DrawRoom(painter);
            else
            {
                var wind = _layout.WindArea;
                if (_layout.HasWind)
                    DrawStand(painter, wind.Right + 43, (wind.Top + wind.Bottom) * 0.5 + 66, 29);
                foreach (var lamp in _layout.Lights)
                    if (lamp.Kind == LampKind.Spotlight)
                        DrawStand(painter, lamp.Anchor.X + 35, lamp.Anchor.Y + 59, 25);
            }
            if (_isMuseumExit) DrawMoon(painter);
            else DrawPassage(painter);
            for (var index = 0; index < _beams.Length; index++)
                if (_beams[index] != null) DrawBeam(context, painter, index);
            DrawWind(painter);
            DrawGlass(painter);
            DrawWalls(painter);
            if (_layout.HasWind && _hasFanGuard) DrawFanRotor(painter);
            if (_layout.HasWind && _hasScenery) DrawFanRibbons(painter);
            for (var index = 0; index < _layout.Lights.Count; index++)
            {
                var lamp = _layout.Lights[index];
                if (!lamp.Available) continue;
                var position = _state.LampPosition(index);
                if (lamp.Period > 0) DrawRail(painter, lamp, position);
                DrawLamp(context, painter, position, index);
                DrawShutter(painter, position, index);
                if (lamp.Kind != LampKind.Spotlight && !double.IsInfinity(lamp.Range) && _state.Pulse(index) > 0)
                    Ring(painter, position.X, position.Y, lamp.Range, Alpha(BeamNear, .50f * (float)_state.Pulse(index)), 1.6f);
            }
            if (_layout.ParSteps > 0) DrawCollectible(painter);
            if (!_hasMothArt) DrawMoth(painter);
        }

        private void DrawStand(Painter2D painter, double x, double y, double halfWidth)
        {
            var floor = _layout.Height * 0.906;
            if (y >= floor - 12) return;

            if (floor - y > 130)
            {
                var wood = new Color32(75, 57, 54, 255);
                FillRectangle(painter, x - halfWidth, y, x + halfWidth, y + 6, wood);
                for (var side = -1; side <= 1; side += 2)
                {
                    var anchor = x + side * (halfWidth - 10);
                    Line(painter, anchor, y + 5, anchor, y + 35, 4, wood);
                    Line(painter, anchor - side * 12, y + 6, anchor, y + 28, 3, wood);
                }
                return;
            }

            FillRectangle(painter, x - halfWidth + 3, y, x + halfWidth - 3, floor, new Color32(43, 37, 45, 255));
            FillRectangle(painter, x - halfWidth, y, x + halfWidth, y + 5, new Color32(87, 61, 49, 255));
            FillRectangle(painter, x - halfWidth, floor - 5, x + halfWidth, floor, new Color32(55, 43, 48, 255));
            Outline(painter, x - halfWidth + 8, y + 9, x + halfWidth - 8, floor - 10, Alpha(Copper, 0.34f));
        }

        private void DrawPassage(Painter2D painter)
        {
            if (_layout.PassageTop)
            {
                var xTop = _layout.Exit.X;
                Line(painter, xTop - 8, 30, xTop, 22, 2, Gold);
                Line(painter, xTop, 22, xTop + 8, 30, 2, Gold);
                return;
            }

            var y = _layout.Exit.Y;
            var direction = _layout.PassageLeft ? -1 : 1;
            var x = _layout.PassageLeft ? 36 : _layout.Width - 36;
            foreach (var lamp in _layout.Lights)
                if (Math.Abs(lamp.Anchor.X - x) < 62 && Math.Abs(lamp.Anchor.Y - y) < 29)
                {
                    y -= 34;
                    break;
                }
            for (var i = 0; i < 2; i++)
            {
                var behind = x + direction * (-12 + i * 11);
                var front = behind + direction * 8;
                var glow = Alpha(BeamNear, .65f + .08f * Mathf.Sin(_visualStep * .055f + i * .5f));
                Line(painter, behind, y - 6, front, y, 1.7f, glow);
                Line(painter, front, y, behind, y + 6, 1.7f, glow);
            }
        }

        private void DrawCollectible(Painter2D painter)
        {
            var point = _layout.Collectible;
            if (_state.CollectedStar)
            {
                var age = (_visualStep - _state.CollectStep) / 29f;
                if (age >= 1) return;
                for (var i = 0; i < 8; i++)
                {
                    var angle = i * 45 * Mathf.Deg2Rad;
                    var distance = 10 + age * 33;
                    Disc(painter, point.X + Mathf.Cos(angle) * distance, point.Y + Mathf.Sin(angle) * distance,
                        3 * (1 - age) + 1, Alpha(Pearl, 1 - age));
                }
                return;
            }
            var pulse = 1 + .08f * Mathf.Sin(_visualStep * .075f);
            Disc(painter, point.X, point.Y, 31 * pulse, Alpha(Gold, .16f));
            Disc(painter, point.X, point.Y, 23 * pulse, Alpha(Gold, .26f));
            painter.BeginPath();
            for (var i = 0; i < 10; i++)
            {
                var angle = (i * 36 - 90) * Mathf.Deg2Rad;
                var radius = (i % 2 == 0 ? 17 : 8) * pulse;
                var vertex = Point(point.X + Mathf.Cos(angle) * radius, point.Y + Mathf.Sin(angle) * radius);
                if (i == 0) painter.MoveTo(vertex);
                else painter.LineTo(vertex);
            }
            painter.ClosePath();
            painter.strokeColor = new Color32(89, 55, 36, 255);
            painter.lineWidth = 2.4f;
            painter.fillColor = new Color32(255, 199, 48, 255);
            painter.Fill();
            painter.Stroke();
            Disc(painter, point.X - 3, point.Y - 3, 3, Pearl);
        }

        private void DrawWalls(Painter2D painter)
        {
            foreach (var wall in _layout.Walls)
            {
                FillRectangle(painter, wall.Left, wall.Top, wall.Right, wall.Bottom, new Color32(59, 45, 49, 255));
                Outline(painter, wall.Left, wall.Top, wall.Right, wall.Bottom, Copper);
                FillRectangle(painter, wall.Left - 3, wall.Top, wall.Right + 3, wall.Top + 8, Frame);
                for (var y = wall.Top + 31; y < wall.Bottom; y += 28)
                    Line(painter, wall.Left + 4, y, wall.Right - 4, y, 1, Alpha(Copper, .56f));
                if (_layout.HasWind) DrawWindStop(painter, wall);
            }
        }

        private void DrawGlass(Painter2D painter)
        {
            foreach (var panel in _layout.GlassPanels)
            {
                FillRectangle(painter, panel.Left, panel.Top, panel.Right, panel.Bottom, Alpha(Air, .14f));
                Outline(painter, panel.Left, panel.Top, panel.Right, panel.Bottom, Alpha(Air, .67f));
                Line(painter, panel.Left + 3, panel.Top + 8, panel.Left + 3, panel.Bottom - 10, 1, Alpha(Pearl, .44f));
                Line(painter, panel.Left + 2, panel.Top + 32, panel.Right - 2, panel.Top + 21, 1.4f, Alpha(Air, .67f));
                FillRectangle(painter, panel.Left - 4, panel.Top - 2, panel.Right + 4, panel.Top + 4, Frame);
                FillRectangle(painter, panel.Left - 4, panel.Bottom - 4, panel.Right + 4, panel.Bottom + 2, Frame);
                if (_layout.HasWind) DrawWindStop(painter, panel);
            }
        }

        private void DrawWindStop(Painter2D painter, HallArea panel)
        {
            var area = _layout.WindArea;
            var top = Math.Max(area.Top, panel.Top);
            var bottom = Math.Min(area.Bottom, panel.Bottom);
            if (bottom - top < 10 || panel.Right <= area.Left || panel.Right >= area.Right) return;

            var face = panel.Right;
            var center = (top + bottom) * .5;
            var markerY = double.NaN;
            for (var y = top + 5; y <= bottom - 5; y += 8)
            {
                if (_layout.WindLeftAt(y - 3, y + 3) != face) continue;
                Line(painter, face + 1, y - 3, face + 1, y + 3, 1.5f, Alpha(Air, .76f));
                if (double.IsNaN(markerY) || Math.Abs(y - center) < Math.Abs(markerY - center)) markerY = y;
            }
            if (double.IsNaN(markerY)) return;

            // A stopped arrow sits on the fan side of the pane.
            var ink = new Color32(211, 236, 245, 255);
            var head = face + 8;
            Line(painter, head + 18, markerY, head, markerY, 2, ink);
            Line(painter, head + 5, markerY - 4, head, markerY, 2, ink);
            Line(painter, head, markerY, head + 5, markerY + 4, 2, ink);
        }

        private void DrawShutter(Painter2D painter, HallPoint light, int index)
        {
            if (_layout.Lights[index].ShutterOpenSteps == 0 || !_state.IsLit(index)) return;
            var color = _state.IsOpen(index) ? Alpha(Gold, .8f) : (Color)new Color32(160, 101, 68, 255);
            for (var i = -1; i <= 1; i++)
            {
                var y = light.Y + i * 7;
                Line(painter, light.X - 10, y, light.X - (_state.IsOpen(index) ? 6 : 1), y, 2.5f, color);
            }
        }

        private void DrawRail(Painter2D painter, HallLamp lamp, HallPoint carriage)
        {
            var left = lamp.Anchor - lamp.Travel;
            var right = lamp.Anchor + lamp.Travel;
            const double height = 64;
            Line(painter, left.X - 8, left.Y - height, right.X + 8, right.Y - height, 6, new Color32(52, 42, 39, 255));
            Line(painter, left.X - 8, left.Y - height - 1, right.X + 8, right.Y - height - 1, 2, Copper);
            Disc(painter, left.X - 8, left.Y - height, 4, Copper);
            Disc(painter, right.X + 8, right.Y - height, 4, Copper);
            FillRectangle(painter, carriage.X - 8, carriage.Y - 68, carriage.X + 8, carriage.Y - 61, Copper);
            Line(painter, carriage.X, carriage.Y - 62, carriage.X, carriage.Y - 53, 2, Copper);
        }

        private void DrawRoom(Painter2D painter)
        {
            FillRectangle(painter, 0, 0, _layout.Width, _layout.Height, Slate);
            var floor = _layout.Height * 0.84;
            FillRectangle(painter, 0, floor, _layout.Width, _layout.Height, new Color32(29, 35, 51, 255));
            Line(painter, 0, floor, _layout.Width, floor, 2, Frame);

            // The case and the fixtures are silhouettes; collision and airflow are drawn separately.
            var vitrine = _layout.Lights[0].Anchor;
            FillRectangle(painter, vitrine.X - 77, floor - 48, vitrine.X + 28, floor, new Color32(39, 52, 72, 255));
            Outline(painter, vitrine.X - 77, floor - 48, vitrine.X + 28, floor, Frame);
            Line(painter, vitrine.X - 67, floor - 39, vitrine.X + 17, floor - 39, 2, Alpha(Air, 0.28f));
        }

        private void DrawMoon(Painter2D painter)
        {
            if (_hasScenery) return;

            var exit = _layout.Exit;
            var leaving = _state.State == AttemptState.Departing || _state.State == AttemptState.Won;
            FillRectangle(painter, exit.X - 24, exit.Y - 48, exit.X + 24, exit.Y + 44, Alpha(Moon, leaving ? 0.46f : 0.18f));
            Outline(painter, exit.X - 24, exit.Y - 48, exit.X + 24, exit.Y + 44, Moon);
            Line(painter, exit.X, exit.Y - 47, exit.X, exit.Y + 43, 2, Alpha(Moon, 0.64f));
        }

        private Vertex[] BuildBeam(HallLamp lamp)
        {
            const int stride = BeamAngleSteps + 1;
            var vertices = new Vertex[(BeamLengthSteps + 1) * stride];
            var index = 0;
            for (var row = 0; row <= BeamLengthSteps; row++)
            {
                var distance = (float)row / BeamLengthSteps;
                for (var col = 0; col <= BeamAngleSteps; col++)
                {
                    var lane = 2f * col / BeamAngleSteps - 1;
                    var direction = lane * (float)lamp.HalfAngle * Mathf.Deg2Rad;
                    var radius = (float)lamp.Range * distance;
                    var tint = Color.Lerp(BeamNear, BeamFar, distance);
                    var brush = 0.79f + 0.11f * Mathf.Sin(lane * 29 + distance * 7) +
                        0.07f * Mathf.Sin(lane * 64 + distance * 12);
                    tint.a = (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.64f, 1, Mathf.Abs(lane)))) *
                        (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.87f, 1, distance))) *
                        Mathf.Lerp(0.63f, 0.27f, distance) * brush;
                    var vertex = row * stride + col;
                    vertices[vertex] = new Vertex
                    {
                        position = BeamPoint(lamp, lamp.Anchor, direction, radius),
                        tint = tint
                    };
                    if (row == BeamLengthSteps || col == BeamAngleSteps) continue;

                    _beamIndices[index++] = (ushort)vertex;
                    _beamIndices[index++] = (ushort)(vertex + 1);
                    _beamIndices[index++] = (ushort)(vertex + stride + 1);
                    _beamIndices[index++] = (ushort)vertex;
                    _beamIndices[index++] = (ushort)(vertex + stride + 1);
                    _beamIndices[index++] = (ushort)(vertex + stride);
                }
            }
            return vertices;
        }

        private void DrawBeam(MeshGenerationContext context, Painter2D painter, int index)
        {
            var brightness = _lampLevels[index];
            if (brightness <= 0) return;

            var lamp = _layout.Lights[index];
            var position = _state.LampPosition(index);
            var move = position - lamp.Anchor;
            var mesh = context.Allocate(_beams[index].Length, _beamIndices.Length);
            foreach (var paintedVertex in _beams[index])
            {
                var vertex = paintedVertex;
                vertex.position.x = (vertex.position.x + (float)move.X) * _scaleX;
                vertex.position.y = (vertex.position.y + (float)move.Y) * _scaleY;
                vertex.tint.a = (byte)(vertex.tint.a * brightness);
                mesh.SetNextVertex(vertex);
            }
            mesh.SetAllIndices(_beamIndices);

            var angle = (float)lamp.HalfAngle * Mathf.Deg2Rad;
            for (var i = 0; i < 16; i++)
            {
                var direction = (2 * ((i * 37) % 97) / 97f - 1) * angle * 0.76f;
                var distance = (float)lamp.Range * (0.08f + (i * 53 + _visualStep * 0.21f) % 449 / 449 * 0.82f);
                var point = BeamPoint(lamp, position, direction, distance);
                Disc(painter, point.x, point.y, i % 5 == 0 ? 1.15f : 0.7f,
                    Alpha(Gold, brightness * (0.15f + 0.06f * (i % 3))));
            }
        }

        private static Vector3 BeamPoint(HallLamp lamp, HallPoint position, float direction, float distance)
        {
            var axis = lamp.Axis;
            var cos = Mathf.Cos(direction);
            var sin = Mathf.Sin(direction);
            return new Vector3((float)(position.X + (axis.X * cos + axis.Y * sin) * distance),
                (float)(position.Y + (axis.Y * cos - axis.X * sin) * distance), Vertex.nearZ);
        }

        private void DrawWind(Painter2D painter)
        {
            if (!_layout.HasWind) return;

            var area = _layout.WindArea;
            var emphasis = _state.WindEmphasis;
            var height = area.Bottom - area.Top;
            const int bands = 3;
            const int trails = 4;
            for (var row = 0; row < bands; row++)
            {
                var y = area.Top + height * (0.21 + row * 0.29);
                var left = _layout.WindLeftAt(y - 6, y + 12);
                var width = area.Right - left - 2;
                if (width <= 4) continue;
                for (var i = 0; i < trails; i++)
                {
                    var travel = (_visualStep * 2.15 + width * (i + 0.35 * row) / trails) % width;
                    var opacity = Mathf.Clamp01((float)(System.Math.Min(travel, width - travel) / 27));
                    var head = area.Right - travel;
                    var length = System.Math.Min(travel, 78 + (i % 3) * 13);
                    var ripple = 5 * Mathf.Sin(_visualStep * 0.075f + i + row);
                    painter.BeginPath();
                    painter.MoveTo(Point(head + length, y + 4));
                    painter.BezierCurveTo(Point(head + length * 0.7, y + ripple + 6),
                        Point(head + length * 0.32, y - ripple), Point(head, y + 3));
                    painter.lineWidth = 1.3f;
                    painter.strokeColor = Alpha(Air, opacity * (emphasis ? 0.24f : 0.135f));
                    painter.Stroke();

                    if (length < 15 || (i + row) % 2 == 0) continue;

                    painter.BeginPath();
                    painter.MoveTo(Point(head + 9, y - 4));
                    painter.LineTo(Point(head, y));
                    painter.LineTo(Point(head + 9, y + 4));
                    painter.MoveTo(Point(head, y));
                    painter.LineTo(Point(head + 15, y));
                    painter.lineWidth = 1.5f;
                    painter.strokeColor = Alpha(Air, opacity * (emphasis ? 0.82f : 0.58f));
                    painter.Stroke();
                }
            }
            if (_hasScenery) return;

            var fanX = area.Right + 17;
            var fanY = (area.Top + area.Bottom) * 0.5;
            Disc(painter, fanX, fanY, 14, Frame);
            Ring(painter, fanX, fanY, 14, Air, 1.5f);
            for (var i = 0; i < 3; i++)
            {
                var turn = 2 * Mathf.PI * i / 3 + _visualStep * 0.126f;
                Line(painter, fanX, fanY, fanX + 10 * Mathf.Cos(turn), fanY + 10 * Mathf.Sin(turn), 2, Air);
            }
        }

        private void DrawFanRibbons(Painter2D painter)
        {
            var area = _layout.WindArea;
            var middle = (area.Top + area.Bottom) * 0.5;
            DrawRibbon(painter, area.Right - 17, middle - 29, 38, 0, new Color32(175, 104, 90, 255));
            DrawRibbon(painter, area.Right - 24, middle - 9, 52, 1.8f, new Color32(195, 177, 142, 255));
            DrawRibbon(painter, area.Right - 21, middle + 20, 43, 3.1f, new Color32(111, 155, 151, 255));
        }

        private void DrawRibbon(Painter2D painter, double x, double y, double length, float phase, Color cloth)
        {
            length = Math.Min(length, x - _layout.WindLeftAt(y - 9, y + 9));
            if (length < 6) return;

            var wave = _visualStep * 0.21f + phase;
            var bend = 4 * Mathf.Sin(wave);
            var tip = 6 * Mathf.Sin(wave - 1.2f);
            painter.BeginPath();
            painter.MoveTo(Point(x, y - 2));
            painter.BezierCurveTo(Point(x - length * 0.28, y - 2 + bend), Point(x - length * 0.7, y - 3 - bend),
                Point(x - length, y + tip - 2));
            painter.LineTo(Point(x - length + 5, y + tip));
            painter.LineTo(Point(x - length, y + tip + 2));
            painter.BezierCurveTo(Point(x - length * 0.7, y + 2 - bend), Point(x - length * 0.28, y + 3 + bend),
                Point(x, y + 2));
            painter.ClosePath();
            painter.fillColor = Alpha(cloth, 0.87f);
            painter.Fill();
            Disc(painter, x, y, 1.9, cloth);
        }

        private void DrawFanRotor(Painter2D painter)
        {
            var area = _layout.WindArea;
            var x = area.Right + 1;
            var y = (area.Top + area.Bottom) * 0.5;
            for (var i = 0; i < 4; i++)
            {
                var angle = _visualStep * 0.126f + i * Mathf.PI * 0.5f;
                var c = Mathf.Cos(angle);
                var s = Mathf.Sin(angle);
                Vector2 At(float u, float v) => Point(x + (u * c - v * s) * 24, y + (u * s + v * c) * 39);
                painter.BeginPath();
                painter.MoveTo(At(0.09f, -0.07f));
                painter.BezierCurveTo(At(0.52f, -0.32f), At(0.91f, -0.27f), At(0.94f, 0.02f));
                painter.BezierCurveTo(At(0.95f, 0.33f), At(0.48f, 0.28f), At(0.09f, 0.11f));
                painter.ClosePath();
                painter.fillColor = Alpha(Blade, 0.9f);
                painter.Fill();
                painter.strokeColor = Alpha(Gold, 0.34f);
                painter.lineWidth = 0.75f;
                painter.Stroke();
            }
        }

        private void DrawLamp(MeshGenerationContext context, Painter2D painter, HallPoint anchor, int index)
        {
            var lamp = _layout.Lights[index].Kind;
            var brightness = _lampLevels[index];
            var y = anchor.Y - 25;
            var color = Color.Lerp(Copper, Gold, brightness);
            if (_hasScenery)
            {
                if (brightness > 0)
                {
                    var glow = lamp switch
                    {
                        LampKind.Ordinary => (offset: -7, radius: 83, intensity: 0.73f),
                        LampKind.Timed => (offset: -19, radius: 67, intensity: 0.86f),
                        _ => (offset: 0, radius: 29, intensity: 0.85f)
                    };
                    DrawSoftGlow(context, anchor + new HallPoint(0, glow.offset), glow.radius, glow.intensity * brightness);
                }
                if (lamp == LampKind.Timed) CircleWithTimer(painter, anchor.X, y, index);
                return;
            }
            if (brightness > 0) Disc(painter, anchor.X, y, 23, Alpha(Gold, 0.18f * brightness));
            if (lamp == LampKind.Spotlight)
            {
                FillRectangle(painter, anchor.X, anchor.Y - 8, anchor.X + 26, anchor.Y + 8, color);
                Ring(painter, anchor.X, anchor.Y, 8, color, 2);
            }
            else
            {
                Line(painter, anchor.X, y - 33, anchor.X, y - 11, 2, Copper);
                Disc(painter, anchor.X, y, lamp == LampKind.Timed ? 10 : 8, color);
                if (lamp == LampKind.Timed) CircleWithTimer(painter, anchor.X, y, index);
            }

            Ring(painter, anchor.X, anchor.Y, 4, Alpha(color, 0.6f), 1.2f);
        }

        private void DrawSoftGlow(MeshGenerationContext context, HallPoint center, float radius, float intensity)
        {
            const int rings = 7;
            const int segments = 24;
            const int stride = segments + 1;
            var glow = context.Allocate((rings + 1) * stride, rings * segments * 6);
            for (var ring = 0; ring <= rings; ring++)
            {
                var distance = (float)ring / rings;
                var remaining = 1 - distance;
                var tint = Color.Lerp(BeamNear, BeamFar, distance);
                tint.a = intensity * remaining * remaining;
                for (var segment = 0; segment <= segments; segment++)
                {
                    var angle = segment * (2 * Mathf.PI / segments);
                    var point = Point(center.X + radius * distance * Mathf.Cos(angle),
                        center.Y + radius * distance * Mathf.Sin(angle));
                    glow.SetNextVertex(new Vertex { position = new Vector3(point.x, point.y, Vertex.nearZ), tint = tint });
                    if (ring == rings || segment == segments) continue;

                    var vertex = ring * stride + segment;
                    glow.SetNextIndex((ushort)vertex);
                    glow.SetNextIndex((ushort)(vertex + stride));
                    glow.SetNextIndex((ushort)(vertex + stride + 1));
                    glow.SetNextIndex((ushort)vertex);
                    glow.SetNextIndex((ushort)(vertex + stride + 1));
                    glow.SetNextIndex((ushort)(vertex + 1));
                }
            }
        }

        private void CircleWithTimer(Painter2D painter, double x, double y, int index)
        {
            Ring(painter, x, y, 17, Alpha(Gold, 0.35f), 2);
            var remaining = _state.Remaining(index);
            if (remaining <= 0) return;

            painter.BeginPath();
            painter.Arc(Point(x, y), 17 * _scale, -90f, -90f + 360f * remaining / _layout.Lights[index].TimerSteps);
            painter.lineWidth = 2.5f;
            painter.strokeColor = Gold;
            painter.Stroke();
        }

        private void DrawMoth(Painter2D painter)
        {
            if (_state.State == AttemptState.Won) return;

            var p = _state.Position;
            var flap = ((_state.NextStep + _state.DepartureStep) / 5) % 2 == 0 ? 1 : -1;
            var isMoving = _state.State == AttemptState.Departing || _state.Velocity.LengthSquared >= 1;
            var wings = isMoving ? 8 + flap * 2 : 5;
            var alpha = _layout.EdgePassage ? 1 : Mathf.Clamp01((float)(HallSimulation.DepartureSteps - _state.DepartureStep) /
                (HallSimulation.DepartureSteps - HallSimulation.WindowPassStep));
            Disc(painter, p.X - 6, p.Y, wings, Alpha(Pearl, alpha * 0.88f));
            Disc(painter, p.X + 6, p.Y, wings, Alpha(Pearl, alpha * 0.88f));
            Disc(painter, p.X, p.Y, 4, Alpha(Pearl, alpha));
        }

        private void FillRectangle(Painter2D painter, double left, double top, double right, double bottom, Color color)
        {
            Rectangle(painter, left, top, right, bottom);
            painter.fillColor = color;
            painter.Fill();
        }

        private void Outline(Painter2D painter, double left, double top, double right, double bottom, Color color)
        {
            Rectangle(painter, left, top, right, bottom);
            painter.strokeColor = color;
            painter.lineWidth = 1.4f;
            painter.Stroke();
        }

        private void Rectangle(Painter2D painter, double left, double top, double right, double bottom)
        {
            painter.BeginPath();
            painter.MoveTo(Point(left, top));
            painter.LineTo(Point(right, top));
            painter.LineTo(Point(right, bottom));
            painter.LineTo(Point(left, bottom));
            painter.ClosePath();
        }

        private void Line(Painter2D painter, double x1, double y1, double x2, double y2, float width, Color color)
        {
            painter.BeginPath();
            painter.MoveTo(Point(x1, y1));
            painter.LineTo(Point(x2, y2));
            painter.lineWidth = width;
            painter.strokeColor = color;
            painter.Stroke();
        }

        private void Disc(Painter2D painter, double x, double y, double radius, Color color)
        {
            painter.BeginPath();
            painter.Arc(Point(x, y), (float)radius * _scale, 0f, 360f);
            painter.fillColor = color;
            painter.Fill();
        }

        private void Ring(Painter2D painter, double x, double y, double radius, Color color, float width)
        {
            painter.BeginPath();
            painter.Arc(Point(x, y), (float)radius * _scale, 0f, 360f);
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.Stroke();
        }

        private Vector2 Point(double x, double y) => new Vector2((float)x * _scaleX, (float)y * _scaleY);

        private static Color Alpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
    }
}
