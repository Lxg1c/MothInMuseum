using System;
using System.Collections.Generic;
using System.IO;
using MothInMuseum.Core;
using NUnit.Framework;

namespace MothInMuseum.Tests
{
    public sealed class HallSimulationTests
    {
        private const string LayoutPath = "_Project/Tests/EditMode/Fixtures/LegacyNightHall.json";

        [TestCase(1, false, "0,1,80,3")]
        [TestCase(1, true, "0,1,85,2,200,3")]
        [TestCase(2, false, "0,1,65,2,260,3")]
        [TestCase(2, true, "0,1,65,2,140,4,260,3")]
        [TestCase(3, false, "0,1,140,2,275,3")]
        [TestCase(3, true, "0,1,140,2,275,4,430,2,725,3")]
        [TestCase(4, false, "0,1,78,2,265,3")]
        [TestCase(4, true, "0,1,78,2,355,3")]
        [TestCase(5, false, "0,1,125,2,710,3,950,5")]
        [TestCase(5, true, "0,1,125,2,560,3,654,4,730,3,890,5")]
        public void RedesignedHallsHaveSeparateVerifiedRoutes(int level, bool findsStar, string actions)
        {
            var layout = ReadRedesignedHall(level);
            var simulation = new HallSimulation(layout);
            var commands = Array.ConvertAll(actions.Split(','), int.Parse);
            var next = 0;
            var lit = -1;
            var toggles = new List<int>();
            for (var step = 0; step < 1600 && simulation.State != AttemptState.Won; step++)
            {
                toggles.Clear();
                if (next < commands.Length && commands[next] == step)
                {
                    if (lit >= 0 && simulation.IsLit(lit)) toggles.Add(lit);
                    lit = commands[next + 1] - 1;
                    toggles.Add(lit);
                    next += 2;
                }
                simulation.StepLights(toggles);
            }

            Assert.That(simulation.State, Is.EqualTo(AttemptState.Won));
            Assert.That(simulation.CollectedStar, Is.EqualTo(findsStar));
            Assert.That(simulation.Result.Stars, Is.EqualTo(findsStar ? 3 : 2));
        }

        [Test]
        public void TwoTimedLampsExpireIndependentlyInTheMoonHall()
        {
            var layout = ReadRedesignedHall(5);
            var simulation = new HallSimulation(layout);
            simulation.StepLights(new[] { 2, 3, 3 });
            Assert.That(simulation.Remaining(2), Is.EqualTo(480));
            Assert.That(simulation.Remaining(3), Is.EqualTo(204));
            while (simulation.NextStep <= 204) simulation.Step();
            Assert.That(simulation.IsLit(2), Is.True);
            Assert.That(simulation.IsLit(3), Is.False);
            Assert.That(simulation.Remaining(2), Is.EqualTo(276));
        }

        private static HallLayout ReadRedesignedHall(int level) => new HallLayout(level == 1
            ? ReadJson<HallConfig>("_Project/Gameplay/NightHall.json")
            : ReadJson<CampaignDocument>("_Project/Gameplay/Resources/MuseumLevels.json").levels[level - 2].layout);

