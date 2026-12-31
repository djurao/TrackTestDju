using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pulls the deep snow up to the gates. Finds every RaceGate below this object and tells the
/// snow shader where deep snow starts on each side, with a smooth edge from gate to gate.
/// Updates by itself when a gate or flag is moved, widened, added or deleted.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class SnowCorridor : MonoBehaviour
{
    [Tooltip("The track. Its mesh needs Read/Write enabled and UV0 running across (U) and down (V) the piste.")]
    public Transform track;

    [Range(0f, 25f)]
    [Tooltip("Race snow left between a flag and the deep snow, in metres.")]
    public float distanceFromFlags = 4f;

    [Tooltip("Turn on only if gates move while the game is running.")]
    public bool updateWhilePlaying;

    const int Samples = 1024;
    static readonly int EdgesId = Shader.PropertyToID("_SnowCorridorEdges");
    static readonly int ParamsId = Shader.PropertyToID("_SnowCorridorParams");

    readonly List<Vector3> flags = new List<Vector3>(); // left, right, left, right...
    readonly List<Vector3> previousFlags = new List<Vector3>();
    float previousDistance;
    Matrix4x4 previousTrack;
    Mesh mesh;
    Vector3[] vertices;
    Vector2[] uvs;
    int[] triangles;
    Texture2D edges;
    Vector2[] edgeTable;
    float edgeMinV, edgeMaxV;
    Material snowMaterial;

    void OnEnable()
    {
        previousFlags.Clear();
        Refresh(true);
    }

    /// <summary>
    /// How deep the snow is where a ray hit it: 0 on race snow, 1 in deep snow.
    /// Uses the same border as the snow shader, without its small wobble.
    /// </summary>
    public float GetDeepSnow(RaycastHit hit)
    {
        // Slopes next to the track are always deep snow.
        if (track == null || !hit.collider.transform.IsChildOf(track))
            return 1f;
        if (snowMaterial == null)
        {
            Renderer trackRenderer = track.GetComponentInChildren<Renderer>();
            if (trackRenderer != null)
                snowMaterial = trackRenderer.sharedMaterial;
        }
        float raceWidth = snowMaterial != null ? snowMaterial.GetFloat("_RaceWidth") : 0.6f;
        float softness = snowMaterial != null ? snowMaterial.GetFloat("_EdgeSoftness") : 0.05f;
        Vector2 uv = hit.textureCoord;
        Vector2 border = new Vector2(0.5f - raceWidth * 0.5f, 0.5f + raceWidth * 0.5f);
        if (edgeTable != null)
            border = SnowCorridorMath.Sample(edgeTable, edgeMinV, edgeMaxV, uv.y);
        return SnowCorridorMath.DeepSnow(uv.x, border, softness);
    }

    void OnDisable()
    {
        // The snow falls back to the material's Race Snow Width.
        Shader.SetGlobalVector(ParamsId, Vector4.zero);
        if (edges != null)
        {
            if (Application.isPlaying) Destroy(edges);
            else DestroyImmediate(edges);
        }
        edges = null;
        edgeTable = null;
        snowMaterial = null;
        mesh = null;
    }

    void Update()
    {
        if (!Application.isPlaying || updateWhilePlaying)
            Refresh(false);
    }

    /// <summary>All gates from start to finish, ordered along the track.</summary>
    public List<RaceGate> GatesInOrder()
    {
        List<RaceGate> gates = new List<RaceGate>();
        foreach (RaceGate gate in GetComponentsInChildren<RaceGate>())
            if (gate.leftFlag != null && gate.rightFlag != null)
                gates.Add(gate);
        if (track == null || !LoadTrack())
            return gates;

        Dictionary<RaceGate, float> along = new Dictionary<RaceGate, float>();
        foreach (RaceGate gate in gates)
            along[gate] = SnowCorridorMath.ToTrackUV(vertices, triangles, uvs, (gate.leftFlag.position + gate.rightFlag.position) * 0.5f).y;
        gates.Sort((a, b) => along[a].CompareTo(along[b]));
        return gates;
    }

    void Refresh(bool force)
    {
        if (track == null)
            return;

        flags.Clear();
        foreach (RaceGate gate in GetComponentsInChildren<RaceGate>())
        {
            if (gate.leftFlag == null || gate.rightFlag == null)
                continue;
            flags.Add(gate.leftFlag.position);
            flags.Add(gate.rightFlag.position);
        }

        if (!force && !HasChanged())
            return;

        previousFlags.Clear();
        previousFlags.AddRange(flags);
        previousDistance = distanceFromFlags;
        previousTrack = track.localToWorldMatrix;

        if (flags.Count == 0 || !LoadTrack())
        {
            edgeTable = null;
            Shader.SetGlobalVector(ParamsId, Vector4.zero);
            return;
        }

        float minV, maxV;
        Vector2[] result = SnowCorridorMath.Build(vertices, triangles, uvs, flags, distanceFromFlags, Samples, out minV, out maxV);
        edgeTable = result;
        edgeMinV = minV;
        edgeMaxV = maxV;
        Upload(result, minV, maxV);
    }

    bool HasChanged()
    {
        if (flags.Count != previousFlags.Count || distanceFromFlags != previousDistance || track.localToWorldMatrix != previousTrack)
            return true;
        for (int i = 0; i < flags.Count; i++)
            if ((flags[i] - previousFlags[i]).sqrMagnitude > 0.000001f)
                return true;
        return false;
    }

    bool LoadTrack()
    {
        MeshFilter filter = track.GetComponentInChildren<MeshFilter>();
        Mesh trackMesh = filter != null ? filter.sharedMesh : null;
        if (trackMesh == null)
            return false;
        if (!trackMesh.isReadable)
        {
            Debug.LogWarning("SnowCorridor: turn on Read/Write in the track model's import settings.", this);
            return false;
        }
        if (mesh != trackMesh)
        {
            mesh = trackMesh;
            uvs = mesh.uv;
            triangles = mesh.triangles;
        }
        vertices = mesh.vertices;
        Matrix4x4 toWorld = filter.transform.localToWorldMatrix;
        for (int i = 0; i < vertices.Length; i++)
            vertices[i] = toWorld.MultiplyPoint3x4(vertices[i]);
        return uvs.Length == vertices.Length;
    }

    void Upload(Vector2[] result, float minV, float maxV)
    {
        if (edges == null)
        {
            edges = new Texture2D(Samples, 1, TextureFormat.RGBAHalf, false, true)
            {
                name = "Snow Corridor Edges",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
        }
        Color[] pixels = new Color[Samples];
        for (int i = 0; i < Samples; i++)
            pixels[i] = new Color(result[i].x, result[i].y, 0f, 1f);
        edges.SetPixels(pixels);
        edges.Apply(false);

        // uv.x of the lookup = v * scale + offset, landing on texel centres.
        float scale = (Samples - 1f) / Samples / (maxV - minV);
        Shader.SetGlobalTexture(EdgesId, edges);
        Shader.SetGlobalVector(ParamsId, new Vector4(scale, 0.5f / Samples - minV * scale, 1f, 0f));
    }

    /// <summary>Puts every flag back on the snow. Use after moving gates (component menu, three dots).</summary>
    [ContextMenu("Snap Flags To Snow")]
    void SnapFlagsToSnow()
    {
        if (track == null || !LoadTrack())
            return;
        foreach (RaceGate gate in GetComponentsInChildren<RaceGate>())
        {
            Snap(gate.leftFlag);
            Snap(gate.rightFlag);
        }
    }

    void Snap(Transform flag)
    {
        float height;
        if (flag == null || !SnowCorridorMath.TryGetHeight(vertices, triangles, flag.position, out height))
            return;
#if UNITY_EDITOR
        if (!Application.isPlaying)
            UnityEditor.Undo.RecordObject(flag, "Snap Flags To Snow");
#endif
        flag.position = new Vector3(flag.position.x, height, flag.position.z);
#if UNITY_EDITOR
        if (!Application.isPlaying)
            UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(flag);
#endif
    }
}
