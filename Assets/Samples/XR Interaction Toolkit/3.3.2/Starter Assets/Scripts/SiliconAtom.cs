using System.Collections.Generic;
using UnityEngine;

public class DiamondLatticeGenerator : MonoBehaviour
{
    [Header("Prefabs (Optional - Auto-creates if empty)")]
    public GameObject atomPrefab;
    public GameObject bondPrefab;

    [Header("Lattice Dimensions")]
    public float cellSize = 4f;
    public float atomRadius = 0.25f;
    public float bondRadius = 0.06f;

    [Header("Colors & Wireframe")]
    public Color atomColor = new Color(0.55f, 0.55f, 0.58f);
    public Color bondColor = new Color(0.8f, 0.8f, 0.8f);
    public Color boxLineColor = Color.black;
    public float boxLineWidth = 0.03f;

    // The 18 exact fractional coordinates of a diamond cubic unit cell
    private readonly Vector3[] fractionalCoords = new Vector3[]
    {
        // 8 Corner atoms
        new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f),
        new Vector3(0f, 1f, 0f), new Vector3(0f, 0f, 1f),
        new Vector3(1f, 1f, 0f), new Vector3(1f, 0f, 1f),
        new Vector3(0f, 1f, 1f), new Vector3(1f, 1f, 1f),

        // 6 Face-centered atoms
        new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, 0f, 0.5f),
        new Vector3(0f, 0.5f, 0.5f), new Vector3(0.5f, 0.5f, 1f),
        new Vector3(0.5f, 1f, 0.5f), new Vector3(1f, 0.5f, 0.5f),

        // 4 Interior tetrahedral atoms
        new Vector3(0.25f, 0.25f, 0.25f),
        new Vector3(0.75f, 0.75f, 0.25f),
        new Vector3(0.75f, 0.25f, 0.75f),
        new Vector3(0.25f, 0.75f, 0.75f)
    };

    void Start()
    {
        GenerateLattice();
    }

    public void GenerateLattice()
    {
        // Clear any existing children before generating
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        // Center the cube around this GameObject's origin
        Vector3 centerOffset = Vector3.one * (cellSize * 0.5f);
        List<Vector3> worldPositions = new List<Vector3>();

        Material atomMat = CreateMaterial(atomColor);
        Material bondMat = CreateMaterial(bondColor);

        // 1. Spawn the 18 Atoms
        for (int i = 0; i < fractionalCoords.Length; i++)
        {
            Vector3 pos = (fractionalCoords[i] * cellSize) - centerOffset;
            worldPositions.Add(pos);

            GameObject atom = atomPrefab != null
                ? Instantiate(atomPrefab, transform)
                : GameObject.CreatePrimitive(PrimitiveType.Sphere);

            atom.name = $"Atom_{i}";
            atom.transform.SetParent(transform, false);
            atom.transform.localPosition = pos;
            atom.transform.localScale = Vector3.one * (atomRadius * 2f);

            if (atomPrefab == null)
                atom.GetComponent<Renderer>().material = atomMat;
        }

        // 2. Spawn Bonds between nearest neighbors (distance = sqrt(3)/4 * cellSize)
        float targetBondDist = (Mathf.Sqrt(3f) / 4f) * cellSize;
        float tolerance = 0.05f * cellSize;

        for (int i = 0; i < worldPositions.Count; i++)
        {
            for (int j = i + 1; j < worldPositions.Count; j++)
            {
                float dist = Vector3.Distance(worldPositions[i], worldPositions[j]);
                if (Mathf.Abs(dist - targetBondDist) < tolerance)
                {
                    CreateBond(worldPositions[i], worldPositions[j], bondMat);
                }
            }
        }

        // 3. Draw the 12 dotted edges of the outer cube
        DrawDottedBoundingBox(centerOffset);
    }

    private void CreateBond(Vector3 start, Vector3 end, Material mat)
    {
        GameObject bond = bondPrefab != null
            ? Instantiate(bondPrefab, transform)
            : GameObject.CreatePrimitive(PrimitiveType.Cylinder);

        bond.name = "Bond";
        bond.transform.SetParent(transform, false);

        // Position at midpoint and point Y-axis toward the end atom
        bond.transform.localPosition = (start + end) * 0.5f;
        bond.transform.up = (end - start).normalized;

        // Unity's default cylinder is 2 units tall, so half-distance is used for Y scale
        float length = Vector3.Distance(start, end);
        bond.transform.localScale = new Vector3(bondRadius * 2f, length * 0.5f, bondRadius * 2f);

        if (bondPrefab == null)
            bond.GetComponent<Renderer>().material = mat;
    }

    private void DrawDottedBoundingBox(Vector3 offset)
    {
        // Define the 8 corners of the bounding cube
        Vector3[] c = new Vector3[8];
        c[0] = new Vector3(0, 0, 0) - offset;
        c[1] = new Vector3(cellSize, 0, 0) - offset;
        c[2] = new Vector3(cellSize, 0, cellSize) - offset;
        c[3] = new Vector3(0, 0, cellSize) - offset;
        c[4] = new Vector3(0, cellSize, 0) - offset;
        c[5] = new Vector3(cellSize, cellSize, 0) - offset;
        c[6] = new Vector3(cellSize, cellSize, cellSize) - offset;
        c[7] = new Vector3(0, cellSize, cellSize) - offset;

        // Pairs of corner indices forming the 12 cube edges
        int[,] edges = new int[,]
        {
            {0,1}, {1,2}, {2,3}, {3,0}, // Bottom face
            {4,5}, {5,6}, {6,7}, {7,4}, // Top face
            {0,4}, {1,5}, {2,6}, {3,7}  // Vertical pillars
        };

        Material dottedMat = CreateDottedLineMaterial();

        for (int i = 0; i < 12; i++)
        {
            GameObject edgeObj = new GameObject($"CubeEdge_{i}");
            edgeObj.transform.SetParent(transform, false);

            LineRenderer lr = edgeObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 2;
            lr.SetPosition(0, c[edges[i, 0]]);
            lr.SetPosition(1, c[edges[i, 1]]);

            lr.startWidth = boxLineWidth;
            lr.endWidth = boxLineWidth;
            lr.material = dottedMat;
            lr.textureMode = LineTextureMode.Tile;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    private Material CreateMaterial(Color color)
    {
        // Works in both URP and Built-in Render Pipeline
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.color = color;
        return mat;
    }

    private Material CreateDottedLineMaterial()
    {
        // Generates a crisp 2-pixel (1 opaque, 1 transparent) repeating texture in code
        Texture2D dotTex = new Texture2D(2, 1, TextureFormat.RGBA32, false);
        dotTex.filterMode = FilterMode.Point;
        dotTex.wrapMode = TextureWrapMode.Repeat;
        dotTex.SetPixel(0, 0, boxLineColor);
        dotTex.SetPixel(1, 0, Color.clear);
        dotTex.Apply();

        Shader shader = Shader.Find("Sprites/Default");
        Material mat = new Material(shader);
        mat.mainTexture = dotTex;
        // Adjust X tiling to control dot spacing
        mat.mainTextureScale = new Vector2(cellSize * 6f, 1f);
        return mat;
    }
}