        [TestCase(1, 100, -1, -1, true)]
        [TestCase(2, 100, -1, -1, true)]
        [TestCase(3, 116, 154, 211, true)]
        [TestCase(4, 122, -1, 290, true)]
        [TestCase(5, 125, 172, 189, true)]
        [TestCase(3, 116, 154, -1, false)]
        [TestCase(5, 125, 172, -1, false)]
        public void CampaignUsesBothAutomaticAndManualHandoffs(int level, int handoff, int spotlight,
            int timedOff, bool reachesPassage)
        {
            var layout = new HallLayout(ReadHall(level));
            var simulation = new HallSimulation(layout);
            Assert.That(layout.LitAtStart & Lamps.Ordinary, Is.EqualTo(Lamps.None));
            Assert.That(layout.IsInSpotlight(layout.Lamp2), Is.EqualTo(level != 3 && level != 5));
            for (var step = 0; step < 800 && simulation.State == AttemptState.Flying; step++)
            {
                var command = Lamps.None;
                if (step == 0) command = Lamps.Ordinary;
                if (step == handoff) command = Lamps.Ordinary | Lamps.Timed;
                if (step == spotlight) command = Lamps.Spotlight;
                if (step == timedOff) command = Lamps.Timed;
                simulation.Step(command);
                Assert.That(simulation.InWind, Is.False, $"Level {level}, step {step}");
            }

            if (!reachesPassage)
            {
                Assert.That(simulation.State, Is.EqualTo(AttemptState.Flying));
                Assert.That((simulation.Position - layout.Lamp2).LengthSquared, Is.Zero);
                Assert.That(simulation.Target, Is.EqualTo(FlightTarget.None));
                simulation.Step(Lamps.Ordinary);
                Assert.That(simulation.Target, Is.EqualTo(FlightTarget.Ordinary));
                return;
            }

            Assert.That(simulation.State, Is.EqualTo(AttemptState.Departing));
            for (var step = 0; step < HallSimulation.DepartureSteps - 1; step++) simulation.Step();
            Assert.That(simulation.State, Is.EqualTo(AttemptState.Departing));
            simulation.Step();
            Assert.That(simulation.State, Is.EqualTo(AttemptState.Won));
            Assert.That(simulation.Result.Stars, Is.EqualTo(3));
            Assert.That(simulation.Result.Points, Is.EqualTo(175));
            if (layout.PassageTop)
            {
                Assert.That(simulation.Position.Y, Is.EqualTo(-54).Within(0.001));
                Assert.That(simulation.Position.X, Is.EqualTo(layout.Exit.X).Within(0.001));
            }
            else
            {
                Assert.That(simulation.Position.X, Is.EqualTo(level == 5 ? layout.Exit.X + 4 : layout.Width + 54));
            }
        }

        [TestCase(1, 50, -1, 102)]
        [TestCase(2, 50, -1, 102)]
        [TestCase(3, 66, 154, 90)]
        [TestCase(4, 72, -1, 176)]
        [TestCase(5, 75, 172, 161)]
        public void EveryHallCanBeClearedWithoutTheBonus(int level, int handoff, int spotlight, int timedOff)
        {
            var simulation = new HallSimulation(new HallLayout(ReadHall(level)));
            for (var step = 0; step < 800 && simulation.State != AttemptState.Won; step++)
            {
                var command = Lamps.None;
                if (step == 0) command |= Lamps.Ordinary;
                if (step == handoff) command |= Lamps.Ordinary | Lamps.Timed;
                if (step == spotlight) command |= Lamps.Spotlight;
                if (step == timedOff) command |= Lamps.Timed;
                simulation.Step(command);
            }

            Assert.That(simulation.State, Is.EqualTo(AttemptState.Won));
            Assert.That(simulation.CollectedStar, Is.False);
            Assert.That(simulation.Result.Stars, Is.EqualTo(2));
        }

        [Test]
        public void MineralHallReversesTheScreenDirectionOfTheRoute()
        {
            var layout = new HallLayout(ReadHall(2));
            Assert.That(layout.ToScreen(layout.Start).X, Is.GreaterThan(layout.Width / 2));
            Assert.That(layout.ToScreen(layout.Exit).X, Is.LessThan(layout.Width / 2));
        }

        [TestCase(false, 601, 1, 100)]
        [TestCase(false, 600, 2, 125)]
        [TestCase(true, 601, 2, 150)]
        [TestCase(true, 600, 3, 175)]
        public void ResultsRewardTheOptionalStarAndTimeIndependently(bool found, int steps, int stars, int points)
        {
            var result = new HallResult(steps, 600, found);
            Assert.That(result.Stars, Is.EqualTo(stars));
            Assert.That(result.Points, Is.EqualTo(points));
        }

