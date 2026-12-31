using UnityEngine;

/// <summary>Follows the skier from behind and widens the view with speed.</summary>
[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public class SkierCamera : MonoBehaviour
{
    public SkierController skier;

    [Range(2f, 15f)] public float distance = 5.5f;
    [Range(0.5f, 8f)] public float height = 2.3f;
    [Range(0f, 20f)]
    [Tooltip("How far ahead of the skier the camera looks, in metres.")]
    public float lookAhead = 7f;
    [Range(1f, 20f)]
    [Tooltip("Higher follows turns more tightly.")]
    public float turnFollow = 4f;
    [Range(0f, 30f)]
    [Tooltip("Extra field of view at full speed.")]
    public float speedFov = 14f;

    Camera view;
    float baseFov;
    Vector3 direction;

    void Start()
    {
        view = GetComponent<Camera>();
        baseFov = view.fieldOfView;
    }

    void LateUpdate()
    {
        if (skier == null)
            return;

        // Mostly look where the skier is going, a little where the skis point.
        Vector3 velocity = skier.Velocity;
        Vector3 wanted = velocity.magnitude > 2f ? velocity.normalized * 0.7f + skier.SkiDirection * 0.3f : skier.SkiDirection;
        bool jumped = (transform.position - skier.transform.position).magnitude > distance * 4f;
        direction = direction == Vector3.zero || jumped
            ? wanted.normalized
            : Vector3.Slerp(direction, wanted.normalized, 1f - Mathf.Exp(-turnFollow * Time.deltaTime));

        Vector3 target = skier.transform.position;
        Vector3 position = target - direction * distance + Vector3.up * height;

        // Never go under the snow.
        RaycastHit hit;
        if (Physics.Raycast(position + Vector3.up * 30f, Vector3.down, out hit, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            position.y = Mathf.Max(position.y, hit.point.y + 0.8f);

        transform.position = position;
        transform.rotation = Quaternion.LookRotation(target + direction * lookAhead + Vector3.up * 0.6f - position, Vector3.up);
        view.fieldOfView = Mathf.Lerp(view.fieldOfView, baseFov + speedFov * Mathf.Clamp01(velocity.magnitude / 28f), 1f - Mathf.Exp(-3f * Time.deltaTime));
    }
}
