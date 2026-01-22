using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using static Unity.VisualScripting.Member;
using static UnityEditor.Searcher.SearcherWindow.Alignment;


public class Terrain
{
    // Vid omgenerering ska ingen omallokering för geometridatan göras
    private Vector3[] verticies = new Vector3[65536]; // 256 ^ 2
    private int[] triangles = new int[390150]; // (255 ^ 2) * 6

    Color[] colors = new Color[65536]; // 256 ^ 2
    Vector2[] uvs = new Vector2[65536]; // 256 ^ 2

    // Extra fun stuff
    private List<int> valleyVertices = new List<int>();

    private float GetCurveHeight(float distance, int radius)
    {
        return distance * distance * 10;
    }

    public TerrainReturnData Regenerate(TerrainData data)
    {
        valleyVertices.Clear();

        int gridX = data.CornerResolution.x - 1;
        int gridZ = data.CornerResolution.y - 1;

        int vertX = gridX + 1;
        int vertZ = gridZ + 1;

        float width = data.TerrainSize.x / gridX;
        float depth = data.TerrainSize.y / gridZ;

        int pixelJumpX = data.HeightMap.width / gridX;
        int pixelJumpY = data.HeightMap.height / gridZ;

        float darkest = data.HeightMap
            .GetPixels()
            .OrderBy(c => c.grayscale)
            .Last().grayscale;

        Debug.Log(Mathf.PerlinNoise(0.1f, 0.3f));
        // Vertices
        for (int z = 0; z < vertZ; z++)
        {
            for (int x = 0; x < vertX; x++)
            {
                int i = x + z * vertX;

                float blackness = 0;
                if (!data.UsePerlinNoise) 
                {
                    Color pixel = data.HeightMap.GetPixel(x * pixelJumpX, z * pixelJumpY);
                    blackness = pixel.grayscale;
                } 
                else
                {
                    blackness = Mathf.PerlinNoise(x * (1/data.PerlinScale), z * (1 / data.PerlinScale));
                }

                float xPos = x * width - (gridX * width / 2);
                float zPos = z * depth - (gridZ * depth / 2);
        
                float middlePointDistance = (data.MiddlePoint - new Vector2(xPos, zPos)).magnitude;
                float heightOffset = data.UseMiddlePoint ? GetCurveHeight(middlePointDistance/data.MiddlePointRadius, data.MiddlePointRadius) : 0;

                if (blackness < darkest * 0.33f || blackness * data.TerrainHeight - heightOffset <= 0)
                {
                    colors[i] = data.ValleyColor;
                    valleyVertices.Add(i);
                } 
                else if (blackness < darkest * 0.66f)
                {
                    colors[i] = data.CliffColor;
                } 
                else
                {
                    colors[i] = data.TopColor;
                }

                verticies[i] = new Vector3(
                    xPos, 
                    Math.Max(0, blackness * data.TerrainHeight - heightOffset),
                    zPos);
            }
        }

        // Triangles
        int ti = 0;
        for (int z = 0; z < gridZ; z++)
        {
            for (int x = 0; x < gridX; x++)
            {
                int i = x + z * vertX;

                int v1 = i;
                int v2 = i + 1;
                int v3 = i + vertX;  
                int v4 = i + vertX + 1;

                triangles[ti + 0] = v1;
                triangles[ti + 1] = data.Breaker ? v4 : v3;
                triangles[ti + 2] = v2;

                triangles[ti + 3] = data.Breaker ? v1 : v2;
                triangles[ti + 4] = v3;
                triangles[ti + 5] = v4;

                ti += 6;
            }
        }

        for (int z = 0; z < vertZ; z++)
        {
            for (int x = 0; x < vertX; x++)
            {
                int i = x + z * vertX;

                float u = (float)x / gridX;
                float v = (float)z / gridZ;

                uvs[i] = new Vector2(u, v);
            }
        }

        Mesh mesh = new Mesh();

        int vertCount = vertX * vertZ;
        mesh.SetVertices(verticies, 0, vertCount);
        mesh.SetTriangles(triangles, 0, gridX * gridZ * 6, 0);
        mesh.SetUVs(0, uvs, 0, vertCount);
        mesh.SetColors(colors, 0, vertCount);

        // After updating the Mesh data, recalculate the normals. 
        // If the Mesh uses shaders with normal maps, also call RecalculateTangents for proper lighting.
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();

        return new TerrainReturnData()
        {
            Mesh = mesh,
            WaterLevel = (darkest * 0.33f * data.TerrainHeight),
            ValleyVertices = valleyVertices.ToArray()
        };
    }
}