        [Test]
        public void CollectibleAndClockFreezeInPauseAndResetOnRestart()
        {
            var config = ReadHall(1);
            config.collectible = config.mothStart;
            var simulation = new HallSimulation(new HallLayout(config));
            simulation.Pause();
            simulation.Step(Lamps.Ordinary);
            Assert.That(simulation.Result.Steps, Is.Zero);
            Assert.That(simulation.CollectedStar, Is.False);
            simulation.Resume();
            simulation.Step(Lamps.Ordinary);
            Assert.That(simulation.CollectedStar, Is.True);
            simulation.Restart();
            Assert.That(simulation.CollectedStar, Is.False);
            Assert.That(simulation.Result.Steps, Is.Zero);
        }

        [TestCase(284, FlightTarget.Ordinary)]
        [TestCase(284.01, FlightTarget.None)]
        public void OrdinaryLampOnlyAcquiresTheMothWithinItsRadius(double distance, FlightTarget target)
        {
            var config = ReadHall(1);
            config.litAtStart = (int)Lamps.Ordinary;
            config.mothStart = new HallConfig.Point { x = config.lamp1.x + distance, y = config.lamp1.y };
            var simulation = new HallSimulation(new HallLayout(config));
            Assert.That(simulation.Target, Is.EqualTo(target));
        }

        [TestCase(2, 195, 504)]
        [TestCase(5, 338, 500)]
        [TestCase(5, 339, 677)]
        [TestCase(5, 333, 500)]
        [TestCase(5, 355, 677)]
        public void TheFirstPaneFromTheFanStopsTheWind(int level, double y, double boundary)
        {
            var layout = new HallLayout(ReadHall(level));
            Assert.That(layout.WindLeftAt(y), Is.EqualTo(boundary));
            Assert.That(layout.IsInWind(new HallPoint(boundary, y)), Is.True);
            Assert.That(layout.IsInWind(new HallPoint(boundary - 0.1, y)), Is.False);
        }

        [Test]
        public void AFlutteringTrailUsesTheNearestPaneAcrossItsFullHeight()
        {
            var layout = new HallLayout(ReadHall(5));
            Assert.That(layout.WindLeftAt(321, 338), Is.EqualTo(500));
            Assert.That(layout.WindLeftAt(332, 341), Is.EqualTo(677));
        }

        [Test]
        public void ArchiveRailCanRecoverAfterMissingTheBeam()
        {
            var layout = new HallLayout(ReadHall(4));
            Assert.That(layout.PositionOf(FlightTarget.Timed, 0).X, Is.EqualTo(365));
            Assert.That(layout.PositionOf(FlightTarget.Timed, 245).X, Is.EqualTo(645));
            var simulation = new HallSimulation(layout);
            for (var step = 0; step < 1150 && simulation.State == AttemptState.Flying; step++)
            {
                var command = step switch
                {
                    0 or 445 => Lamps.Ordinary,
                    122 or 568 => Lamps.Ordinary | Lamps.Timed,
                    730 => Lamps.Timed,
                    _ => Lamps.None
                };
                simulation.Step(command);
                if (step == 434)
                {
                    Assert.That(simulation.Target, Is.EqualTo(FlightTarget.None));
                    Assert.That(layout.IsInSpotlight(simulation.Position), Is.False);
                }
                if (step == 445) Assert.That(simulation.Target, Is.EqualTo(FlightTarget.Ordinary));
            }
            Assert.That(simulation.State, Is.EqualTo(AttemptState.Departing));
        }

        [TestCase(475, false)]
        [TestCase(560, true)]
        public void TheMineralHallPaneSheltersTheMothOnItsLeft(double x, bool inWind)
        {
            var config = ReadHall(2);
            config.mothStart = new HallConfig.Point { x = x, y = 195 };
            config.litAtStart = 0;
            config.searchInDark = false;
            var layout = new HallLayout(config);
            var simulation = new HallSimulation(layout);
            simulation.Step();
            Assert.That(simulation.InWind, Is.EqualTo(inWind));
            Assert.That(simulation.Position.X, Is.EqualTo(inWind ? x - layout.WindSpeed * HallLayout.StepSeconds : x));
        }

