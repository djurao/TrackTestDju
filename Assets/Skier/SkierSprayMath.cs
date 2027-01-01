using UnityEngine;

/// <summary>Decides how much snow the skis throw and where it goes.</summary>
public static class SkierSprayMath
{
    /// <summary>0..1, from the way the skis move over the snow.</summary>
    public static float Amount(float speed, float slide, float steer, float deepSnow, float braking)
    {
        float drift = Mathf.Clamp01((slide - 0.05f) / 0.35f) * Mathf.Clamp01(speed / 12f);
        float carve = Mathf.Abs(steer) * Mathf.Clamp01((speed - 7f) / 14f) * 0.3f;
        float deep = deepSnow * Mathf.Clamp01(speed / 9f) * 0.75f;
        float brake = braking * Mathf.Clamp01(speed / 9f) * 0.7f;
        return Mathf.Clamp01(Mathf.Max(drift, Mathf.Max(deep, brake)) + carve);
    }

    /// <summary>Sideways direction the snow flies: where the skis slide to, or the outside of the turn.</summary>
    public static Vector3 Sideways(Vector3 velocity, Vector3 skiDirection, Vector3 right, float steer)
    {
        Vector3 slip = velocity - skiDirection * Vector3.Dot(velocity, skiDirection);
        return slip * 0.6f + right * (-steer * 3.2f);
    }

    /// <summary>
    /// Speed of one bit of snow leaving the edge. All snow leaves in one thin fan: low snow is fast
    /// and flies far, high snow is slower. That is what makes it look like a sheet, not a cloud.
    /// </summary>
    /// <param name="rise">0..1, place in the fan from flat to steep.</param>
    public static Vector3 Launch(Vector3 sideways, Vector3 up, float speed, float amount, float power, float rise)
    {
        float width = sideways.magnitude;
        Vector3 direction = width > 0.01f ? sideways * (1f / width) : up;
        float angle = 0.22f + 0.98f * rise;
        float launch = power * (1.6f + Mathf.Min(width, 9f) * 0.55f + speed * 0.10f) * (0.45f + 0.65f * amount) * (1.2f - 0.45f * rise);
        return direction * (Mathf.Cos(angle) * launch) + up * (Mathf.Sin(angle) * launch);
    }

    /// <summary>Where thrown snow is after some time, slowed by air and pulled down.</summary>
    public static Vector3 Fly(Vector3 origin, Vector3 velocity, float time, float gravity, float drag)
    {
        float travel = (1f - Mathf.Exp(-drag * time)) / drag;
        Vector3 at = origin + velocity * travel;
        at.y -= gravity / drag * (time - travel);
        return at;
    }
}
