using System.Collections.Generic;
using UnityEngine;

public class BoronLatticeGenerator : MonoBehaviour
{
    [Header("Prefabs (Optional - Auto-creates if empty)")]
    public GameObject atomPrefab;
    public GameObject bondPrefab;

    [Header("Structure Settings")]
    [Tooltip("Number of rhombohedral unit cells to tile along each axis (2x2x2 matches the multi-cluster view)")]
    public Vector3Int cellRepeats = new Vector3Int(2, 2, 2);
    public float visualScale = 0.04f;
    public float atomRadius = 0.012f;
    public float bondRadius = 0.0035f;

    [Header("Bond Distance Threshold (in Angstroms)")]
    public float minBondAngstroms = 1.50f;
    public float maxBondAngstroms = 1.90f;

    [Header("Colors (Matching Image)")]
    public Color boronColor = new Color(0.15f, 0.85f, 0.15f); // Bright green
    public Color bondColor = new Color(0.95f, 0.90f, 0.10f);  // Yellow

    [Header("Optional: Paste Custom XYZ Coordinates")]
    [TextArea(5, 12)]
    public string customXyzData = "";

    // Rhombohedral lattice parameters for alpha-Boron (a = 5.06 A, alpha = 58.06 deg)
    private const float A_LAT = 5.06f;
    private const float ALPHA_DEG = 58.06f;

    // Fractional coordinates of the 12 atoms in the primitive rhombohedral unit cell (Space Group R-3m)
    private readonly Vector3[] alphaBoronFractional = new Vector3[]
    {
        // B1 Wyckoff 6h site (x1 = 0.0104, z1 = -0.3427)
        new Vector3( 0.0104f,  0.0104f, -0.3427f),
        new Vector3(-0.3427f,  0.0104f,  0.0104f),
        new Vector3( 0.0104f, -0.3427f,  0.0104f),
        new Vector3(-0.0104f, -0.0104f,  0.3427f),
        new Vector3( 0.3427f, -0.0104f, -0.0104f),
        new Vector3(-0.0104f,  0.3427f, -0.0104f),

        // B2 Wyckoff 6h site (x2 = 0.2206, z2 = -0.3677)
        new Vector3( 0.2206f,  0.2206f, -0.3677f),
        new Vector3(-0.3677f,  0.2206f,  0.2206f),
        new Vector3( 0.2206f, -0.3677f,  0.2206f),
        new Vector3(-0.2206f, -0.2206f,  0.3677f),
        new Vector3( 0.3677f, -0.2206f, -0.2206f),
        new Vector3(-0.2206f,  0.3677f, -0.2206f)
    };

    void Start()
    {
        GenerateBoronStructure();
    }

    // Automatically rebuilds the lattice in Edit mode when dimensions or colors change
    void OnValidate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null) GenerateBoronStructure();
        };
