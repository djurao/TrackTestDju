using UnityEngine;

/// <summary>Decides how much snow the skis throw and where it goes.</summary>
public static class SkierSprayMath
{
    /// <summary>0..1, from the way the skis move over the snow.</summary>
    public static float Amount(float speed, float slide, float steer, float deepSnow, float braking)
    {
        float drift = Mathf.Clamp01((slide - 0.06f) / 0.4f) * Mathf.Clamp01(speed / 12f);
        float carve = Mathf.Abs(steer) * Mathf.Clamp01((speed - 7f) / 14f) * 0.3f;
        float deep = deepSnow * Mathf.Clamp01(speed / 9f) * 0.75f;
        float brake = braking * Mathf.Clamp01(speed / 9f) * 0.7f;
        return Mathf.Clamp01(Mathf.Max(drift, Mathf.Max(deep, brake)) + carve);
    }

    /// <summary>Sideways direction the snow flies: where the skis slide to, or the outside of the turn.</summary>
    public static Vector3 Sideways(Vector3 velocity, Vector3 skiDirection, Vector3 right, float steer)
    {
        Vector3 slip = velocity - skiDirection * Vector3.Dot(velocity, skiDirection);
        Vector3 outside = right * -steer;
        return slip * 0.6f + outside * 3.2f;
    }
}
