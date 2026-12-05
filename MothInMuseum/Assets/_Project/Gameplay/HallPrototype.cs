using System.Collections.Generic;
using MothInMuseum.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace MothInMuseum.Gameplay
{
    [ExecuteAlways]
    public sealed class HallPrototype : MonoBehaviour
    {
        private const string ProgressKey = "MothInMuseum.Campaign.Completed";
        private const string RecordsKey = "MothInMuseum.Campaign.Best";
        private const string LanguageKey = "MothInMuseum.Settings.English";
        private const string MusicKey = "MothInMuseum.Settings.Music";
        private const string EffectsKey = "MothInMuseum.Settings.Effects";
        private const string LessonsKey = "MothInMuseum.Lessons.LightCampaignSeen";

        [System.Serializable]
        private struct BestRunData
        {
            public int steps;
            public int stars;
            public int points;
        }

        [SerializeField] private TextAsset _layoutFile = null;

        private PanelRenderer _panel;
        private PanelSettings _panelSettings;
        private VisualElement _root;
        private MuseumLevel[] _levels;
        private MuseumProgress _progress;
        private HallSimulation _simulation;
        private HallView _view;
        private int _level;
        private int _uiVersion = -1;
        private MuseumScreen _screen;
        private MuseumText _text;
        private MuseumAudio _audio;
        private float _musicVolume;
        private float _effectsVolume;
        private int _seenLessons;
        private bool _lessonOpen;
        private string _focusBeforeSettings;
        private bool _focused = true;
        private bool _skipDepartureFrame;
        private double _accumulator;
        private readonly HashSet<int> _queuedLamps = new HashSet<int>();

        private bool CanAdvance => _simulation.State == AttemptState.Flying || _simulation.State == AttemptState.Departing;

        internal HallLayout ReadLayout() => new HallLayout(JsonUtility.FromJson<HallConfig>(_layoutFile.text));

        private void OnEnable()
        {
            if (_layoutFile == null || !gameObject.scene.IsValid()) return;

            _levels = MuseumLevels.Load(ReadLayout());
            var inPlay = Application.IsPlaying(gameObject);
            _progress = new MuseumProgress(_levels.Length, PlayerPrefs.GetInt(ProgressKey, 0));
            for (var level = 1; level <= _progress.Completed; level++)
            {
                var json = PlayerPrefs.GetString(RecordKey(level), "");
                if (string.IsNullOrEmpty(json)) continue;
                try
                {
                    var data = JsonUtility.FromJson<BestRunData>(json);
                    _progress.RecordBest(level, new HallRecord(data.steps, data.stars, data.points));
                }
                catch (System.ArgumentException)
                {
                    // Keep the unlocked hall available if an individual record cannot be read.
                }
            }
            _text = new MuseumText(PlayerPrefs.GetInt(LanguageKey, 0) != 0);
            _musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, .65f));
            _effectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, .75f));
            _seenLessons = PlayerPrefs.GetInt(LessonsKey, 0);
            _lessonOpen = false;
            _simulation = null;
            _screen = MuseumScreen.Title;
            _focused = true;
            ResetInput();

            _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            _panelSettings.hideFlags = HideFlags.DontSave;
            _panelSettings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("NightHallTheme");
            _panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;

            var canvas = new GameObject("Интерфейс музея") { hideFlags = HideFlags.HideAndDontSave };
            canvas.SetActive(false);
            canvas.transform.SetParent(transform, false);
            _panel = canvas.AddComponent<PanelRenderer>();
            _panel.panelSettings = _panelSettings;
            _panel.visualTreeAsset = Resources.Load<VisualTreeAsset>("NightHallView");
            _panel.RegisterUIReloadCallback(BuildView);
            if (inPlay) _audio = new MuseumAudio(canvas, _musicVolume, _effectsVolume);
            canvas.SetActive(true);
            _audio?.Start();
        }

        private void OnDisable()
        {
            if (_audio != null) PlayerPrefs.Save();
            if (_panel != null)
            {
                _panel.UnregisterUIReloadCallback(BuildView);
                DestroyTransient(_panel.gameObject);
            }
            if (_panelSettings != null) DestroyTransient(_panelSettings);
            _panel = null;
            _panelSettings = null;
            _root = null;
            _view = null;
            _audio = null;
            _uiVersion = -1;
        }

        private void DestroyTransient(Object item)
        {
            if (Application.IsPlaying(gameObject)) Destroy(item);
            else DestroyImmediate(item);
        }

        private void BuildView(PanelRenderer panel, VisualElement root, int version)
        {
            if (_root == root && _uiVersion == version) return;

            _root = root;
#if UNITY_WEBGL && !UNITY_EDITOR
            _root.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("WebFonts/Inter-Regular"));
