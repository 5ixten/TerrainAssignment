using Unity.Mathematics;
using UnityEngine;


public struct TerrainData
{
    public Texture2D HeightMap;
    public Vector2 MiddlePoint;
    public int MiddlePointRadius;
    public bool UseMiddlePoint;
    public Vector2Int CornerResolution;
    public Vector2 TerrainSize;
    public float TerrainHeight;
    public bool Breaker;
    public Color TopColor;
    public Color CliffColor;
    public Color ValleyColor;
    public bool UsePerlinNoise;
    public float PerlinScale;
    public Vector2 TextureTiling;

}

public struct TerrainReturnData
{
    public Mesh Mesh;
    public float WaterLevel;
    public int[] ValleyVertices;
}

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class TerrainScript : MonoBehaviour
{
    private Terrain terrain;

    [Header("Form")]
    [SerializeField] Texture2D heightMap;
    [SerializeField] Vector2Int cornerResolution = new Vector2Int(256, 256);
    [SerializeField] Vector2 terrainSize = new Vector2(50, 50);
    [SerializeField] float terrainHeight = 9;
    [SerializeField] bool usePerlinNoise = false;
    [SerializeField] float perlinScale = 50;

    [Space(20)]
    [SerializeField] Vector2 middlePoint = Vector2.zero;
    [SerializeField] int middlePointRadius = 25;
    [SerializeField] bool useMiddlePoint = false;
    [Space(20)]

    [Header("Texturing")]
    [SerializeField] Vector2 textureTiling = new Vector2(2, 2);
    [SerializeField] Material terrainMaterial;
    [SerializeField] bool breaker;
    [Space(20)]
    [SerializeField] Color topColor;
    [SerializeField] Color cliffColor;
    [SerializeField] Color valleyColor;

    [Header("World Settings")]
    [SerializeField] float waveCrazyManipulator = 3;

    [Header("Gizmos")]
    [SerializeField] bool drawNormals;
    [SerializeField, Range(0.01f, 50)] float drawLength = 5;

    TerrainData data = new TerrainData();
    Mesh mesh;
    float waterLevel;
    int[] valleyVertices;

    public void Regenerate()
    {
        if (heightMap == null)
        {
            print("Heightmap is null, cannot generate terrain.");
            return;
        }

        if (terrain == null) terrain = new Terrain();

        // Vid omgenerering ska ingen omallokering för geometridatan göras
        data.HeightMap = heightMap;
        data.CornerResolution = cornerResolution;
        data.TerrainSize = terrainSize;
        data.TerrainHeight = terrainHeight;
        data.Breaker = breaker;
        data.TopColor = topColor;
        data.CliffColor = cliffColor;
        data.ValleyColor = valleyColor;
        data.MiddlePoint = middlePoint;
        data.UseMiddlePoint = useMiddlePoint;
        data.MiddlePointRadius = middlePointRadius;
        data.UsePerlinNoise = usePerlinNoise;
        data.PerlinScale = perlinScale;
        data.TextureTiling = textureTiling;

        TerrainReturnData terrainData = terrain.Regenerate(data);

        waterLevel = terrainData.WaterLevel;
        valleyVertices = terrainData.ValleyVertices;

        mesh = terrainData.Mesh;
        mesh.name = "TerrainMesh";
        GetComponent<MeshFilter>().mesh = mesh;

        MeshRenderer renderer = GetComponent<MeshRenderer>();
        //terrainMaterial.mainTextureScale = textureTiling;

        renderer.sharedMaterial = terrainMaterial;
    }

    private void OnValidate()
    {
        cornerResolution.x = Mathf.Clamp(cornerResolution.x, 2, 256);
        cornerResolution.y = Mathf.Clamp(cornerResolution.y, 2, 256);

        terrainSize.x = Mathf.Clamp(terrainSize.x, 1, 1000);
        terrainSize.y = Mathf.Clamp(terrainSize.y, 1, 1000);

        terrainHeight = Mathf.Clamp(terrainHeight, -500, 500);
        middlePointRadius = Mathf.Clamp(middlePointRadius, 0, 500);
        perlinScale = Mathf.Clamp(perlinScale, 1f, 1000f);
    }

    void Start()
    {
        Application.targetFrameRate = 60;
        Regenerate();
    }

    void Update()
    {
        Vector3[] verticies = mesh.vertices;

        foreach (int i in valleyVertices)
        {
            verticies[i].y += Mathf.Sin(
                (Time.time + verticies[i].x / 20 + verticies[i].z / 20)*2.67f) / (data.CornerResolution.magnitude/20)
                * (2 + i % 4) * waveCrazyManipulator * 0.01f * (data.TerrainSize.magnitude/40);
        }

        mesh.vertices = verticies;
        mesh.RecalculateNormals();

        
    }

    private void OnDrawGizmosSelected()
    {
        if (mesh == null || !drawNormals) return;

        Gizmos.color = Color.red;

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        Vector3 mousePos = Vector3.zero;

        if (Physics.Raycast(ray, out hit))
        {
            mousePos = hit.point;
        }

        int[] triangles = mesh.triangles;
        Vector3[] vertices = mesh.vertices;

        int t = 0;

        while (t+2 <= triangles.Length)
        {
            int i1 = triangles[t];
            int i2 = triangles[t + 1];
            int i3 = triangles[t + 2];

            Vector3 v1 = vertices[i1];
            Vector3 v2 = vertices[i2];
            Vector3 v3 = vertices[i3];

            Vector3 normal = Vector3.Cross(v2 - v1, v3 - v1).normalized;
            Vector3 center = (v1 + v2 + v3) / 3f;

            Vector3 start = transform.TransformPoint(center);
            Vector3 dir = transform.TransformDirection(normal);

            Gizmos.DrawLine(start, start + dir * drawLength);
            t += 3;
        }
    }

}
