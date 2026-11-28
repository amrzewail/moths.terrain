
using NUnit.Framework.Internal;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Moths.Terrain.TreeNormals
{
    public struct Voxels
    {
        public struct Voxel
        {
            public readonly float Size;
            public readonly Vector3 LocalPosition;
            public readonly bool Occupancy;

            public static implicit operator bool(Voxel voxel) => voxel.Occupancy;

            public Voxel(Vector3 localPosition, float size, bool occupancy)
            {
                LocalPosition = localPosition;
                Size = size;
                Occupancy = occupancy;
            }
        }

        private float _voxelSize;
        private bool[,,] _occupancies;
        private Vector3 _origin;
        private Matrix4x4 _transform;

        public Vector3Int Lengths => new Vector3Int(_occupancies.GetLength(0), _occupancies.GetLength(1), _occupancies.GetLength(2));

        //public Voxel this[int x, int y, int z]
        //{
        //    get
        //    {
        //        if (x < 0 || x >= Lengths.x) throw new System.IndexOutOfRangeException();
        //        if (y < 0 || y >= Lengths.y) throw new System.IndexOutOfRangeException();
        //        if (z < 0 || z >= Lengths.z) throw new System.IndexOutOfRangeException();
            
        //        bool occupancy = _occupancies[]
        //    }
        //}

        public static Voxels Create(Mesh mesh, float voxelSize, Matrix4x4 transform)
        {
            Bounds rendererBounds = mesh.bounds;

            int[] triangles = mesh.triangles;
            Vector3[] vertices = mesh.vertices;

            Vector3 min = rendererBounds.min;

            int xLength = Mathf.FloorToInt(rendererBounds.size.x / voxelSize);
            int yLength = Mathf.FloorToInt(rendererBounds.size.y / voxelSize);
            int zLength = Mathf.FloorToInt(rendererBounds.size.z / voxelSize);

            bool[,,] occupancies = new bool[xLength, yLength, zLength];

            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 p1 = vertices[triangles[i]];
                Vector3 p2 = vertices[triangles[i + 1]];
                Vector3 p3 = vertices[triangles[i + 2]];

                while (Vector3.Distance(p1, p2) > voxelSize)
                {
                    Vector3 p = p1;

                    while (Vector3.Distance(p, p3) > voxelSize)
                    {
                        Vector3Int voxelPosition = new Vector3Int(Mathf.FloorToInt((p.x - min.x) / voxelSize), Mathf.FloorToInt((p.y - min.y) / voxelSize), Mathf.FloorToInt((p.z - min.z) / voxelSize));

                        if (voxelPosition.x >= 0 && voxelPosition.x < xLength && voxelPosition.y >= 0 && voxelPosition.y < yLength && voxelPosition.z >= 0 && voxelPosition.z < zLength)
                        {
                            occupancies[voxelPosition.x, voxelPosition.y, voxelPosition.z] = true;
                        }
                        else
                        {

                        }

                        p = Vector3.MoveTowards(p, p3, voxelSize);
                    }

                    p1 = Vector3.MoveTowards(p1, p2, voxelSize);
                }
            }

            Voxels voxels = new()
            {
                _voxelSize = voxelSize,
                _occupancies = occupancies,
                _origin = min,
                _transform = transform,
            };

            return voxels;
        }
    }

    public class FoliageVoxelizer : EditorWindow
    {
        [MenuItem("Moths/Terrain/Foliage Voxelizer")]
        static void Open()
        {
            GetWindow<FoliageVoxelizer>("Foliage Voxelizer");
        }

        private const int TEXTURE_SIZE = 32;

        private float _voxelSize = 0.25f;
        private List<GameObject> _spawnedVoxels = new();

        private void OnGUI()
        {
            _voxelSize = EditorGUILayout.FloatField("Voxel Size", _voxelSize);

            if (GUILayout.Button("Voxelize"))
            {
                var gameObject = Selection.activeGameObject;
                if (gameObject)
                {
                    //bool[,,] voxels = Voxelize(gameObject, _voxelSize, out Vector3Int lengths);
                    //float[,,] sdf = CreateSDF(voxels, lengths);

                    //Texture3D tex = new Texture3D(TEXTURE_SIZE, TEXTURE_SIZE, TEXTURE_SIZE, TextureFormat.RGBA32, false, true);
                    //FillTextureNormals(tex, lengths, sdf);

                    //tex.Apply();

                    //SaveTexture(tex, $"{gameObject.name}_Normals");
                }
            }

            if (GUILayout.Button("Clear"))
            {
                for (int i = 0; i < _spawnedVoxels.Count; i++) DestroyImmediate(_spawnedVoxels[i]);
                _spawnedVoxels.Clear();
            }
        }

        //private bool[,,] Voxelize(GameObject gameObject, float voxelSize, out Vector3Int lengths)
        //{
        //    if (!gameObject.TryGetComponent(out MeshRenderer meshRenderer))
        //    {
        //        throw new System.Exception("Selected GameObject has no MeshRenderer component.");
        //    }

        //    if (!gameObject.TryGetComponent(out MeshFilter meshFilter))
        //    {
        //        throw new System.Exception("Selected GameObject has no MeshFilter component.");
        //    }

        //    Voxels voxels = Voxels.Create(meshFilter.sharedMesh, voxelSize, meshRenderer.transform.localToWorldMatrix);

        //    Bounds rendererBounds = meshRenderer.localBounds;

        //    int[] triangles = meshFilter.sharedMesh.triangles;
        //    Vector3[] vertices = meshFilter.sharedMesh.vertices;

        //    Vector3 min = rendererBounds.min;

        //    int xLength = Mathf.FloorToInt(rendererBounds.size.x / voxelSize);
        //    int yLength = Mathf.FloorToInt(rendererBounds.size.y / voxelSize);
        //    int zLength = Mathf.FloorToInt(rendererBounds.size.z / voxelSize);

        //    Vector3 voxelsOrigin = min;
        //    bool[,,] voxels = new bool[xLength, yLength, zLength];

        //    for (int i = 0; i < triangles.Length; i += 3)
        //    {
        //        Vector3 p1 = vertices[triangles[i]];
        //        Vector3 p2 = vertices[triangles[i + 1]];
        //        Vector3 p3 = vertices[triangles[i + 2]];

        //        while(Vector3.Distance(p1, p2) > voxelSize)
        //        {
        //            Vector3 p = p1;

        //            while(Vector3.Distance(p, p3) > voxelSize)
        //            {
        //                Vector3Int voxelPosition = new Vector3Int(Mathf.FloorToInt((p.x - min.x) / voxelSize), Mathf.FloorToInt((p.y - min.y) / voxelSize), Mathf.FloorToInt((p.z - min.z) / voxelSize));

        //                if (voxelPosition.x >= 0 && voxelPosition.x < xLength && voxelPosition.y >= 0 && voxelPosition.y < yLength && voxelPosition.z >= 0 && voxelPosition.z < zLength)
        //                {
        //                    voxels[voxelPosition.x, voxelPosition.y, voxelPosition.z] = true;
        //                }
        //                else
        //                {

        //                }

        //                p = Vector3.MoveTowards(p, p3, voxelSize);
        //            }

        //            p1 = Vector3.MoveTowards(p1, p2, voxelSize);
        //        }
        //    }

        //    lengths = new(xLength, yLength, zLength);
        //    return voxels;

        //    //for (int i = 0; i < _spawnedVoxels.Count; i++) DestroyImmediate(_spawnedVoxels[i]);
        //    //_spawnedVoxels.Clear();

        //    //for (int i = 0; i < xLength; i++)
        //    //{
        //    //    for (int j = 0; j < yLength; j++)
        //    //    {
        //    //        for (int k = 0; k < zLength; k++)
        //    //        {
        //    //            var voxel = voxels[i, j, k];
        //    //            if (voxel)
        //    //            {
        //    //                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        //    //                DestroyImmediate(cube.GetComponent<Collider>());
        //    //                cube.transform.position = voxelsOrigin + new Vector3(i, j, k) * voxelSize;
        //    //                cube.transform.localScale = voxelSize * Vector3.one;

        //    //                _spawnedVoxels.Add(cube);
        //    //            }
        //    //        }
        //    //    }
        //    //}
        //}
    
        private float[,,] CreateSDF(bool[,,] voxels, Vector3Int lengths)
        {
            float[,,] sdf = new float[lengths.x, lengths.y, lengths.z];

            for (int i = 0; i < lengths.x; i++)
            {
                for (int j = 0; j < lengths.y; j++)
                {
                    for (int k = 0; k < lengths.z; k++)
                    {
                        var occupancy = voxels[i, j, k];
                        var distance = GetDistanceToOppositeOccupancy(voxels, lengths, new(i, j, k), occupancy);
                        sdf[i, j, k] = distance;
                    }
                }
            }

            return sdf;
        }

        private float GetDistanceToOppositeOccupancy(bool[,,] voxels, Vector3Int lengths, Vector3Int position, bool occupancy)
        {
            float minDistance = float.MaxValue;

            for (int i = 0; i < lengths.x; i++)
            {
                for (int j = 0; j < lengths.y; j++)
                {
                    for (int k = 0; k < lengths.z; k++)
                    {
                        if (voxels[i, j, k] == occupancy)
                            continue;

                        float distance = Vector3.Distance(
                            position,
                            new Vector3Int(i, j, k)
                        );

                        minDistance = Mathf.Min(minDistance, distance);
                    }
                }
            }

            return minDistance * (occupancy ? -1f : 1f);
        }

        private void FillTextureNormals(Texture3D tex, Vector3Int lengths, float[,,] sdf)
        {
            for (int i = 0; i < lengths.x; i++)
            {
                for (int j = 0; j < lengths.y; j++)
                {
                    for (int k = 0; k < lengths.z; k++)
                    {
                        Vector3 normal = CalculateGradient(sdf, i, j, k);
                        Color color = EncodeNormal(normal);

                        Vector3 normalizedTexUVW = new Vector3((float)i / lengths.x, (float)j / lengths.y, (float)k / lengths.z);
                        Vector3Int texPos = new(Mathf.FloorToInt(normalizedTexUVW.x * tex.width), Mathf.FloorToInt(normalizedTexUVW.y * tex.height), Mathf.FloorToInt(normalizedTexUVW.z * tex.depth));

                        tex.SetPixel(texPos.x, texPos.y, texPos.z, color);
                    }
                }
            }
        }

        private void SaveTexture(Texture3D texture, string assetName)
        {
            const string folder = "Assets/TreeNormals";

            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder("Assets", "TreeNormals");
            }

            string path = AssetDatabase.GenerateUniqueAssetPath(
                $"{folder}/{assetName}.asset"
            );

            AssetDatabase.CreateAsset(texture, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorGUIUtility.PingObject(texture);
            Selection.activeObject = texture;
        }

        Vector3 CalculateGradient(float[,,] sdf, int x, int y, int z)
        {
            int sx = sdf.GetLength(0);
            int sy = sdf.GetLength(1);
            int sz = sdf.GetLength(2);

            float dx = sdf[Mathf.Min(x + 1, sx - 1), y, z] -
                       sdf[Mathf.Max(x - 1, 0), y, z];

            float dy = sdf[x, Mathf.Min(y + 1, sy - 1), z] -
                       sdf[x, Mathf.Max(y - 1, 0), z];

            float dz = sdf[x, y, Mathf.Min(z + 1, sz - 1)] -
                       sdf[x, y, Mathf.Max(z - 1, 0)];

            return new Vector3(dx, dy, dz).normalized;
        }

        Color EncodeNormal(Vector3 normal)
        {
            return new Color(
                normal.x * 0.5f + 0.5f,
                normal.y * 0.5f + 0.5f,
                normal.z * 0.5f + 0.5f,
                1f
            );
        }
    }
}