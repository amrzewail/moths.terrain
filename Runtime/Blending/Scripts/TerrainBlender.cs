using UnityEngine;

namespace Moths.Terrain.Blending
{
    using System;
    using System.IO;
    using System.Threading.Tasks;
    using UnityEditor;
    using UnityEngine;

    [RequireComponent(typeof(Terrain))]
    [ExecuteInEditMode]
    public class TerrainBlender : MonoBehaviour
    {
        [SerializeField] TerrainTextureSampler _sampler;

        private Terrain _terrain;

        public Terrain Terrain => _terrain ? _terrain : _terrain = GetComponent<Terrain>();

        private void Awake()
        {
            if (_sampler == null) _sampler = new TerrainTextureSampler();
            _sampler.RegisterSampler(Terrain);
        }

        public void GetSampler(ref TerrainTextureSampler sampler)
        {
            if (_sampler == null) _sampler = new TerrainTextureSampler();
            sampler = _sampler;
        }

#if UNITY_EDITOR
        public void Editor_UpdateBlender()
        {
            UpdateBlendable(this);
        }

        internal static async void UpdateBlendable(TerrainBlender target)
        {
            if (!target.Terrain) return;

            TerrainTextureSampler sampler = default;
            target.GetSampler(ref sampler);

            if (sampler.IsSampling) return;

            Undo.RecordObject(target, "Terrain blending sampler update");

            TerrainLayer[] layers = target.Terrain.terrainData.terrainLayers;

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

            sampler.Sample(target.Terrain);

            var sceneFolder = Path.GetDirectoryName(target.gameObject.scene.path);
            string sceneName = Path.GetFileNameWithoutExtension(target.gameObject.scene.name);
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

        private static async Task<Texture2D> SavePNGTexture(Texture2D texture, string path, TextureImporterFormat format)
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
#endif
    }
}