        [Test]
        public void DarkSearchMovesLocallyAndYieldsToNewLight()
        {
            var layout = new HallLayout(ReadHall(3));
            var simulation = new HallSimulation(layout);
            var maxDistance = 0d;
            for (var step = 0; step < 540; step++)
            {
                simulation.Step();
                maxDistance = Math.Max(maxDistance, (simulation.Position - layout.Start).LengthSquared);
                Assert.That(layout.FlightBounds.Contains(simulation.Position), Is.True);
                Assert.That(simulation.Target, Is.EqualTo(FlightTarget.None));
            }
            Assert.That(maxDistance, Is.GreaterThan(25 * 25).And.LessThan(58 * 58));
            simulation.Step(Lamps.Timed);
            Assert.That(simulation.Target, Is.EqualTo(FlightTarget.Timed));
        }

        [Test]
        public void GlassBlocksMotionAndLetsTheMothGoAround()
        {
            var config = ReadReferenceConfig();
            config.litAtStart = 0;
            config.mothStart = new HallConfig.Point { x = 440, y = 200 };
            config.lamp1 = new HallConfig.Point { x = 450, y = 110 };
            config.lamp2 = new HallConfig.Point { x = 550, y = 200 };
            config.glassPanels = new[] { new HallConfig.Area { left = 478, top = 150, right = 496, bottom = 245 } };
            var simulation = new HallSimulation(new HallLayout(config));
            for (var step = 0; step < 70; step++) simulation.Step(step == 0 ? Lamps.Timed : Lamps.None);
            Assert.That(simulation.Position.X, Is.EqualTo(478));
            Assert.That(simulation.Velocity.X, Is.Zero);
            for (var step = 0; step < 80; step++)
                simulation.Step(step == 0 ? Lamps.Timed | Lamps.Ordinary : Lamps.None);
            Assert.That(simulation.Position.Y, Is.LessThan(150));
            for (var step = 0; step < 120; step++)
                simulation.Step(step == 0 ? Lamps.Timed | Lamps.Ordinary : Lamps.None);
            Assert.That(simulation.Position.X, Is.EqualTo(550));
        }

        [Test]
        public void BeamShutterFollowsStepTimingAndStopsOnPause()
        {
            var config = ReadReferenceConfig();
            config.shutterOpenSteps = 3;
            config.shutterClosedSteps = 2;
            config.mothStart = config.lamp3;
            config.moonArea = new HallConfig.Area { left = 900, right = 959, top = 200, bottom = 399 };
            config.litAtStart = (int)Lamps.Spotlight;
            var simulation = new HallSimulation(new HallLayout(config));
            for (var step = 0; step < 3; step++) simulation.Step();
            Assert.That(simulation.Target, Is.EqualTo(FlightTarget.Spotlight));
            simulation.Step();
            Assert.That(simulation.ShutterOpen, Is.False);
            Assert.That(simulation.Target, Is.EqualTo(FlightTarget.None));
            simulation.Pause();
            simulation.Step();
            Assert.That(simulation.NextStep, Is.EqualTo(4));
            simulation.Resume();
            simulation.Step();
            Assert.That(simulation.ShutterOpen, Is.False);
            simulation.Step();
            Assert.That(simulation.ShutterOpen, Is.True);
            Assert.That(simulation.Target, Is.EqualTo(FlightTarget.Spotlight));
        }
        [Test]
        public void CampaignUnlocksOnlyTheNextHallAndRestoresProgress()
        {
            var progress = new MuseumProgress(5, 0);
            Assert.That(progress.CanEnter(1), Is.True);
            Assert.That(progress.CanEnter(0), Is.False);
            Assert.That(progress.CanEnter(2), Is.False);
            Assert.That(progress.Complete(2), Is.False);
            for (var level = 1; level <= progress.LevelCount; level++)
            {
                Assert.That(progress.Complete(level), Is.True);
                Assert.That(progress.Complete(level), Is.False);
                progress = new MuseumProgress(5, progress.Completed);
                Assert.That(progress.CanEnter(1), Is.True);
                Assert.That(progress.Unlocked, Is.EqualTo(Math.Min(level + 1, 5)));
            }
            Assert.That(progress.CanEnter(6), Is.False);
        }

