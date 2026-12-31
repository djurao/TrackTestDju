using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// WASD or arrow keys: W push and tuck, S brake, A and D turn. R goes back to the start.
/// </summary>
[DisallowMultipleComponent]
public class SkierController : MonoBehaviour
{
    [Header("Scene")]
    [Tooltip("Tells the skier where deep snow is. The same border the snow shader shows.")]
    public SnowCorridor snow;
    [Tooltip("Upper body, lowered in a tuck.")]
    public Transform body;
    [Tooltip("Ski with boot. Each one follows the snow on its own.")]
    public Transform leftSki;
    public Transform rightSki;
    [Tooltip("Leg, stretched from boot to hip.")]
    public Transform leftLeg;
    public Transform rightLeg;

    public SkierSettings settings = new SkierSettings();

    [Header("Now (read only)")]
    public float speedKmh;
    [Range(0f, 1f)]
    public float deepSnow;

    const float MaxStep = 0.02f;
    const float RayHeight = 30f;

    // Things to crash into use the built-in Ignore Raycast layer, so rays looking for snow never hit them.
    const int ObstacleLayers = 1 << 2;
    const float SkierRadius = 0.45f;

    // Measures of the skier model, in metres.
    const float Stance = 0.17f;
    const float SkiHalfWidth = 0.05f;
    const float BootTop = 0.30f;
    const float LegLength = 0.60f;
    const float HipWidth = 0.09f;

    SkierMotion motion;
    Vector3 startPosition;
    float startHeading;
    Vector3 smoothNormal = Vector3.up;
    float crouch;
    float lean;
    Vector3 bodyRest;
    float leftHeight, rightHeight;

    public Vector3 Velocity
    {
        get { return motion != null ? motion.velocity : Vector3.zero; }
    }

    public Vector3 SkiDirection
    {
        get { return motion != null ? motion.Forward : transform.forward; }
    }

    /// <summary>Raised when the skier goes back to the start.</summary>
    public event System.Action Restarted;

    /// <summary>0 = skis carve cleanly, 1 = sliding fully sideways.</summary>
    public float Slide
    {
        get { return motion != null && motion.grounded ? motion.slide : 0f; }
    }

    /// <summary>-1 turning left .. 1 turning right.</summary>
    public float Steer
    {
        get { return motion != null ? motion.steer : 0f; }
    }

    public bool Grounded
    {
        get { return motion != null && motion.grounded; }
    }

    /// <summary>0..1, how hard the skier brakes.</summary>
    public float Braking { get; private set; }

    void Start()
    {
        motion = new SkierMotion(FindSnow, FindObstacle);
        startPosition = transform.position;
        startHeading = transform.eulerAngles.y;
        if (body != null) bodyRest = body.localPosition;
        Restart();
    }

    public void Restart()
    {
        motion.Place(startPosition, startHeading);
        smoothNormal = motion.normal;
        crouch = lean = leftHeight = rightHeight = 0f;
        Pose(1f);
        if (Restarted != null)
            Restarted();
    }

    /// <summary>For brushing against something, such as a flag.</summary>
    /// <param name="part">0..1 of the current speed.</param>
    public void LoseSpeed(float part)
    {
        motion.velocity *= 1f - Mathf.Clamp01(part);
    }

