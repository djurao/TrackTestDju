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
    [Tooltip("Skis and legs.")]
    public Transform legs;

    public SkierSettings settings = new SkierSettings();

    [Header("Now (read only)")]
    public float speedKmh;
    [Range(0f, 1f)]
    public float deepSnow;

    const float MaxStep = 0.02f;
    const float RayHeight = 30f;

    SkierMotion motion;
    Vector3 startPosition;
    float startHeading;
    Vector3 smoothNormal = Vector3.up;
    float crouch;
    float lean;
    Vector3 bodyRest;
    Vector3 legsScale = Vector3.one;

    public Vector3 Velocity
    {
        get { return motion != null ? motion.velocity : Vector3.zero; }
    }

    public Vector3 SkiDirection
    {
        get { return motion != null ? motion.Forward : transform.forward; }
    }

    void Start()
    {
        motion = new SkierMotion(FindSnow);
        startPosition = transform.position;
        startHeading = transform.eulerAngles.y;
        if (body != null) bodyRest = body.localPosition;
        if (legs != null) legsScale = legs.localScale;
        Restart();
    }

    public void Restart()
    {
        motion.Place(startPosition, startHeading);
        smoothNormal = motion.normal;
        crouch = lean = 0f;
        Pose(1f);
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

        // Skis sink a little in deep snow.
        transform.position = motion.position - smoothNormal * (0.12f * motion.deepSnow);
        transform.rotation = Quaternion.LookRotation(forward, smoothNormal) * Quaternion.Euler(0f, 0f, lean);

        if (legs != null)
            legs.localScale = new Vector3(legsScale.x, legsScale.y * (1f - 0.32f * crouch), legsScale.z);
        if (body != null)
        {
            body.localPosition = bodyRest + new Vector3(0f, -0.29f * crouch, -0.10f * crouch);
            // The upper body stays more upright than the legs.
            body.localRotation = Quaternion.Euler(48f * crouch, 0f, -lean * 0.45f);
        }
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
