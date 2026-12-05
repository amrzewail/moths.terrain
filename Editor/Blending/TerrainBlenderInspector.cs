
namespace Moths.Terrain.Blending.Editor
{
    using System;
    using System.IO;
    using System.Threading.Tasks;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Profiling;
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
            if (!_target.Terrain) return;

            TerrainTextureSampler sampler = default;
            _target.GetSampler(ref sampler);

            if (sampler.IsSampling) return;

            Undo.RecordObject(_target, "Terrain blending sampler update");

            TerrainLayer[] layers = _target.Terrain.terrainData.terrainLayers;

            for (int i = 0; i < layers.Length; i++)
            {
                Texture2D texture = layers[i].diffuseTexture;
                if (texture.isReadable) continue;

                string path = UnityEditor.AssetDatabase.GetAssetPath(texture);

                UnityEditor.TextureImporter importer = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter;
                if (importer != null && !importer.isReadable)
                {
                    importer.isReadable = true;
                    importer.SaveAndReimport();
                    Debug.Log($"Enabled Read/Write for texture: {path}");
                }
            }

            UnityEditor.AssetDatabase.DeleteAsset(UnityEditor.AssetDatabase.GetAssetPath(sampler.alphaMap));
            UnityEditor.AssetDatabase.DeleteAsset(UnityEditor.AssetDatabase.GetAssetPath(sampler.heightMap));

            sampler.Sample(_target.Terrain);

            var sceneFolder = Path.GetDirectoryName(_target.gameObject.scene.path);
            string sceneName = Path.GetFileNameWithoutExtension(_target.gameObject.scene.name);
            // Create subfolder with the scene's name
            string targetFolder = Path.Combine(sceneFolder, sceneName);

            string guid = Guid.NewGuid().ToString();
            string controlMapPath = Path.Combine(targetFolder, guid + "_ControlMap.png");
            string heightMapPath = Path.Combine(targetFolder, guid + "_HeightMap.png");

            var newControlMap = await SavePNGTexture(sampler.alphaMap, controlMapPath, TextureImporterFormat.RGBAHalf);
            var newHeightMap = await SavePNGTexture(sampler.heightMap, heightMapPath, TextureImporterFormat.R16);

            sampler.alphaMap = newControlMap;
            sampler.heightMap = newHeightMap;
        }

        private async Task<Texture2D> SavePNGTexture(Texture2D texture, string path, TextureImporterFormat format)
        {
            byte[] pngData = texture.EncodeToPNG();

            // Write to file
            await File.WriteAllBytesAsync(path, pngData);

            AssetDatabase.ImportAsset(path);

            // Set texture settings (optional)
            UnityEditor.TextureImporter importer2 = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
            if (importer2 != null)
            {
                importer2.textureType = UnityEditor.TextureImporterType.Default;
                importer2.alphaSource = UnityEditor.TextureImporterAlphaSource.FromInput;
                importer2.wrapMode = TextureWrapMode.Clamp;
                importer2.isReadable = true;
                importer2.mipmapEnabled = false;

                // Set default texture format
                UnityEditor.TextureImporterPlatformSettings platformSettings = importer2.GetDefaultPlatformTextureSettings();
                platformSettings.format = format; // Replace with your desired format
                importer2.SetPlatformTextureSettings(platformSettings);

                importer2.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}