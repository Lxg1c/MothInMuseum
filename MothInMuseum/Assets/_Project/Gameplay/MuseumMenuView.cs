using System;
using MothInMuseum.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace MothInMuseum.Gameplay
{
    internal enum MuseumScreen { Title, Levels, Settings }

    internal static class MuseumMenuView
    {
        private static Font _titleFont;

        public static void Build(VisualElement root, MuseumLevel[] levels, MuseumProgress progress,
            MuseumText text, MuseumScreen screen, Action onContinue, Action<int> onEnter, Action onBack,
            Action onSettings, Action onExit, Action<bool> onLanguage, float music, Action<float> onMusic,
            float effects, Action<float> onEffects, bool focusSettings = false, Action onRestart = null)
        {
            var menu = new VisualElement();
            menu.AddToClassList("museum-menu");
            menu.EnableInClassList("title-screen", screen == MuseumScreen.Title);
            menu.EnableInClassList("subpage-screen", screen != MuseumScreen.Title);
            menu.EnableInClassList("levels-screen", screen == MuseumScreen.Levels);
            menu.EnableInClassList("settings-screen", screen == MuseumScreen.Settings);
            root.Add(menu);
            var backdrop = new Image
            {
                image = Resources.Load<Texture2D>("Slice/MenuNight"),
                scaleMode = ScaleMode.ScaleAndCrop,
                pickingMode = PickingMode.Ignore
            };
            backdrop.image ??= Resources.Load<Texture2D>("Slice/MuseumBackdrop");
            backdrop.AddToClassList("menu-backdrop");
            menu.Add(backdrop);
            var moth = new Image { pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.ScaleToFit };
            moth.AddToClassList("menu-moth");
            menu.Add(moth);
            var stageShade = new MenuShade();
            menu.Add(stageShade);

            if (screen == MuseumScreen.Settings)
            {
                var header = new VisualElement();
                header.AddToClassList("settings-header");
                var back = Button("←", onBack, "settings-back");
                back.tooltip = $"{text.Get("back")} (Esc)";
                header.Add(back);
                var title = RowLabel(text.Get("settings"), "selector-title");
                ApplyHeadingFont(title);
                header.Add(title);
                menu.Add(header);
            }

            var content = new ScrollView(ScrollViewMode.Vertical)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Auto
            };
            content.AddToClassList("menu-content");
            menu.Add(content);

            menu.RegisterCallback<GeometryChangedEvent>(change =>
            {
                menu.EnableInClassList("menu-compact", change.newRect.width < 780);
                menu.EnableInClassList("menu-short", change.newRect.height < 520);
                AnimateMoth(menu, backdrop, moth);
            });
            moth.schedule.Execute(() => AnimateMoth(menu, backdrop, moth)).Every(28);

            if (screen == MuseumScreen.Title)
            {
                BuildTitle(menu, content, progress, text, onContinue, onSettings, onExit, focusSettings);
                return;
            }

            switch (screen)
            {
                case MuseumScreen.Levels:
                    var title = RowLabel(text.Get("halls"), "selector-title");
                    ApplyHeadingFont(title);
                    content.Add(title);
                    AddLevels(content, levels, progress, text, onEnter, onBack);
                    break;
                case MuseumScreen.Settings:
                    AddSettings(content, text, onLanguage, music, onMusic, effects, onEffects);
                    if (onRestart != null)
                        content.Add(Button(text.Get("restart"), onRestart, "settings-action"));
                    var quit = Button(text.Get("exit"), onExit, "settings-action");
                    quit.AddToClassList("settings-quit");
                    content.Add(quit);
                    break;
            }
        }

        private static void BuildTitle(VisualElement menu, ScrollView content, MuseumProgress progress, MuseumText text,
            Action onContinue, Action onSettings, Action onExit, bool focusSettings)
        {
            var title = RowLabel(text.Get("title"), "menu-title");
            ApplyHeadingFont(title);
            menu.RegisterCallback<GeometryChangedEvent>(change =>
            {
                var widthSize = change.newRect.width * (text.English ? .055f : .073f);
                var heightSize = change.newRect.height * .20f;
                title.style.fontSize = Mathf.Clamp(Mathf.Min(widthSize, heightSize), 22, text.English ? 102 : 128);
            });
            content.Add(title);
            var goal = RowLabel(text.Get("subtitle"), "menu-goal");
            content.Add(goal);

            var controls = new VisualElement();
            controls.AddToClassList("menu-title-controls");
            title.RegisterCallback<GeometryChangedEvent>(change =>
            {
                var width = Mathf.Max(change.newRect.width, 264);
                goal.style.width = width;
                controls.style.width = Mathf.Min(width, 600);
            });
            var play = Button(text.Get(progress.Completed == 0 ? "new" : "continue"), onContinue, "menu-continue");
            play.Add(RowLabel("→", "menu-continue-arrow"));
            controls.Add(play);
            var secondary = new VisualElement();
            secondary.AddToClassList("menu-secondary-actions");
            var settings = Button(text.Get("settings"), onSettings, "menu-secondary");
            settings.AddToClassList("menu-settings-button");
            secondary.Add(settings);
            secondary.Add(Button(text.Get("exit"), onExit, "menu-secondary"));
            controls.Add(secondary);
            content.Add(controls);
            var initial = focusSettings ? settings : play;
            initial.schedule.Execute(initial.Focus);
        }

        internal static void ApplyHeadingFont(Label label)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (_titleFont == null) _titleFont = Resources.Load<Font>("WebFonts/PT_Serif-Web-Regular");
#else
            if (_titleFont == null) _titleFont = Font.CreateDynamicFontFromOSFont("Georgia", 80);
#endif
            if (_titleFont != null) label.style.unityFontDefinition = FontDefinition.FromFont(_titleFont);
        }

        private static void AnimateMoth(VisualElement menu, Image backdrop, Image moth)
        {
            var width = menu.contentRect.width;
            var height = menu.contentRect.height;
            if (width <= 0 || height <= 0 || backdrop.image == null) return;

            var clock = Time.realtimeSinceStartupAsDouble;
            var phase = (float)(clock % 12 / 12 * (Math.PI * 2));
            var sourceScale = Mathf.Max(width / backdrop.image.width, height / backdrop.image.height);
            var centerX = width * .5f + (.655f + .073f * Mathf.Sin(phase) - .5f) * backdrop.image.width * sourceScale;
            var centerY = height * .5f + (.478f + .077f * Mathf.Sin(phase * 2) - .5f) * backdrop.image.height * sourceScale;
            var size = Mathf.Clamp(height * .125f, 43, 112);
            moth.style.width = size;
            moth.style.height = size * .86f;
            moth.style.left = Mathf.Clamp(centerX, width * .58f, width - size * .5f) - size * .5f;
            moth.style.top = centerY - size * .43f;
            moth.style.scale = new Scale(new Vector2(Mathf.Cos(phase) >= 0 ? 1 : -1, 1));
            moth.style.rotate = new Rotate(new Angle(Mathf.Cos(phase * 2) * 11));
            var frame = MothFrames.At((int)(clock % 64 * HallLayout.StepsPerSecond));
            if (moth.image != frame) moth.image = frame;
        }

        private static void AddLevels(VisualElement content, MuseumLevel[] levels, MuseumProgress progress,
            MuseumText text, Action<int> onEnter, Action onBack)
        {
            var map = new VisualElement();
            map.AddToClassList("campaign-map");
            content.Add(map);

            var track = new VisualElement { pickingMode = PickingMode.Ignore };
            track.AddToClassList("map-track");
            if (levels.Length > 1)
            {
                var lit = new VisualElement { pickingMode = PickingMode.Ignore };
                lit.AddToClassList("map-track-lit");
                lit.style.width = Length.Percent(100f * (progress.Unlocked - 1) / (levels.Length - 1));
                track.Add(lit);
                map.Add(track);
            }

            var selected = progress.Unlocked;
            var heading = RowLabel("", "map-hall-title");
            ApplyHeadingFont(heading);
            var footer = new VisualElement();
            footer.AddToClassList("map-footer");
            var stats = new VisualElement();
            stats.AddToClassList("map-record");
            stats.Add(RowLabel(text.Get("bestRun"), "map-record-heading"));
            var values = new VisualElement();
            values.AddToClassList("map-record-values");
            var time = AddRecordValue(values, text.Get("recordTime"));
            var stars = AddRecordValue(values, text.Get("recordStars"));
            var points = AddRecordValue(values, text.Get("recordPoints"));
            stats.Add(values);
            footer.Add(stats);

            var dots = new Button[levels.Length];
            void Select(int level)
            {
                selected = level;
                for (var index = 0; index < dots.Length; index++)
                    dots[index].EnableInClassList("map-selected", index + 1 == selected);
                heading.text = levels[selected - 1].DisplayName(text.English);
                var hasBest = progress.TryGetBest(level, out var best);
                stats.style.display = hasBest ? DisplayStyle.Flex : DisplayStyle.None;
                if (!hasBest) return;
                time.text = text.RecordTime(best.Steps);
                stars.text = new string('★', best.Stars) + new string('☆', 3 - best.Stars);
                points.text = best.Points.ToString();
            }

            for (var i = 0; i < levels.Length; i++)
            {
                var level = i + 1;
                var name = levels[i].DisplayName(text.English);
                var available = progress.CanEnter(level);
                var status = text.Get(level <= progress.Completed ? "completed" : available ? "unlocked" : "locked");
                var dot = Button(level.ToString(), () => Select(level), "map-node");
                dot.name = $"hall-{level}";
                dot.tooltip = name + " · " + status;
                dot.SetEnabled(available);
                if (level <= progress.Completed) dot.Add(RowLabel("✓", "map-node-mark"));
                else if (!available) dot.Add(RowLabel("–", "map-node-mark"));
                dot.RegisterCallback<NavigationMoveEvent>(evt =>
                {
                    var next = evt.direction switch
                    {
                        NavigationMoveEvent.Direction.Left => level - 1,
                        NavigationMoveEvent.Direction.Right => level + 1,
                        _ => 0
                    };
                    if (!progress.CanEnter(next)) return;
                    Select(next);
                    dots[next - 1].Focus();
                    evt.StopPropagation();
                });
                dots[i] = dot;
                map.Add(dot);
            }
            content.Add(heading);

            var actions = new VisualElement();
            actions.AddToClassList("map-actions");
            var play = Button(text.Get("playHall"), () => onEnter(selected), "map-play");
            play.AddToClassList("primary-action");
            actions.Add(play);
            actions.Add(Button(text.Get("back"), onBack, "map-back"));
            footer.Add(actions);
            content.Add(footer);
            Select(selected);
            var initial = dots[selected - 1];
            initial.schedule.Execute(initial.Focus);
        }

        private static Label AddRecordValue(VisualElement values, string caption)
        {
            var column = new VisualElement();
            column.AddToClassList("map-record-column");
            column.Add(RowLabel(caption, "map-record-label"));
            var value = RowLabel("", "map-record-value");
            column.Add(value);
            values.Add(column);
            return value;
        }

        private static void AddSettings(VisualElement content, MuseumText text, Action<bool> onLanguage,
            float music, Action<float> onMusic, float effects, Action<float> onEffects)
        {
            var languageLabel = RowLabel(text.Get("language"), "setting-label");
            content.Add(languageLabel);
            var languages = new VisualElement();
            languages.AddToClassList("menu-languages");
            var russian = Button("Русский", () => onLanguage(false), "menu-language");
            var english = Button("English", () => onLanguage(true), "menu-language");
            russian.EnableInClassList("current-language", !text.English);
            english.EnableInClassList("current-language", text.English);
            languages.Add(russian);
            languages.Add(english);
            content.Add(languages);
            content.Add(Volume(text.Get("music"), music, onMusic));
            content.Add(Volume(text.Get("effects"), effects, onEffects));
            var selected = text.English ? english : russian;
            selected.schedule.Execute(selected.Focus);
        }

        private static VisualElement Volume(string label, float value, Action<float> onChange)
        {
            var field = new VisualElement();
            field.AddToClassList("volume-field");
            var caption = new VisualElement();
            caption.AddToClassList("volume-caption");
            var title = RowLabel(label, "setting-label");
            var slider = new SliderInt(0, 100) { value = Mathf.RoundToInt(value * 100), tooltip = label };
            var number = RowLabel($"{slider.value}%", "volume-number");
            caption.Add(title);
            caption.Add(number);
            field.Add(caption);
            field.Add(slider);
            slider.RegisterValueChangedCallback(change =>
            {
                number.text = $"{change.newValue}%";
                onChange(change.newValue / 100f);
            });
            return field;
        }

        private static Label RowLabel(string text, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }

        private static Button Button(string text, Action action, string className)
        {
            var button = new Button(action) { text = text };
            button.AddToClassList(className);
            return button;
        }

        private sealed class MenuShade : VisualElement
        {
            private static readonly ushort[] Indices =
            {
                0, 3, 1, 0, 2, 3, 2, 5, 3, 2, 4, 5, 4, 7, 5, 4, 6, 7
            };

            public MenuShade()
            {
                pickingMode = PickingMode.Ignore;
                AddToClassList("menu-backdrop");
                generateVisualContent += Draw;
            }

            private void Draw(MeshGenerationContext context)
            {
                if (contentRect.width <= 0 || contentRect.height <= 0) return;
                var mesh = context.Allocate(8, Indices.Length);
                var floor = contentRect.height;
                var width = contentRect.width;
                Column(mesh, 0, floor, 210, 240);
                Column(mesh, width * (width < 780 ? .68f : .36f), floor, 170, 224);
                Column(mesh, width * .78f, floor, 0, 95);
                Column(mesh, width, floor, 0, 76);
                mesh.SetAllIndices(Indices);
            }

            private static void Column(MeshWriteData mesh, float x, float floor, byte top, byte bottom)
            {
                mesh.SetNextVertex(new Vertex { position = new Vector3(x, 0, Vertex.nearZ), tint = new Color32(9, 11, 22, top) });
                mesh.SetNextVertex(new Vertex { position = new Vector3(x, floor, Vertex.nearZ), tint = new Color32(9, 11, 22, bottom) });
            }
        }
    }
}
