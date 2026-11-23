using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using MothInMuseum.Core;

namespace MothInMuseum.Gameplay
{
    internal sealed class HallLesson : VisualElement
    {
        private readonly HallSimulation _replay;
        private readonly HallView _preview;
        private readonly HallLayout _layout;
        private readonly List<int> _toggles = new List<int>();
        private double _startedAt;

        public HallLesson(int number, MuseumLevel level, MuseumText text, System.Action dismiss)
        {
            _layout = level.Layout;

            AddToClassList("lesson-overlay");
            var card = new VisualElement();
            card.AddToClassList("lesson-card");
            var title = new Label(text.Get("lessonTitle" + number));
            MuseumMenuView.ApplyHeadingFont(title);
            title.AddToClassList("lesson-title");
            card.Add(title);

            var stage = new VisualElement { pickingMode = PickingMode.Ignore };
            stage.AddToClassList("lesson-motion");
            _replay = new HallSimulation(level.Layout);
            _preview = new HallView(stage, level, text, _ => { }, () => { }, () => { }, readOnly: true, showHeader: false);
            card.Add(stage);

            var description = new Label(text.Get("lessonBody" + number));
            description.AddToClassList("lesson-text");
            card.Add(description);
            var accept = new Button(dismiss) { text = text.Get("lessonDone") };
            accept.AddToClassList("primary-action");
            card.Add(accept);
            Add(card);

            RegisterCallback<AttachToPanelEvent>(_ =>
            {
                _startedAt = Time.realtimeSinceStartupAsDouble;
                UpdateReplay();
                schedule.Execute(accept.Focus);
            });
            schedule.Execute(UpdateReplay).Every(33);
        }

        private void UpdateReplay()
        {
            var elapsedSteps = (int)((Time.realtimeSinceStartupAsDouble - _startedAt) * HallLayout.StepsPerSecond);
            var frame = _layout.DemoFrom + elapsedSteps % (_layout.DemoTo - _layout.DemoFrom);
            if (_replay.NextStep > frame) _replay.Restart();
            while (_replay.NextStep < frame && _replay.State == AttemptState.Flying)
                StepReplay();
            _preview.Render(_replay);
        }

        private void StepReplay()
        {
            _toggles.Clear();
            for (var index = 0; index < _layout.DemoSteps.Count; index++)
            {
                if (_layout.DemoSteps[index] != _replay.NextStep) continue;
                var selected = _layout.DemoLights[index] - 1;
                for (var lamp = 0; lamp < _layout.Lights.Count; lamp++)
                    if (_replay.IsLit(lamp) != (lamp == selected)) _toggles.Add(lamp);
                break;
            }
            _replay.StepLights(_toggles);
        }
    }
}
