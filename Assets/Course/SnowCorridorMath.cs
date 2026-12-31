using System.Collections.Generic;
using UnityEngine;

/// <summary>Geometry behind SnowCorridor. Everything is in world space, seen from above.</summary>
public static class SnowCorridorMath
{
    struct GateEdge
    {
        public float v, left, right;
    }

    /// <summary>
    /// Returns where deep snow starts on the left (x) and right (y) as track U,
    /// for evenly spaced V from minV to maxV. Flags come in pairs.
    /// </summary>
    public static Vector2[] Build(Vector3[] vertices, int[] triangles, Vector2[] uvs, IList<Vector3> flags,
        float distance, int samples, out float minV, out float maxV)
    {
        minV = float.MaxValue;
        maxV = float.MinValue;
        foreach (Vector2 uv in uvs)
        {
            minV = Mathf.Min(minV, uv.y);
            maxV = Mathf.Max(maxV, uv.y);
        }

        List<GateEdge> gates = new List<GateEdge>();
        for (int i = 0; i + 1 < flags.Count; i += 2)
        {
            Vector3 a = flags[i], b = flags[i + 1];
            Vector3 outward = b - a;
            outward.y = 0f;
            outward = outward.sqrMagnitude > 0.0001f ? outward.normalized : Vector3.right;

            Vector2 uvA = ToTrackUV(vertices, triangles, uvs, a - outward * distance);
            Vector2 uvB = ToTrackUV(vertices, triangles, uvs, b + outward * distance);
            GateEdge gate;
            gate.v = (uvA.y + uvB.y) * 0.5f;
            gate.left = Mathf.Min(uvA.x, uvB.x);
            gate.right = Mathf.Max(uvA.x, uvB.x);
            gates.Add(gate);
        }
        gates.Sort((x, y) => x.v.CompareTo(y.v));

        Vector2[] result = new Vector2[samples];
        int next = 0;
        for (int i = 0; i < samples; i++)
        {
            float v = Mathf.Lerp(minV, maxV, i / (samples - 1f));
            while (next < gates.Count && gates[next].v < v)
                next++;
            GateEdge before = gates[Mathf.Max(next - 1, 0)];
            GateEdge after = gates[Mathf.Min(next, gates.Count - 1)];
            float gap = after.v - before.v;
            float t = gap > 0.0001f ? Mathf.Clamp01((v - before.v) / gap) : 0f;
            t = t * t * (3f - 2f * t);
            result[i] = new Vector2(Mathf.Lerp(before.left, after.left, t), Mathf.Lerp(before.right, after.right, t));
        }
        return result;
    }

    /// <summary>Left (x) and right (y) border at one place along the track.</summary>
    public static Vector2 Sample(Vector2[] table, float minV, float maxV, float v)
    {
        float at = Mathf.Clamp01((v - minV) / (maxV - minV)) * (table.Length - 1);
        int index = Mathf.Min((int)at, table.Length - 2);
        float t = at - index;
        return table[index] * (1f - t) + table[index + 1] * t;
    }

    /// <summary>0 between the borders, 1 outside, with the shader's soft edge.</summary>
    public static float DeepSnow(float u, Vector2 border, float softness)
    {
        float middle = (border.x + border.y) * 0.5f;
        float outside = (Mathf.Abs(u - middle) - (border.y - border.x) * 0.5f) * 2f;
        float t = Mathf.Clamp01((outside + softness) / Mathf.Max(2f * softness, 0.0001f));
        return t * t * (3f - 2f * t);
    }

    public static bool TryGetHeight(Vector3[] vertices, int[] triangles, Vector3 point, out float height)
    {
        int triangle;
        Vector3 weights = Locate(vertices, triangles, point, out triangle);
        height = vertices[triangles[triangle]].y * weights.x
            + vertices[triangles[triangle + 1]].y * weights.y
            + vertices[triangles[triangle + 2]].y * weights.z;
        return Mathf.Min(weights.x, Mathf.Min(weights.y, weights.z)) > -0.001f;
    }

    public static Vector2 ToTrackUV(Vector3[] vertices, int[] triangles, Vector2[] uvs, Vector3 point)
    {
        // Off the track the closest triangle is simply continued, so U runs past 0 or 1: no deep snow on that side.
        int triangle;
        Vector3 weights = Locate(vertices, triangles, point, out triangle);
        return uvs[triangles[triangle]] * weights.x
            + uvs[triangles[triangle + 1]] * weights.y
            + uvs[triangles[triangle + 2]] * weights.z;
    }

    /// <summary>Finds the triangle under or over the point, or the closest one, and the point's weights in it.</summary>
    static Vector3 Locate(Vector3[] vertices, int[] triangles, Vector3 point, out int triangle)
    {
        triangle = 0;
        Vector3 best = new Vector3(1f, 0f, 0f);
        float bestDistance = float.MaxValue;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
            float area = (b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z);
            if (Mathf.Abs(area) < 0.000001f)
                continue;
            float wb = ((point.x - a.x) * (c.z - a.z) - (c.x - a.x) * (point.z - a.z)) / area;
            float wc = ((b.x - a.x) * (point.z - a.z) - (point.x - a.x) * (b.z - a.z)) / area;
            float wa = 1f - wb - wc;
            if (wa >= -0.0001f && wb >= -0.0001f && wc >= -0.0001f)
            {
                triangle = i;
                return new Vector3(wa, wb, wc);
            }
            float dx = (a.x + b.x + c.x) / 3f - point.x, dz = (a.z + b.z + c.z) / 3f - point.z;
            float distance = dx * dx + dz * dz;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                triangle = i;
                best = new Vector3(wa, wb, wc);
            }
        }
        return best;
    }
}