    void Update()
    {
        float steer = 0f, tuck = 0f, brake = 0f;
        Keyboard keys = Keyboard.current;
        if (keys != null)
        {
            if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) steer -= 1f;
            if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) steer += 1f;
            if (keys.wKey.isPressed || keys.upArrowKey.isPressed) tuck = 1f;
            if (keys.sKey.isPressed || keys.downArrowKey.isPressed) brake = 1f;
            if (keys.rKey.wasPressedThisFrame)
            {
                Restart();
                return;
            }
        }
        if (brake > 0f) tuck = 0f;
        Braking = brake;

        float time = Mathf.Min(Time.deltaTime, 0.1f);
        int steps = Mathf.Max(1, Mathf.CeilToInt(time / MaxStep));
        for (int i = 0; i < steps; i++)
            motion.Step(time / steps, steer, tuck, brake, settings);

        speedKmh = motion.Speed * 3.6f;
        deepSnow = motion.deepSnow;
        crouch = Mathf.Lerp(crouch, tuck > 0f ? 1f : brake * 0.55f, 1f - Mathf.Exp(-6f * time));
        Pose(1f - Mathf.Exp(-12f * time));
    }

    void Pose(float blend)
    {
        smoothNormal = Vector3.Slerp(smoothNormal, motion.normal, blend).normalized;
        float angle = motion.heading * Mathf.Deg2Rad;
        Vector3 flat = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
        Vector3 forward = Vector3.ProjectOnPlane(flat, smoothNormal).normalized;

        // Lean into the turn: more with speed.
        float targetLean = -motion.steer * Mathf.Clamp01(motion.Speed / 16f) * 38f;
        lean = Mathf.Lerp(lean, targetLean, blend);

        transform.position = motion.position;
        transform.rotation = Quaternion.LookRotation(forward, smoothNormal);

        // The body swings over the skis like a pendulum; the upper body stays more upright.
        Quaternion tilt = Quaternion.Euler(0f, 0f, lean);
        if (body != null)
        {
            body.localPosition = tilt * (bodyRest + new Vector3(0f, -0.29f * crouch, -0.10f * crouch));
            body.localRotation = tilt * Quaternion.Euler(48f * crouch, 0f, -lean * 0.45f);
        }

        PoseSki(leftSki, leftLeg, -1f, ref leftHeight, blend);
        PoseSki(rightSki, rightLeg, 1f, ref rightHeight, blend);
    }

    void PoseSki(Transform ski, Transform leg, float side, ref float height, float blend)
    {
        if (ski == null)
            return;

        // The inside ski moves ahead a little in a turn, like in real skiing.
        float ahead = side * lean / 38f * 0.12f;
        float x = side * Stance;

        // Highest snow under tip, boot and tail, measured from the skier's own plane.
        float wanted = 0f;
        if (motion.grounded)
        {
            wanted = -0.3f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 local = new Vector3(x, 0f, ahead + (i == 0 ? 0.95f : i == 1 ? 0.05f : -0.75f));
                SnowContact below = FindSnow(transform.TransformPoint(local));
                if (below.found)
                    wanted = Mathf.Max(wanted, transform.InverseTransformPoint(below.point).y);
            }
        }
        // Rise at once so the ski never dips in, settle back softly.
        height = wanted > height ? wanted : Mathf.Lerp(height, wanted, blend);

        // Tilted on its edge, the ski rests on that edge.
        float edge = lean * 0.9f;
        float edgeLift = Mathf.Abs(Mathf.Sin(edge * Mathf.Deg2Rad)) * SkiHalfWidth;
        ski.localPosition = new Vector3(x, height + edgeLift + 0.01f, ahead);
        ski.localRotation = Quaternion.Euler(0f, 0f, edge);

        if (leg == null || body == null)
            return;
        Vector3 boot = ski.localPosition + ski.localRotation * new Vector3(0f, BootTop, 0.03f);
        Vector3 hip = body.localPosition + body.localRotation * new Vector3(side * HipWidth, 0f, 0f);
        Vector3 along = hip - boot;
        leg.localPosition = boot;
        // The leg model stands along its own Y axis with the knee towards Z.
        leg.localRotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, along.normalized), along);
        leg.localScale = new Vector3(1f, along.magnitude / LegLength, 1f);
    }

    Obstacle FindObstacle(Vector3 from, Vector3 to)
    {
        Obstacle obstacle = new Obstacle();
        Vector3 move = to - from;
        RaycastHit hit;
        if (Physics.Raycast(from + Vector3.up * 0.7f, move.normalized, out hit, move.magnitude + SkierRadius, ObstacleLayers, QueryTriggerInteraction.Ignore))
        {
            obstacle.found = true;
            obstacle.normal = hit.normal;
        }
        return obstacle;
    }

    SnowContact FindSnow(Vector3 at)
    {
        SnowContact contact = new SnowContact();
        RaycastHit hit;
        if (!Physics.Raycast(at + Vector3.up * RayHeight, Vector3.down, out hit, RayHeight * 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return contact;
        contact.found = true;
        contact.point = hit.point;
        contact.normal = hit.normal;
        contact.deepSnow = snow != null ? snow.GetDeepSnow(hit) : 0f;
        return contact;
    }
}
