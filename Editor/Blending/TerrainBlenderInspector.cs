
namespace Moths.Terrain.Blending.Editor
{
    using UnityEditor;
    using UnityEngine.UIElements;

    [CustomEditor(typeof(TerrainBlender))]
    [CanEditMultipleObjects]
    public class TerrainBlenderInspector : Editor
    {
        private TerrainBlender _target => (TerrainBlender)target;

        private VisualElement _root;
        private Button _updateButton;
        private Label _samplingLabel;

        public override VisualElement CreateInspectorGUI()
        {

            _root = new VisualElement();

            _updateButton = _updateButton = new Button(UpdateCallback)
            {
                text = "Update",
            };

            _samplingLabel = new Label("Sampling...");

            _root.Add(_updateButton);

            return _root;
        }

        private void OnEnable()
        {
            EditorApplication.update += Update;
        }

        private void OnDisable()
        {
            EditorApplication.update -= Update;
        }

        private void Update()
        {
            if (_root == null) return;

            TerrainTextureSampler sampler = default;
            _target.GetSampler(ref sampler);
            if (sampler.IsSampling)
            {
                _samplingLabel.text = $"Sampling: ({(int)(sampler.Progress * 100)} / 100)";
                if (_root[0] == _samplingLabel) return;
                _root.RemoveAt(0);
                _root.Add(_samplingLabel);
            }
            else
            {
                if (_root[0] == _updateButton) return;
                _root.RemoveAt(0);
                _root.Add(_updateButton);
            }

        }

        private async void UpdateCallback()
        {
            _target.Editor_UpdateBlender();
        }
    }
}