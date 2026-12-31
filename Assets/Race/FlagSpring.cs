using UnityEngine;

/// <summary>A hinged gate pole: knocked over by the skier, then springs back up.</summary>
public class FlagSpring
{
    public const float MaxTilt = 1.45f; // radians, almost flat on the snow

    public Vector2 tilt;      // lean along world X and Z, in radians
    public Vector2 velocity;
    float ready;

    public bool Resting
    {
        get { return tilt.x * tilt.x + tilt.y * tilt.y < 0.00001f && velocity.x * velocity.x + velocity.y * velocity.y < 0.0001f; }
    }

    /// <summary>
    /// True if a skier moving between two points touches the flag. Points are relative to the flag's foot,
    /// x along the panel and y (world up removed) through it.
    /// </summary>
    public static bool Touches(Vector2 from, Vector2 to, float halfPanel, float skierRadius)
    {
        float reach = halfPanel + skierRadius;
        if (from.y * to.y <= 0f && from.y != to.y)
        {
            float x = from.x + (to.x - from.x) * (from.y / (from.y - to.y));
            return Mathf.Abs(x) < reach;
        }
        return Mathf.Abs(to.y) < skierRadius * 0.5f && Mathf.Abs(to.x) < reach;
    }

    /// <returns>True if this is a new hit, not the same one continuing.</returns>
    public bool Hit(Vector2 skierVelocity)
    {
        if (ready > 0f)
            return false;
        float speed = Mathf.Sqrt(skierVelocity.x * skierVelocity.x + skierVelocity.y * skierVelocity.y);
        if (speed < 0.5f)
            return false;
        velocity = velocity + skierVelocity * (Mathf.Clamp(speed * 0.9f, 2f, 13f) / speed);
        ready = 0.35f;
        return true;
    }

    public void Step(float dt, float stiffness, float damping)
    {
        ready -= dt;
        // Small steps keep the spring stable at low frame rates.
        int steps = Mathf.Max(1, Mathf.CeilToInt(dt / 0.008f));
        float h = dt / steps;
        for (int i = 0; i < steps; i++)
        {
            velocity = velocity + (tilt * -stiffness + velocity * -damping) * h;
            tilt = tilt + velocity * h;
            float size = Mathf.Sqrt(tilt.x * tilt.x + tilt.y * tilt.y);
            if (size > MaxTilt)
            {
                tilt = tilt * (MaxTilt / size);
                velocity = velocity * -0.2f;
            }
        }
    }
}