        [Test]
        public void FastestRunKeepsTheStarsAndPointsFromTheSameAttempt()
        {
            var progress = new MuseumProgress(5, 1);
            Assert.That(progress.TryGetBest(1, out _), Is.False);
            Assert.That(progress.RecordBest(2, new HallRecord(360, 3, 175)), Is.False);
            Assert.That(progress.RecordBest(1, new HallRecord(0, 3, 175)), Is.False);
            Assert.That(progress.RecordBest(1, new HallRecord(420, 2, 125)), Is.True);
            Assert.That(progress.RecordBest(1, new HallRecord(480, 3, 175)), Is.False);
            Assert.That(progress.RecordBest(1, new HallRecord(420, 3, 175)), Is.False);
            Assert.That(progress.TryGetBest(1, out var first), Is.True);
            Assert.That(first.Steps, Is.EqualTo(420));
            Assert.That(first.Stars, Is.EqualTo(2));
            Assert.That(first.Points, Is.EqualTo(125));

            Assert.That(progress.RecordBest(1, new HallRecord(390, 3, 175)), Is.True);
            Assert.That(progress.TryGetBest(1, out var faster), Is.True);
            Assert.That(faster.Steps, Is.EqualTo(390));
            Assert.That(faster.Stars, Is.EqualTo(3));
            Assert.That(faster.Points, Is.EqualTo(175));
            Assert.That(progress.TryGetBest(2, out _), Is.False);
        }

        [TestCase(-1, 0, 1)]
        [TestCase(22, 5, 5)]
        public void SavedProgressIsClampedToTheCampaign(int saved, int completed, int unlocked)
        {
            var progress = new MuseumProgress(5, saved);
            Assert.That(progress.Completed, Is.EqualTo(completed));
            Assert.That(progress.Unlocked, Is.EqualTo(unlocked));
        }

        [TestCase("A", 420, true, false)]
        [TestCase("B", 840, true, false)]
        [TestCase("C", 600, false, true)]
        [TestCase("D", 560, true, true)]
        [TestCase("D-late", 1040, true, true)]
        [TestCase("E", 420, true, false)]
        [TestCase("Early", 600, false, true)]
        public void RouteMatchesDesign(string route, int lastStep, bool departs, bool wind)
        {
            const Lamps handoffToTimed = Lamps.Ordinary | Lamps.Timed;
            var commands = route switch
            {
                "A" => new Dictionary<int, Lamps> { [100] = handoffToTimed, [152] = Lamps.Timed },
                "B" => new Dictionary<int, Lamps> { [100] = handoffToTimed, [400] = Lamps.Ordinary, [520] = handoffToTimed, [572] = Lamps.Timed },
                "C" => new Dictionary<int, Lamps> { [100] = Lamps.Ordinary },
                "D" => new Dictionary<int, Lamps> { [100] = Lamps.Ordinary, [230] = Lamps.Timed, [310] = Lamps.Timed },
                "D-late" => new Dictionary<int, Lamps> { [100] = Lamps.Ordinary, [650] = Lamps.Timed, [741] = Lamps.Timed },
                "E" => new Dictionary<int, Lamps> { [75] = handoffToTimed, [134] = Lamps.Timed },
                "Early" => new Dictionary<int, Lamps> { [100] = handoffToTimed, [110] = Lamps.Timed },
                _ => throw new ArgumentException(nameof(route))
            };
            var layout = new HallLayout(ReadReferenceConfig());
            var simulation = new HallSimulation(layout);
            var touchedWind = false;
            var landedAtStart = false;
            double? windEntryX = null;
            var windRecoil = 0d;

            for (var step = 0; step <= lastStep && simulation.State == AttemptState.Flying; step++)
            {
                commands.TryGetValue(step, out var toggles);
                if (step == 100 && route != "E") Assert.That(landedAtStart, Is.True);
                if (route == "B" && step == 400)
                {
                    Assert.That((simulation.Position - layout.Lamp2).LengthSquared, Is.Zero);
                    Assert.That(simulation.Lit, Is.EqualTo(Lamps.Spotlight));
                    Assert.That(simulation.Target, Is.EqualTo(FlightTarget.None));
                }

                var previousX = simulation.Position.X;
                simulation.Step(toggles);
                touchedWind |= simulation.InWind;
                if (simulation.InWind)
                {
                    windEntryX ??= previousX;
                    windRecoil = Math.Max(windRecoil, windEntryX.Value - simulation.Position.X);
                }
                landedAtStart |= (simulation.Position - layout.Lamp1).LengthSquared == 0;
            }

            Assert.That(simulation.State, Is.EqualTo(departs ? AttemptState.Departing : AttemptState.Flying));
            if (departs)
            {
                Assert.That(layout.MoonArea.Contains(simulation.Position), Is.True);
                Assert.That(simulation.Lit & Lamps.Spotlight, Is.EqualTo(Lamps.Spotlight));
            }
            Assert.That(touchedWind, Is.EqualTo(wind));
            if (wind) Assert.That(windRecoil, Is.GreaterThanOrEqualTo(20));
            if (route == "E") Assert.That(landedAtStart, Is.False);
        }

