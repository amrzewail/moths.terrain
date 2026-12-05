using UnityEngine;

namespace Moths.Terrain.Blending
{
    using NUnit.Framework;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Unity.Collections;
    using Unity.Mathematics;
    using UnityEngine;

    [System.Serializable]
    public class TerrainTextureSampler
    {
        public Vector3 terrainSize;
        public Texture2D alphaMap;
        public Texture2D heightMap;
        public Texture2D[] diffuseLayers;
        public Texture2D[] normalLayers;
        public Vector2[] tileSizes;

        public bool IsSampling { get; private set; }

        public float Progress { get; private set; }

        private static Dictionary<Terrain, TerrainTextureSampler> _sampledTerrains = new Dictionary<Terrain, TerrainTextureSampler>();

        public static TerrainTextureSampler GetSampler(Terrain terrain)
        {
            if (_sampledTerrains.ContainsKey(terrain)) return _sampledTerrains[terrain];
            return default;
        }

        public void RegisterSampler(Terrain terrain)
        {
            if (_sampledTerrains.ContainsKey(terrain)) return;
            _sampledTerrains.Add(terrain, this);
        }

        public void Sample(Terrain terrain)
        {
            if (!terrain) return;

            IsSampling = true;

            var data = terrain.terrainData;

            int textureWidth = data.alphamapWidth;
            int textureHeight = data.alphamapHeight;
            int heightMapResolution = data.heightmapResolution;

            this.alphaMap = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBAFloat, false);
            this.heightMap = new Texture2D(heightMapResolution, heightMapResolution, TextureFormat.R16, false);

            float[,,] alphaMap = data.GetAlphamaps(0, 0, textureWidth, textureHeight);
            float[,] heights = data.GetHeights(0, 0, heightMapResolution, heightMapResolution);

            Color[] controlColors = new Color[textureWidth * textureHeight];
            Color[] heightmapColors = new Color[heightMapResolution * heightMapResolution];

            this.diffuseLayers = new Texture2D[4];
            this.normalLayers = new Texture2D[4];
            this.tileSizes = new Vector2[4];

            TerrainLayer[] layers = data.terrainLayers;

            terrainSize = data.size;
            for (int y = 0; y < heightMapResolution; y ++)
            {
                for (int x = 0; x < heightMapResolution; x ++)
                {
                    heightmapColors[x + heightMapResolution * y] = new Color(heights[y, x], 0, 0);
                }
            }

            for (int y = 0; y < textureHeight; y ++)
            {
                for (int x = 0; x < textureWidth; x ++)
                {
                    Color finalColor = default;

                    if (layers.Length > 0) finalColor.r = alphaMap[y, x, 0];
                    if (layers.Length > 1) finalColor.g = alphaMap[y, x, 1];
                    if (layers.Length > 2) finalColor.b = alphaMap[y, x, 2];
                    if (layers.Length > 3) finalColor.a = alphaMap[y, x, 3];

                    controlColors[x + textureWidth * y] = finalColor;
                }
            }

            this.alphaMap.SetPixels(0, 0, textureWidth, textureHeight, controlColors);
            this.alphaMap.Apply();

            this.heightMap.SetPixels(0, 0, heightMapResolution, heightMapResolution, heightmapColors);
            this.heightMap.Apply();

            for (int i = 0; i < Mathf.Min(layers.Length, this.diffuseLayers.Length); i++)
            {
                this.diffuseLayers[i] = layers[i].diffuseTexture;
                this.normalLayers[i] = layers[i].normalMapTexture;
                this.tileSizes[i] = layers[i].tileSize;
            }

            IsSampling = false;
            _sampledTerrains[terrain] = this;
        }
    }
}