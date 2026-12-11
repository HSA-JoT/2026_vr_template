using UnityEngine;

public class PhosphorusMoleculeGenerator : MonoBehaviour
{
    [Header("Prefabs (Optional - Auto-creates if empty)")]
    public GameObject atomPrefab;
    public GameObject bondPrefab;

    [Header("Molecule Dimensions")]
    [Tooltip("Distance from the center of the tetrahedron to each atom")]
    public float moleculeRadius = 0.12f;
    public float atomRadius = 0.035f;
    public float bondRadius = 0.006f;

    [Header("Colors & Material (Matching Image)")]
    public Color phosphorusColor = new Color(1.0f, 0.65f, 0.10f); // Golden orange
    public Color bondColor = new Color(0.45f, 0.45f, 0.48f);       // Metallic gray
    [Range(0f, 1f)] public float atomSmoothness = 0.75f;
    [Range(0f, 1f)] public float bondMetallic = 0.6f;

    void Start()
    {
        GeneratePhosphorusP4();
    }

    // Automatically rebuilds the molecule in Edit mode when dimensions or colors change
    void OnValidate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null) GeneratePhosphorusP4();
        };
#endif
    }

    public void GeneratePhosphorusP4()
    {
        // Clear any existing children
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        // Exact normalized coordinates for a regular tetrahedron
        // Oriented with 1 top apex (+Y) and 3 base atoms at the bottom
        float baseY = -1f / 3f;
        float baseR = Mathf.Sqrt(8f / 9f);

        Vector3[] tetraVertices = new Vector3[]
        {
            new Vector3(0f, 1f, 0f), // Top apex atom
            new Vector3(baseR * Mathf.Cos(0f), baseY, baseR * Mathf.Sin(0f)),
            new Vector3(baseR * Mathf.Cos(2f * Mathf.PI / 3f), baseY, baseR * Mathf.Sin(2f * Mathf.PI / 3f)),
            new Vector3(baseR * Mathf.Cos(4f * Mathf.PI / 3f), baseY, baseR * Mathf.Sin(4f * Mathf.PI / 3f))
        };

        Material atomMat = CreateMaterial(phosphorusColor, 0.1f, atomSmoothness);
        Material bondMat = CreateMaterial(bondColor, bondMetallic, 0.7f);

        // 1. Spawn the 4 Phosphorus Atoms relative to this GameObject's Transform origin
        Vector3[] localPositions = new Vector3[4];
        for (int i = 0; i < 4; i++)
        {
            localPositions[i] = tetraVertices[i] * moleculeRadius;

            GameObject atom = atomPrefab != null
                ? Instantiate(atomPrefab, transform)
                : GameObject.CreatePrimitive(PrimitiveType.Sphere);

            atom.name = $"Phosphorus_P{i + 1}";
            atom.transform.SetParent(transform, false);
            atom.transform.localPosition = localPositions[i];
            atom.transform.localScale = Vector3.one * (atomRadius * 2f);

            if (atomPrefab == null)
                atom.GetComponent<Renderer>().sharedMaterial = atomMat;
        }

        // 2. Spawn all 6 Bonds (connect every pair of atoms in the tetrahedron)
        for (int i = 0; i < 4; i++)
        {
            for (int j = i + 1; j < 4; j++)
            {
                CreateBond(localPositions[i], localPositions[j], bondMat);
            }
        }
    }

    private void CreateBond(Vector3 start, Vector3 end, Material mat)
    {
        GameObject bond = bondPrefab != null
            ? Instantiate(bondPrefab, transform)
            : GameObject.CreatePrimitive(PrimitiveType.Cylinder);

        bond.name = "P_P_Bond";
        bond.transform.SetParent(transform, false);
        bond.transform.localPosition = (start + end) * 0.5f;
        bond.transform.up = (end - start).normalized;

        float length = Vector3.Distance(start, end);
        bond.transform.localScale = new Vector3(bondRadius * 2f, length * 0.5f, bondRadius * 2f);

        if (bondPrefab == null)
            bond.GetComponent<Renderer>().sharedMaterial = mat;
    }

    private Material CreateMaterial(Color color, float metallic, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

        Material mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
        return mat;
    }
}