        [Test]
        public void HandoffHasAFullSecondOfConsecutiveSuccessfulSteps()
        {
            var layout = new HallLayout(ReadReferenceConfig());
            for (var switchStep = 124; switchStep < 184; switchStep++)
            {
                var simulation = new HallSimulation(layout);
                for (var step = 0; step <= 440 && simulation.State == AttemptState.Flying; step++)
                {
                    var command = step == 100 ? Lamps.Ordinary | Lamps.Timed : Lamps.None;
                    if (step == switchStep) command = Lamps.Timed;
                    simulation.Step(command);
                    Assert.That(simulation.InWind, Is.False, $"Switch at step {switchStep}");
                }
                Assert.That(simulation.State, Is.EqualTo(AttemptState.Departing), $"Switch at step {switchStep}");
            }
        }

        [TestCase(820, 350, true)]
        [TestCase(282, 350, true)]
        [TestCase(325, 260, true)]
        [TestCase(355, 65, false)]
        [TestCase(145, 350, false)]
        [TestCase(281, 350, false)]
        [TestCase(320, 100, false)]
        [TestCase(200, 350, false)]
        public void SpotlightUsesRadialSector(double x, double y, bool expected)
        {
            var layout = new HallLayout(ReadReferenceConfig());
            Assert.That(layout.IsInSpotlight(new HallPoint(x, y)), Is.EqualTo(expected));
        }

        [Test]
        public void LowerLampWinsTieAndChangesInTheToggleStep()
        {
            var simulation = At(340, 162.5, Lamps.Ordinary);
            simulation.Step(Lamps.Timed);
            Assert.That(simulation.Target, Is.EqualTo(FlightTarget.Ordinary));
            simulation.Step(Lamps.Ordinary);
            Assert.That(simulation.Target, Is.EqualTo(FlightTarget.Timed));
        }

        [Test]
        public void TimerExpiresBeforeInputOnItsLastStep()
        {
            var simulation = new HallSimulation(new HallLayout(ReadReferenceConfig()));
            simulation.Step(Lamps.Timed);
            Assert.That(simulation.TimerStepsRemaining, Is.EqualTo(240));
            while (simulation.NextStep < 240) simulation.Step();
            Assert.That(simulation.Lit & Lamps.Timed, Is.EqualTo(Lamps.Timed));

            simulation.Step(Lamps.Timed);
            Assert.That(simulation.TimerStepsRemaining, Is.EqualTo(240));
            while (simulation.NextStep <= 480) simulation.Step();
            Assert.That(simulation.Lit & Lamps.Timed, Is.EqualTo(Lamps.None));
        }

