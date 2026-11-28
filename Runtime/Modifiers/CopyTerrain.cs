using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Moths.Terrain.Modifiers
{
    using Terrain = UnityEngine.Terrain;

    [ExecuteAlways]
    public class CopyTerrain : MonoBehaviour, ITerrainModifier
    {
        [BurstCompile]
        private struct CopyHeightmapJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<float> SourceHeightmap;
            public NativeArray<float> TargetHeightmap;

            public int SourceResolution;
            public int TargetResolution;
            public int MinX;
            public int MinY;
            public int RegionWidth;
            public int RegionHeight;
            public float4 SourceRect;
            public bool UseWorldSpace;
            public float SourcePositionY;
            public float SourceSizeY;
            public float TargetPositionY;
            public float TargetSizeY;

            public void Execute(int index)
            {
                int dy = index / TargetResolution;
                int dx = index % TargetResolution;

                float tx = TargetResolution > 1 ? (float)dx / (TargetResolution - 1) : 0f;
                float ty = TargetResolution > 1 ? (float)dy / (TargetResolution - 1) : 0f;

                float u = SourceRect.x + tx * SourceRect.z;
                float v = SourceRect.y + ty * SourceRect.w;

                if (UseWorldSpace)
                {
                    if (u < 0f || u > 1f || v < 0f || v > 1f)
                        return;
                }
                else
                {
                    u = math.saturate(u);
                    v = math.saturate(v);
                }

                float fx = u * (SourceResolution - 1);
                float fy = v * (SourceResolution - 1);

                int maxX = MinX + RegionWidth - 1;
                int maxY = MinY + RegionHeight - 1;

                int x0 = math.clamp((int)math.floor(fx), MinX, maxX);
                int y0 = math.clamp((int)math.floor(fy), MinY, maxY);
                int x1 = math.min(x0 + 1, maxX);
                int y1 = math.min(y0 + 1, maxY);

                float wx = fx - x0;
                float wy = fy - y0;

                int lx0 = x0 - MinX;
                int lx1 = x1 - MinX;
                int ly0 = y0 - MinY;
                int ly1 = y1 - MinY;

                float h00 = SourceHeightmap[ly0 * RegionWidth + lx0];
                float h10 = SourceHeightmap[ly0 * RegionWidth + lx1];
                float h01 = SourceHeightmap[ly1 * RegionWidth + lx0];
                float h11 = SourceHeightmap[ly1 * RegionWidth + lx1];

                float h0 = math.lerp(h00, h10, wx);
                float h1 = math.lerp(h01, h11, wx);
                float height = math.lerp(h0, h1, wy);

                if (UseWorldSpace && TargetSizeY > 0f)
                {
                    float worldY = SourcePositionY + height * SourceSizeY;
                    height = math.saturate((worldY - TargetPositionY) / TargetSizeY);
                }

                TargetHeightmap[index] = height;
            }
        }

        [SerializeField] private Terrain _sourceTerrain;
        [SerializeField, Tooltip("When enabled, copies heights matching this terrain's world-space XZ bounds and world-space elevation instead of Source Rect.")]
        private bool _useWorldSpace;
        [SerializeField] private Rect _sourceRect = new Rect(0f, 0f, 1f, 1f);

        private Terrain _targetTerrain;
        private Terrain _lastSourceTerrain;
        private TerrainData _lastSourceTerrainData;
        private bool _lastUseWorldSpace;
        private Rect _lastSourceRect;
        private Vector3 _lastSourcePosition;
        private Vector3 _lastSourceSize;
        private Vector3 _lastTargetPosition;
        private Vector3 _lastTargetSize;
        private bool _isSourceTerrainDirty;

        public bool IsActive => isActiveAndEnabled;

        public Terrain SourceTerrain
        {
            get => _sourceTerrain;
            set => _sourceTerrain = value;
        }

        /// <summary>
        /// When true, copies heightmap samples at matching world-space positions instead of using <see cref="SourceRect"/>.
        /// </summary>
        public bool UseWorldSpace
        {
            get => _useWorldSpace;
            set => _useWorldSpace = value;
        }

        /// <summary>
        /// Normalized [0, 1] subsection of the source terrain heightmap to copy from when <see cref="UseWorldSpace"/> is false.
        /// </summary>
        public Rect SourceRect
        {
            get => _sourceRect;
            set => _sourceRect = value;
        }

        private void OnEnable()
        {
            TerrainCallbacks.heightmapChanged += OnTerrainHeightmapChanged;
        }

        private void OnDisable()
        {
            TerrainCallbacks.heightmapChanged -= OnTerrainHeightmapChanged;
        }

        private void OnTerrainHeightmapChanged(Terrain terrain, RectInt heightRegion, bool synched)
        {
            if (terrain && terrain == _sourceTerrain)
            {
                _isSourceTerrainDirty = true;
            }
        }

        public bool IsApplyRequired()
        {
            TerrainData currentData = _sourceTerrain ? _sourceTerrain.terrainData : null;
            if (_isSourceTerrainDirty
                || _lastUseWorldSpace != _useWorldSpace
                || _lastSourceTerrain != _sourceTerrain
                || _lastSourceTerrainData != currentData)
            {
                return true;
            }

            if (_useWorldSpace)
            {
                if (_sourceTerrain && currentData &&
                    (_lastSourcePosition != _sourceTerrain.transform.position || _lastSourceSize != currentData.size))
                {
                    return true;
                }

                Terrain targetTerrain = _targetTerrain ? _targetTerrain : (_targetTerrain = GetComponentInParent<Terrain>());
                if (targetTerrain)
                {
                    Vector3 targetSize = targetTerrain.terrainData ? targetTerrain.terrainData.size : Vector3.zero;
                    if (_lastTargetPosition != targetTerrain.transform.position || _lastTargetSize != targetSize)
                    {
                        return true;
                    }
                }

                return false;
            }

            return _lastSourceRect != _sourceRect;
        }

        public void ApplyModifier(UnmanagedTerrainData data, NativeList<TreeInstance> treeInstances)
        {
            TerrainData sourceData = _sourceTerrain ? _sourceTerrain.terrainData : null;

            _lastSourceTerrain = _sourceTerrain;
            _lastSourceTerrainData = sourceData;
            _lastUseWorldSpace = _useWorldSpace;
            _lastSourceRect = _sourceRect;
            _lastSourcePosition = _sourceTerrain ? _sourceTerrain.transform.position : Vector3.zero;
            _lastSourceSize = sourceData ? sourceData.size : Vector3.zero;
            _lastTargetPosition = data.Position;
            _lastTargetSize = data.Size;
            _isSourceTerrainDirty = false;

            if (!sourceData || !data.Heightmap.IsCreated || data.HeightmapResolution <= 0)
                return;

            int srcRes = sourceData.heightmapResolution;
            if (srcRes <= 0)
                return;

            Rect sampleRect;
            if (_useWorldSpace)
            {
                Vector3 srcPos = _sourceTerrain.transform.position;
                Vector3 srcSize = sourceData.size;
                if (srcSize.x <= 0f || srcSize.z <= 0f || data.Size.x <= 0f || data.Size.z <= 0f)
                    return;

                sampleRect = new Rect(
                    (data.Position.x - srcPos.x) / srcSize.x,
                    (data.Position.z - srcPos.z) / srcSize.z,
                    data.Size.x / srcSize.x,
                    data.Size.z / srcSize.z);
            }
            else
            {
                if (Mathf.Approximately(_sourceRect.width, 0f) || Mathf.Approximately(_sourceRect.height, 0f))
                    return;

                sampleRect = _sourceRect;
            }

            float rawMinU = math.min(sampleRect.xMin, sampleRect.xMax);
            float rawMaxU = math.max(sampleRect.xMin, sampleRect.xMax);
            float rawMinV = math.min(sampleRect.yMin, sampleRect.yMax);
            float rawMaxV = math.max(sampleRect.yMin, sampleRect.yMax);

            if (_useWorldSpace && (rawMaxU < 0f || rawMinU > 1f || rawMaxV < 0f || rawMinV > 1f))
                return;

            float minU = math.saturate(rawMinU);
            float maxU = math.saturate(rawMaxU);
            float minV = math.saturate(rawMinV);
            float maxV = math.saturate(rawMaxV);

            int minX = math.clamp((int)math.floor(minU * (srcRes - 1)), 0, srcRes - 1);
            int maxX = math.clamp((int)math.ceil(maxU * (srcRes - 1)), 0, srcRes - 1);
            int minY = math.clamp((int)math.floor(minV * (srcRes - 1)), 0, srcRes - 1);
            int maxY = math.clamp((int)math.ceil(maxV * (srcRes - 1)), 0, srcRes - 1);

            int regionWidth = maxX - minX + 1;
            int regionHeight = maxY - minY + 1;

            float[,] heights = sourceData.GetHeights(minX, minY, regionWidth, regionHeight);
            NativeArray<float> sourceHeightmap = new(regionWidth * regionHeight, Allocator.TempJob);

            int srcIndex = 0;
            for (int y = 0; y < regionHeight; y++)
            {
                for (int x = 0; x < regionWidth; x++)
                {
                    sourceHeightmap[srcIndex++] = heights[y, x];
                }
            }

            var job = new CopyHeightmapJob
            {
                SourceHeightmap = sourceHeightmap,
                TargetHeightmap = data.Heightmap,
                SourceResolution = srcRes,
                TargetResolution = data.HeightmapResolution,
                MinX = minX,
                MinY = minY,
                RegionWidth = regionWidth,
                RegionHeight = regionHeight,
                SourceRect = new float4(sampleRect.x, sampleRect.y, sampleRect.width, sampleRect.height),
                UseWorldSpace = _useWorldSpace,
                SourcePositionY = _sourceTerrain.transform.position.y,
                SourceSizeY = sourceData.size.y,
                TargetPositionY = data.Position.y,
                TargetSizeY = data.Size.y
            };

            JobHandle handle = job.Schedule(data.Heightmap.Length, 64);
            handle.Complete();

            sourceHeightmap.Dispose();
        }
    }
}
