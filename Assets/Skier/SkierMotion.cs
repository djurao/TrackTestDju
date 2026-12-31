using System;
using UnityEngine;

/// <summary>What the skier feels under the skis at one point.</summary>
public struct SnowContact
{
    public bool found;
    public Vector3 point;
    public Vector3 normal;
    public float deepSnow; // 0 = race snow, 1 = deep snow
}

/// <summary>Something solid in the way, such as a safety net or a tree.</summary>
public struct Obstacle
{
    public bool found;
    public Vector3 normal; // points back at the skier
}

/// <summary>Everything that decides how the skiing feels. Shown on the SkierController component.</summary>
[Serializable]
public class SkierSettings
{
    [Header("Speed")]
    [Tooltip("Pull of the mountain. Real gravity is 9.81.")]
    public float gravity = 9.81f;
    [Tooltip("Push with the poles when slow (W), in m/s2.")]
    public float push = 3.5f;
    [Tooltip("Speed up to which pushing helps, in m/s.")]
    public float pushMaxSpeed = 8f;
    [Tooltip("Glide friction on race snow. Higher is slower.")]
    public float raceFriction = 0.04f;
    [Tooltip("Air drag standing up. Higher lowers the top speed.")]
    public float airDrag = 0.0062f;
    [Tooltip("Air drag in a tuck (W).")]
    public float tuckAirDrag = 0.0040f;
    [Tooltip("Braking strength (S), in m/s2.")]
    public float brake = 9f;

    [Header("Deep Snow")]
    [Tooltip("How strongly deep snow holds you back. Higher is slower.")]
    public float deepSnowDrag = 0.7f;
    [Range(0f, 1f)]
    [Tooltip("How well the skis turn in deep snow compared to race snow.")]
    public float deepSnowSteering = 0.6f;

    [Header("Turning")]
    [Tooltip("Turn rate when slow, in degrees per second.")]
    public float turnSlow = 110f;
    [Tooltip("Turn rate at 25 m/s, in degrees per second.")]
    public float turnFast = 62f;
    [Tooltip("How fast the skis react to the keys.")]
    public float turnResponse = 6f;
    [Tooltip("Edge grip in m/s2. Lower makes the skis slide more.")]
    public float grip = 17f;
    [Tooltip("Speed lost while the skis slide sideways, in m/s2.")]
    public float slideFriction = 7f;

    [Header("Crashing")]
    [Range(0f, 1f)]
    [Tooltip("How much nets and trees throw you back.")]
    public float bounce = 0.25f;
    [Range(0f, 1f)]
    [Tooltip("Speed lost when you hit something head on.")]
    public float crashLoss = 0.7f;
}

/// <summary>Moves a skier over snow. Knows nothing about keys, models or colliders.</summary>
public class SkierMotion
{
    const float SnapDistance = 0.35f;

    public Vector3 position;
    public Vector3 velocity;
    public Vector3 normal = new Vector3(0f, 1f, 0f);
    public float heading;      // degrees, 0 = +Z, 90 = +X
    public float steer;        // smoothed, -1..1
    public float slide;        // 0 = clean carve, 1 = fully sideways
    public float deepSnow;     // smoothed, 0..1
    public bool grounded;

    readonly Func<Vector3, SnowContact> findSnow;
    readonly Func<Vector3, Vector3, Obstacle> findObstacle;

    /// <param name="findSnow">Snow below a point.</param>
    /// <param name="findObstacle">First solid thing between two points. May be null.</param>
    public SkierMotion(Func<Vector3, SnowContact> findSnow, Func<Vector3, Vector3, Obstacle> findObstacle = null)
    {
        this.findSnow = findSnow;
        this.findObstacle = findObstacle;
    }

    public float Speed
    {
        get { return velocity.magnitude; }
    }

    /// <summary>Direction of the skis along the snow.</summary>
    public Vector3 Forward
    {
        get
        {
            float angle = heading * Mathf.Deg2Rad;
            Vector3 flat = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            return (flat - normal * Vector3.Dot(flat, normal)).normalized;
        }
    }

    public void Place(Vector3 at, float headingDegrees)
    {
        SnowContact snow = findSnow(at);
        position = snow.found ? snow.point : at;
        normal = snow.found ? snow.normal : new Vector3(0f, 1f, 0f);
        velocity = Vector3.zero;
        heading = headingDegrees;
        steer = slide = 0f;
        deepSnow = snow.deepSnow;
        grounded = snow.found;
    }