        [Test]
        public void PauseFreezesTheModelAndRestartClearsState()
        {
            var simulation = new HallSimulation(new HallLayout(ReadReferenceConfig()));
            simulation.Step(Lamps.Timed);
            var position = simulation.Position;
            simulation.Pause();
            simulation.Step(Lamps.Timed | Lamps.Ordinary);
            Assert.That(simulation.NextStep, Is.EqualTo(1));
            Assert.That(simulation.TimerStepsRemaining, Is.EqualTo(240));
            Assert.That((simulation.Position - position).LengthSquared, Is.Zero);

            simulation.Resume();
            simulation.Step();
            Assert.That(simulation.NextStep, Is.EqualTo(2));
            simulation.Pause();
            simulation.Restart();
            Assert.That(simulation.State, Is.EqualTo(AttemptState.Flying));
            Assert.That(simulation.NextStep, Is.Zero);
            Assert.That(simulation.TimerStepsRemaining, Is.Zero);
            Assert.That(simulation.Lit, Is.EqualTo(Lamps.Ordinary | Lamps.Spotlight));
            Assert.That(simulation.Position.X, Is.EqualTo(145));
            Assert.That(simulation.Position.Y, Is.EqualTo(350));
        }

        [TestCase(300, true)]
        [TestCase(299, false)]
        public void WindIncludesTheRectangleEdge(double x, bool inWind)
        {
            var simulation = At(x, 300, Lamps.None);
            simulation.Step();
            Assert.That(simulation.InWind, Is.EqualTo(inWind));
            Assert.That(simulation.Position.X, Is.EqualTo(x - (inWind ? 185d / 60 : 0)).Within(1e-8));
        }

        [Test]
        public void WindEffectUsesSixInsideAndNineOutsideSteps()
        {
            var simulation = At(320, 345, Lamps.None);
            for (var i = 0; i < 5; i++) simulation.Step();
            Assert.That(simulation.WindEmphasis, Is.False);
            simulation.Step();
            Assert.That(simulation.WindEmphasis, Is.True);
            while (simulation.InWind) simulation.Step();
            for (var i = 1; i < 8; i++) simulation.Step();
            Assert.That(simulation.WindEmphasis, Is.True);
            simulation.Step();
            Assert.That(simulation.WindEmphasis, Is.False);
        }

        [TestCase(770, 230, Lamps.Spotlight, AttemptState.Departing)]
        [TestCase(770, 400, Lamps.Ordinary, AttemptState.Departing)]
        [TestCase(946, 350, Lamps.None, AttemptState.Departing)]
        [TestCase(769.9, 350, Lamps.None, AttemptState.Flying)]
        [TestCase(770, 229.9, Lamps.None, AttemptState.Flying)]
        [TestCase(770, 400.1, Lamps.None, AttemptState.Flying)]
        public void DepartureUsesTheInclusiveMoonArea(double x, double y, Lamps initial, AttemptState expected)
        {
            var simulation = At(x, y, initial);
            Assert.That(simulation.State, Is.EqualTo(expected));
        }

        [Test]
        public void EnteringMoonAreaStartsDepartureOnTheSameStepWithSpotlightOn()
        {
            var simulation = At(769.9, 350, Lamps.Spotlight);
            Assert.That(simulation.State, Is.EqualTo(AttemptState.Flying));

            simulation.Step();
            Assert.That(simulation.State, Is.EqualTo(AttemptState.Departing));
            Assert.That(simulation.Position.X, Is.GreaterThanOrEqualTo(770));
            Assert.That(simulation.NextStep, Is.EqualTo(1));
            Assert.That(simulation.Lit, Is.EqualTo(Lamps.Spotlight));

            simulation.Pause();
            simulation.Step(Lamps.Spotlight);
            Assert.That(simulation.State, Is.EqualTo(AttemptState.Departing));
            Assert.That(simulation.DepartureStep, Is.EqualTo(1));
            Assert.That(simulation.NextStep, Is.EqualTo(1));
            Assert.That(simulation.Lit, Is.EqualTo(Lamps.Spotlight));
        }

