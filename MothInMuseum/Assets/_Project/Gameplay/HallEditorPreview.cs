#if UNITY_EDITOR
using MothInMuseum.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace MothInMuseum.Gameplay
{
    internal sealed class HallEditorPreview : EditorWindow
    {
        private int _selectedLevel;

        [MenuItem("Window/Моль в музее/Предпросмотр зала")]
        private static void Open() => GetWindow<HallEditorPreview>("Зал музея").Show();

        private void OnEnable()
        {
            minSize = new Vector2(720, 490);
            EditorSceneManager.activeSceneChangedInEditMode += RefreshOnSceneChange;
        }

        private void OnDisable() => EditorSceneManager.activeSceneChangedInEditMode -= RefreshOnSceneChange;

        public void CreateGUI() => ShowHall(SceneManager.GetActiveScene());

        private void RefreshOnSceneChange(Scene previous, Scene current) => ShowHall(current);

        private void ShowHall(Scene scene)
        {
            var root = rootVisualElement;
            root.Clear();
            var stylesheet = Resources.Load<StyleSheet>("NightHall");
            if (stylesheet != null && !root.styleSheets.Contains(stylesheet)) root.styleSheets.Add(stylesheet);

            foreach (var sceneRoot in scene.GetRootGameObjects())
            {
                var hall = sceneRoot.GetComponent<HallPrototype>();
                if (hall == null) continue;

                var levels = MuseumLevels.Load(hall.ReadLayout());
                var picker = new Toolbar();
                for (var i = 0; i < levels.Length; i++)
                {
                    var index = i;
                    var choice = new ToolbarButton(() =>
                    {
                        _selectedLevel = index;
                        ShowHall(scene);
                    }) { text = $"{i + 1}. {levels[i].Name}" };
                    choice.SetEnabled(i != _selectedLevel);
                    picker.Add(choice);
                }
                root.Add(picker);

                var body = new VisualElement();
                body.style.flexGrow = 1;
                root.Add(body);
                var level = levels[_selectedLevel];
                var art = new HallView(body, level, new MuseumText(false),
                    _ => { }, () => { }, () => { }, readOnly: true);
                art.Render(new HallSimulation(level.Layout));
                return;
            }

            root.Add(new Label("Открой Assets/Scenes/NightHall.unity для предпросмотра зала."));
        }
    }
}
#endif