#endif
    }

    public void GenerateBoronStructure()
    {
        // Clear previous objects
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        List<Vector3> angstromPositions = new List<Vector3>();

        if (!string.IsNullOrWhiteSpace(customXyzData))
        {
            angstromPositions = ParseXyzText(customXyzData);
        }
        else
        {
            angstromPositions = BuildRhombohedralSupercell();
        }

        if (angstromPositions.Count == 0) return;

        // Calculate geometric center so the model rotates around its middle
        Vector3 centroid = Vector3.zero;
        foreach (Vector3 p in angstromPositions) centroid += p;
        centroid /= angstromPositions.Count;

        Material atomMat = CreateMaterial(boronColor);
        Material bondMat = CreateMaterial(bondColor);

        // 1. Spawn Boron Atoms relative to this GameObject's Transform origin
        List<Vector3> scenePositions = new List<Vector3>(angstromPositions.Count);
        for (int i = 0; i < angstromPositions.Count; i++)
        {
            Vector3 scaledPos = (angstromPositions[i] - centroid) * visualScale;
            scenePositions.Add(scaledPos);

            GameObject atom = atomPrefab != null
                ? Instantiate(atomPrefab, transform)
                : GameObject.CreatePrimitive(PrimitiveType.Sphere);

            atom.name = $"Boron_{i}";
            atom.transform.SetParent(transform, false);
            atom.transform.localPosition = scaledPos;
            atom.transform.localScale = Vector3.one * (atomRadius * 2f);

            if (atomPrefab == null)
                atom.GetComponent<Renderer>().sharedMaterial = atomMat;
        }

        // 2. Spawn Bonds between neighboring Boron atoms (both intra- and inter-icosahedral)
        for (int i = 0; i < angstromPositions.Count; i++)
        {
            for (int j = i + 1; j < angstromPositions.Count; j++)
            {
                float distAngstroms = Vector3.Distance(angstromPositions[i], angstromPositions[j]);
                if (distAngstroms >= minBondAngstroms && distAngstroms <= maxBondAngstroms)
                {
                    CreateBond(scenePositions[i], scenePositions[j], bondMat);
                }
            }
        }
    }

    private List<Vector3> BuildRhombohedralSupercell()
    {
        // Convert rhombohedral lattice parameters (a, alpha) into 3D Cartesian basis vectors
        float alphaRad = ALPHA_DEG * Mathf.Deg2Rad;
        float cosA = Mathf.Cos(alphaRad);
        float sinA = Mathf.Sin(alphaRad);

        Vector3 a1 = new Vector3(A_LAT, 0f, 0f);
        Vector3 a2 = new Vector3(A_LAT * cosA, A_LAT * sinA, 0f);
        float cx = A_LAT * cosA;
        float cy = A_LAT * (cosA - cosA * cosA) / sinA;
        float cz = Mathf.Sqrt(Mathf.Max(0f, A_LAT * A_LAT - cx * cx - cy * cy));
        Vector3 a3 = new Vector3(cx, cy, cz);

        List<Vector3> points = new List<Vector3>();

        for (int ix = 0; ix < Mathf.Max(1, cellRepeats.x); ix++)
        {
            for (int iy = 0; iy < Mathf.Max(1, cellRepeats.y); iy++)
            {
                for (int iz = 0; iz < Mathf.Max(1, cellRepeats.z); iz++)
                {
                    Vector3 cellShift = new Vector3(ix, iy, iz);
                    foreach (Vector3 frac in alphaBoronFractional)
                    {
                        Vector3 f = frac + cellShift;
                        Vector3 cart = f.x * a1 + f.y * a2 + f.z * a3;
                        points.Add(cart);
                    }
                }
            }
        }
        return points;
    }

    private List<Vector3> ParseXyzText(string xyz)
    {
        List<Vector3> points = new List<Vector3>();
        string[] lines = xyz.Split('\n');

        foreach (string rawLine in lines)
        {
            string line = rawLine.Trim();
            if (string.IsNullOrEmpty(line)) continue;

            string[] parts = line.Split(new char[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
            // Matches standard XYZ format: "B  1.234  5.678  9.012"
            if (parts.Length >= 4 &&
                float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float x) &&
                float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float y) &&
                float.TryParse(parts[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float z))
            {
                points.Add(new Vector3(x, y, z));
            }
        }
        return points;
    }

    private void CreateBond(Vector3 start, Vector3 end, Material mat)
    {
        GameObject bond = bondPrefab != null
            ? Instantiate(bondPrefab, transform)
            : GameObject.CreatePrimitive(PrimitiveType.Cylinder);

        bond.name = "B_Bond";
        bond.transform.SetParent(transform, false);
        bond.transform.localPosition = (start + end) * 0.5f;
        bond.transform.up = (end - start).normalized;

        float length = Vector3.Distance(start, end);
        bond.transform.localScale = new Vector3(bondRadius * 2f, length * 0.5f, bondRadius * 2f);

        if (bondPrefab == null)
            bond.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private Material CreateMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.color = color;
        return mat;
    }
}