        [Test]
        public void DeparturePassesThroughWindowBeforeFinishingAndCanBeReplayed()
        {
            var layout = new HallLayout(ReadReferenceConfig());
            var simulation = At(770, 350, Lamps.Spotlight);
            Assert.That(simulation.DepartureStep, Is.Zero);
            var entry = simulation.Position;

            simulation.Step();
            Assert.That(simulation.Position.X, Is.GreaterThan(entry.X).And.LessThan(layout.Exit.X));
            for (var step = 1; step < 30; step++) simulation.Step();
            Assert.That((simulation.Position - layout.Exit).LengthSquared, Is.Zero);
            Assert.That(simulation.State, Is.EqualTo(AttemptState.Departing));

            for (var step = 30; step < 44; step++) simulation.Step();
            Assert.That(simulation.Position.X, Is.GreaterThan(layout.Exit.X));
            Assert.That(simulation.Position.Y, Is.LessThan(layout.Exit.Y));
            Assert.That(simulation.State, Is.EqualTo(AttemptState.Departing));
            simulation.Step();
            Assert.That(simulation.State, Is.EqualTo(AttemptState.Won));
            Assert.That(simulation.DepartureStep, Is.EqualTo(45));
            Assert.That(simulation.Position.X, Is.EqualTo(layout.Exit.X + 4));
            Assert.That(simulation.Position.Y, Is.EqualTo(layout.Exit.Y - 12));
            Assert.That(layout.FlightBounds.Contains(simulation.Position), Is.True);
            Assert.That(simulation.Lit, Is.EqualTo(Lamps.Spotlight));

            simulation.Step(Lamps.Spotlight);
            Assert.That(simulation.DepartureStep, Is.EqualTo(45));
            Assert.That(simulation.Lit, Is.EqualTo(Lamps.Spotlight));
            simulation.Restart();
            Assert.That(simulation.State, Is.EqualTo(AttemptState.Departing));
            Assert.That(simulation.DepartureStep, Is.Zero);
            Assert.That((simulation.Position - entry).LengthSquared, Is.Zero);
        }

        [Test]
        public void InvalidWindOrWindowConfigurationIsRejected()
        {
            var config = ReadReferenceConfig();
            config.windSpeed = config.speed;
            Assert.Throws<ArgumentException>(() => new HallLayout(config));
            config = ReadReferenceConfig();
            config.exit.x = config.moonArea.left - 1;
            Assert.Throws<ArgumentException>(() => new HallLayout(config));
        }

        private static HallSimulation At(double x, double y, Lamps lights)
        {
            var config = ReadReferenceConfig();
            config.mothStart = new HallConfig.Point { x = x, y = y };
            config.litAtStart = (int)lights;
            return new HallSimulation(new HallLayout(config));
        }

        [Serializable]
        private sealed class CampaignDocument
        {
            public CampaignHall[] levels = Array.Empty<CampaignHall>();
        }

        [Serializable]
        private sealed class CampaignHall
        {
            public HallConfig layout = new HallConfig();
        }

        private static CampaignDocument ReadCampaign() =>
            ReadJson<CampaignDocument>("_Project/Tests/EditMode/Fixtures/LegacyMuseumLevels.json");

        private static HallConfig ReadHall(int level) =>
            level == 1 ? ReadJson<HallConfig>(LayoutPath) : ReadCampaign().levels[level - 2].layout;

        private static HallConfig ReadReferenceConfig()
        {
            // The completed single-hall prototype is the reference for its edge and timing regressions.
            var config = ReadHall(1);
            config.litAtStart = (int)(Lamps.Ordinary | Lamps.Spotlight);
            config.beamRange = 538;
            config.ordinaryRange = 0;
            config.searchInDark = false;
            config.edgePassage = false;
            return config;
        }

        private static T ReadJson<T>(string relativePath)
        {
#if UNITY_EDITOR
            var path = Path.Combine(UnityEngine.Application.dataPath, relativePath);
            return UnityEngine.JsonUtility.FromJson<T>(File.ReadAllText(path));
#else
            var path = Path.Combine("Assets", relativePath);
            var options = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };
            return System.Text.Json.JsonSerializer.Deserialize<T>(File.ReadAllText(path), options);
#endif
        }
    }
}
