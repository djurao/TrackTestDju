using System.Collections.Generic;
using UnityEngine;

/// <summary>Makes all gate flags below this object bend when the skier hits them.</summary>
[DefaultExecutionOrder(40)]
[DisallowMultipleComponent]
public class BendingFlags : MonoBehaviour
{
    public SkierController skier;

    [Tooltip("How hard the flags spring back.")]
    public float stiffness = 48f;
    [Tooltip("Higher stops the wobble sooner.")]
    public float damping = 4.5f;
    [Range(0f, 0.3f)]
    [Tooltip("Speed lost when hitting a flag.")]
    public float speedLoss = 0.05f;

    const float HalfPanel = 0.4f;
    const float SkierRadius = 0.4f;

    class Flag
    {
        public Transform transform;
        public Quaternion rest;
        public Vector3 foot;
        public Vector3 along;
        public Vector3 through;
        public readonly FlagSpring spring = new FlagSpring();
    }

    readonly List<Flag> flags = new List<Flag>();
    Vector3 previous;

    void Start()
    {
        foreach (RaceGate gate in GetComponentsInChildren<RaceGate>())
        {
            Add(gate.leftFlag);
            Add(gate.rightFlag);
        }
        previous = skier.transform.position;
    }

    void Add(Transform pole)
    {
        if (pole == null)
            return;
        Flag flag = new Flag();
        flag.transform = pole;
        flag.rest = pole.rotation;
        flag.foot = pole.position;
        flag.along = pole.right;
        flag.through = pole.forward;
        flags.Add(flag);
    }

    void LateUpdate()
    {
        Vector3 now = skier.transform.position;
        Vector3 before = previous;
        previous = now;
        bool jumped = (now - before).sqrMagnitude > 100f; // restarted

        foreach (Flag flag in flags)
        {
            Vector3 offset = now - flag.foot;
            if (!jumped && offset.sqrMagnitude < 36f)
            {
                Vector3 old = before - flag.foot;
                Vector2 from = new Vector2(Vector3.Dot(old, flag.along), Vector3.Dot(old, flag.through));
                Vector2 to = new Vector2(Vector3.Dot(offset, flag.along), Vector3.Dot(offset, flag.through));
                Vector3 velocity = skier.Velocity;
                if (FlagSpring.Touches(from, to, HalfPanel, SkierRadius) && flag.spring.Hit(new Vector2(velocity.x, velocity.z)))
                    skier.LoseSpeed(speedLoss);
            }
            if (flag.spring.Resting)
                continue;

            flag.spring.Step(Mathf.Min(Time.deltaTime, 0.1f), stiffness, damping);
            Vector2 tilt = flag.spring.tilt;
            Vector3 lean = new Vector3(tilt.x, 0f, tilt.y);
            flag.transform.rotation = flag.spring.Resting
                ? flag.rest
                : Quaternion.AngleAxis(lean.magnitude * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, lean.normalized)) * flag.rest;
        }
    }
}
