using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One continuous sheet of snow from one ski. Remembers how the ski threw snow during the last moment
/// and lets every bit of it fly on from there, so the sheet bends and trails behind by itself.
/// </summary>
public class SnowSheet
{
    const int Columns = 44;
    const int Rows = 7;
    const float Interval = 0.02f;
    const float Life = 0.8f;
    const float Gravity = 9f;
    const float Drag = 1.15f;
    const float MetresPerTile = 2.6f;

    struct Throw
    {
        public float age;
        public Vector3 origin;
        public Vector3 carry;
        public Vector3 sideways;
        public Vector3 up;
        public float speed;
        public float amount;
        public float distance;
    }

    readonly List<Throw> throws = new List<Throw>(Columns); // newest first
    readonly List<Vector3> vertices = new List<Vector3>(Columns * Rows);
    readonly List<Vector4> data = new List<Vector4>(Columns * Rows);
    readonly Mesh mesh;
    readonly GameObject holder;
    readonly MeshRenderer renderer;
    float travelled;

    public IList<Vector3> Vertices
    {
        get { return vertices; }
    }

    public IList<Vector4> Data
    {
        get { return data; }
    }

    public SnowSheet(string name, Material material)
    {
        holder = new GameObject(name);
        mesh = new Mesh();
        mesh.name = name;
        mesh.MarkDynamic();
        holder.AddComponent<MeshFilter>().sharedMesh = mesh;
        renderer = holder.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.receiveShadows = false;
        renderer.enabled = false;

        for (int i = 0; i < Columns * Rows; i++)
        {
            vertices.Add(Vector3.zero);
            data.Add(new Vector4(0f, 0f, 0f, 1f));
        }
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, data);
        mesh.SetTriangles(Triangles(), 0);
    }

    public static int[] Triangles()
    {
        int[] triangles = new int[(Columns - 1) * (Rows - 1) * 6];
        int at = 0;
        for (int column = 0; column < Columns - 1; column++)
        {
            for (int row = 0; row < Rows - 1; row++)
            {
                int a = column * Rows + row, b = a + Rows;
                triangles[at++] = a;
                triangles[at++] = a + 1;
                triangles[at++] = b;
                triangles[at++] = b;
                triangles[at++] = a + 1;
                triangles[at++] = b + 1;
            }
        }
        return triangles;
    }

    public void Clear()
    {
        throws.Clear();
        renderer.enabled = false;
    }

    public void Destroy()
    {
        Object.Destroy(mesh);
        Object.Destroy(holder);
    }

    /// <param name="amount">0..1, how much snow this ski throws right now.</param>
    public void Step(float dt, Vector3 origin, Vector3 velocity, Vector3 sideways, Vector3 up, float amount, float power, float opacity)
    {
        for (int i = throws.Count - 1; i >= 0; i--)
        {
            Throw old = throws[i];
            old.age += dt;
            throws[i] = old;
            if (old.age > Life)
                throws.RemoveAt(i);
        }

        float speed = velocity.magnitude;
        travelled += speed * dt;
        if (travelled > 1000f && throws.Count == 0)
            travelled = 0f;

        if (amount > 0.02f || throws.Count > 0)
        {
            // The newest column sticks to the ski; older ones are on their own.
            bool release = throws.Count == 0 || throws.Count == 1 || throws[1].age >= Interval;
            Throw live = new Throw
            {
                origin = origin,
                carry = velocity * 0.74f,
                sideways = sideways,
                up = up,
                speed = speed,
                amount = amount,
                distance = travelled
            };
            if (release && throws.Count < Columns)
                throws.Insert(0, live);
            else
                throws[0] = live;
        }

        bool visible = false;
        foreach (Throw one in throws)
            visible |= one.amount > 0.02f;
        renderer.enabled = visible;
        if (!visible)
        {
            if (amount <= 0.02f)
                throws.Clear();
            return;
        }
        Build(power, opacity);
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, data);
        mesh.RecalculateBounds();
    }

    void Build(float power, float opacity)
    {
        for (int column = 0; column < Columns; column++)
        {
            Throw one = throws[Mathf.Min(column, throws.Count - 1)];
            float old = Mathf.Clamp01(one.age / Life);
            // Full right at the ski, thinner as it spreads, gone at the end.
            float visibility = Mathf.Clamp01(one.amount * 1.5f) * Mathf.Clamp01((1f - old) * 2.2f) * opacity;
            if (column >= throws.Count - 1)
                visibility = 0f;
            for (int row = 0; row < Rows; row++)
            {
                float rise = row / (Rows - 1f);
                Vector3 launch = SkierSprayMath.Launch(one.sideways, one.up, one.speed, one.amount, power, rise);
                // A slow ripple along the sheet keeps the upper edge alive.
                float ripple = 1f + 0.16f * rise * Mathf.Sin(one.distance * 2.1f) + 0.09f * rise * Mathf.Sin(one.distance * 5.3f + 1.7f);
                int index = column * Rows + row;
                vertices[index] = SkierSprayMath.Fly(one.origin, one.carry + launch * ripple, one.age, Gravity, Drag);
                float torn = Mathf.Clamp01(0.10f + 0.62f * old + 0.34f * rise * rise + 0.25f * (1f - one.amount));
                data[index] = new Vector4(one.distance / MetresPerTile, 0.04f + 0.92f * rise, visibility * (row == Rows - 1 ? 0f : 1f), torn);
            }
        }
    }
}