#endif
            _uiVersion = version;
            ShowCurrentScreen();
        }

        private void ShowCurrentScreen(bool focusSettings = false)
        {
            if (_root == null) return;

            _root.Clear();
            _root.RemoveFromClassList("prototype");
            _view = null;
            if (_simulation != null && _screen != MuseumScreen.Settings)
            {
                var level = _levels[_level - 1];
                System.Action next = _level < _levels.Length ? () => EnterLevel(_level + 1) : null;
                _view = new HallView(_root, level, _text, QueueLamp, TogglePause, ShowMenu, next, onSettings: ShowSettings);
                _view.Render(_simulation, focusSettings);
                if (_lessonOpen)
                {
                    _view.SetLessonOpen(true);
                    _root.Add(new HallLesson(_level, level, _text, DismissLesson));
                }
                return;
            }

            System.Action back = _screen == MuseumScreen.Settings ? CloseSettings : ShowMenu;
            System.Action restart = _simulation?.State == AttemptState.Paused ? RestartLevel : null;
            MuseumMenuView.Build(_root, _levels, _progress, _text, _screen, Continue, EnterLevel, back,
                ShowSettings, Quit, ChangeLanguage, _musicVolume, SetMusicVolume, _effectsVolume, SetEffectsVolume,
                focusSettings, restart);
        }

        private void ShowMenu()
        {
            _simulation = null;
            _lessonOpen = false;
            _screen = MuseumScreen.Title;
            ResetInput();
            ShowCurrentScreen();
        }

        private void Continue()
        {
            if (!Application.IsPlaying(gameObject)) return;
            if (_progress.Completed == 0)
            {
                EnterLevel(1);
                return;
            }

            _screen = MuseumScreen.Levels;
            ShowCurrentScreen();
        }

        private void ShowSettings()
        {
            _focusBeforeSettings = _view?.LastFocusedControlName;
            _screen = MuseumScreen.Settings;
            ShowCurrentScreen();
        }

        private void CloseSettings()
        {
            var previousFocus = _focusBeforeSettings;
            LeaveSettings();
            ShowCurrentScreen(focusSettings: true);
            if (_view != null) _view.LastFocusedControlName = previousFocus;
        }

        private void LeaveSettings()
        {
            if (_audio != null) PlayerPrefs.Save();
            _focusBeforeSettings = null;
            _screen = MuseumScreen.Title;
        }

        private void ChangeLanguage(bool english)
        {
            if (_text.English == english) return;
            _text.English = english;
            if (_audio != null) PlayerPrefs.SetInt(LanguageKey, english ? 1 : 0);
            ShowCurrentScreen();
        }

        private void SetMusicVolume(float volume)
        {
            _musicVolume = volume;
            if (_audio == null) return;
            _audio.SetMusic(volume);
            PlayerPrefs.SetFloat(MusicKey, volume);
        }

        private void SetEffectsVolume(float volume)
        {
            _effectsVolume = volume;
            if (_audio == null) return;
            _audio.SetEffects(volume);
            PlayerPrefs.SetFloat(EffectsKey, volume);
        }

        private void Quit()
        {
            if (!Application.IsPlaying(gameObject)) return;
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void EnterLevel(int level)
        {
            if (!_progress.CanEnter(level)) return;

            _level = level;
            _screen = MuseumScreen.Title;
            _simulation = new HallSimulation(_levels[level - 1].Layout);
            _lessonOpen = _levels[level - 1].Layout.DemoTo > 0 && (_seenLessons & (1 << (level - 1))) == 0;
            ResetInput();
            ShowCurrentScreen();
        }

        private void DismissLesson()
        {
            if (!_lessonOpen) return;
            _lessonOpen = false;
            _seenLessons |= 1 << (_level - 1);
            PlayerPrefs.SetInt(LessonsKey, _seenLessons);
            PlayerPrefs.Save();
            _root.Q<HallLesson>()?.RemoveFromHierarchy();
            _view.SetLessonOpen(false);
            _view.FocusFirstLamp();
        }

        private void CompleteLevel()
        {
            var unlocked = _progress.Complete(_level);
            if (unlocked) PlayerPrefs.SetInt(ProgressKey, _progress.Completed);

            var record = new HallRecord(_simulation.Result);
            var isBest = _progress.RecordBest(_level, record);
            if (isBest)
            {
                var data = new BestRunData { steps = record.Steps, stars = record.Stars, points = record.Points };
                PlayerPrefs.SetString(RecordKey(_level), JsonUtility.ToJson(data));
            }
            if (unlocked || isBest) PlayerPrefs.Save();

            _view?.Render(_simulation);
        }

        private string RecordKey(int level)
        {
            var revision = _levels[level - 1].Layout.LayoutRevision;
            return revision > 0 ? $"{RecordsKey}.v{revision}.{level}" : $"{RecordsKey}.{level}";
        }

        private void OnApplicationFocus(bool focused)
        {
            _focused = focused;
            if (!Application.IsPlaying(gameObject) || _simulation == null || _lessonOpen) return;

            if (_simulation.State == AttemptState.Departing)
            {
                _skipDepartureFrame = focused;
                return;
            }
            if (focused || _simulation.State != AttemptState.Flying) return;

            ResetInput();
            _simulation.Pause();
            _view?.Render(_simulation);
        }

        private void Update()
        {
            if (!Application.IsPlaying(gameObject) || !_focused || _lessonOpen) return;
            if (_screen == MuseumScreen.Settings)
            {
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) CloseSettings();
                return;
            }

            if (_simulation == null)
            {
                if (_screen != MuseumScreen.Title && Keyboard.current?.escapeKey.wasPressedThisFrame == true) ShowMenu();
                return;
            }
            if (_skipDepartureFrame)
            {
                _skipDepartureFrame = false;
                return;
            }

            if (ReadKeyboard() || !CanAdvance) return;

            _accumulator += Time.unscaledDeltaTime;
            if (_accumulator < HallLayout.StepSeconds) return;

            while (_accumulator >= HallLayout.StepSeconds && CanAdvance)
            {
                _accumulator -= HallLayout.StepSeconds;
                _simulation.StepLights(_queuedLamps);
                if (_simulation.LightsChanged) _audio?.Lamp();
                if (_simulation.ShutterChanged) _audio?.Shutter();
                _queuedLamps.Clear();
                if (_simulation.State == AttemptState.Departing && _simulation.DepartureStep == 0)
                {
                    _audio?.Passage();
                    _accumulator = 0;
                }
            }

            if (_simulation.State == AttemptState.Won) CompleteLevel();
            else _view?.Render(_simulation);
        }

        private bool ReadKeyboard()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return false;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                TogglePause();
                return true;
            }
            if (keyboard.rKey.wasPressedThisFrame && _simulation.State == AttemptState.Flying)
            {
                RestartLevel();
                return true;
            }

            var count = System.Math.Min(_levels[_level - 1].Layout.Lights.Count, 9);
            for (var index = 0; index < count; index++)
            {
                if (keyboard[(Key)((int)Key.Digit1 + index)].wasPressedThisFrame ||
                    keyboard[(Key)((int)Key.Numpad1 + index)].wasPressedThisFrame) QueueLamp(index);
            }
            return false;
        }

        private void RestartLevel()
        {
            _simulation.Restart();
            ResetInput();
            if (_screen == MuseumScreen.Settings)
            {
                LeaveSettings();
                ShowCurrentScreen();
                _view?.FocusFirstLamp();
                return;
            }

            _view?.Render(_simulation);
        }

        private void QueueLamp(int index)
        {
            if (_focused && !_lessonOpen && _simulation?.State == AttemptState.Flying) _queuedLamps.Add(index);
        }

        private void TogglePause()
        {
            if (!_focused || _simulation == null) return;

            switch (_simulation.State)
            {
                case AttemptState.Paused: _simulation.Resume(); break;
                case AttemptState.Flying: _simulation.Pause(); break;
                default: return;
            }

            ResetInput();
            _view?.Render(_simulation);
        }

        private void ResetInput()
        {
            _queuedLamps.Clear();
            _accumulator = 0;
            _skipDepartureFrame = false;
        }
    }
}