    /// <param name="steerInput">-1 left .. 1 right</param>
    /// <param name="tuck">0..1: push off and tuck</param>
    /// <param name="brake">0..1</param>
    public void Step(float dt, float steerInput, float tuck, float brake, SkierSettings s)
    {
        steer = Mathf.Lerp(steer, steerInput, 1f - Mathf.Exp(-s.turnResponse * dt));
        float turnRate = Mathf.Lerp(s.turnSlow, s.turnFast, Speed / 25f) * Mathf.Lerp(1f, s.deepSnowSteering, deepSnow);
        heading += steer * turnRate * (grounded ? 1f : 0.35f) * dt;

        if (grounded)
            Ski(dt, tuck, brake, s);
        else
            velocity.y -= s.gravity * dt;

        HitObstacles(dt, s);

        Vector3 next = position + velocity * dt;
        SnowContact snow = findSnow(next);
        if (!snow.found)
        {
            // Edge of the skiable area: stop instead of falling off the world.
            velocity = Vector3.zero;
            return;
        }

        float above = next.y - snow.point.y;
        bool wasGrounded = grounded;
        grounded = above <= (wasGrounded ? SnapDistance : 0f);
        if (grounded)
        {
            next.y = snow.point.y;
            float speed = Speed;
            float into = Vector3.Dot(velocity, snow.normal);
            Vector3 along = velocity - snow.normal * into;
            // Following the ground keeps the speed; only a hard landing costs some.
            velocity = along.sqrMagnitude > 0.0001f ? along.normalized * (wasGrounded ? speed : along.magnitude) : Vector3.zero;
            normal = snow.normal;
        }
        position = next;
        deepSnow = Mathf.Lerp(deepSnow, grounded ? snow.deepSnow : 0f, 1f - Mathf.Exp(-10f * dt));
    }

    void HitObstacles(float dt, SkierSettings s)
    {
        if (findObstacle == null || Speed < 0.05f)
            return;
        // Twice, so a corner between two nets holds as well.
        for (int i = 0; i < 2; i++)
        {
            Obstacle hit = findObstacle(position, position + velocity * dt);
            if (!hit.found)
                return;
            Vector3 away = hit.normal;
            away.y = 0f;
            away = away.normalized;
            float into = -Vector3.Dot(velocity, away);
            if (into <= 0f)
                return;
            float headOn = into / Mathf.Max(Speed, 0.01f);
            velocity = (velocity + away * (into * (1f + s.bounce))) * (1f - s.crashLoss * headOn);
        }
    }

    void Ski(float dt, float tuck, float brake, SkierSettings s)
    {
        Vector3 forward = Forward;
        float speed = Speed;

        // Edges turn the direction of travel towards the skis, as far as the grip allows.
        slide = 0f;
        if (speed > 0.3f)
        {
            Vector3 direction = velocity * (1f / speed);
            float cos = Mathf.Clamp(Vector3.Dot(direction, forward), -1f, 1f);
            float angle = Mathf.Acos(cos);
            slide = Mathf.Sin(angle);
            float reach = s.grip * Mathf.Lerp(1f, 0.7f, deepSnow) * dt / speed;
            Vector3 sideways = forward - direction * cos;
            if (angle <= reach || sideways.sqrMagnitude < 0.000001f)
                direction = forward;
            else
                direction = (direction * Mathf.Cos(reach) + sideways.normalized * Mathf.Sin(reach)).normalized;
            speed = Mathf.Max(0f, speed - s.slideFriction * slide * dt);
            velocity = direction * speed;
        }
        else
        {
            velocity = forward * speed;
        }

        // Skis only glide forwards; the edges hold against sliding down sideways.
        float slope = -s.gravity * forward.y;
        float acceleration = slope;
        if (speed < s.pushMaxSpeed)
            acceleration += s.push * tuck;

        float resistance = s.raceFriction * s.gravity * normal.y;
        resistance += Mathf.Lerp(s.airDrag, s.tuckAirDrag, tuck) * speed * speed;
        resistance += s.deepSnowDrag * deepSnow * speed;
        resistance += s.brake * brake;

        float newSpeed = speed + acceleration * dt;
        newSpeed = Mathf.Max(0f, newSpeed - resistance * dt);
        velocity = speed > 0.3f ? velocity * (newSpeed / speed) : forward * newSpeed;
    }
}
