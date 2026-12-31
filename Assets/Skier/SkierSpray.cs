using UnityEngine;

/// <summary>
/// Snow thrown up by the skis: fans out when drifting or braking, light when carving,
/// a plume in deep snow. Builds its two particle systems by itself.
/// </summary>
[RequireComponent(typeof(SkierController))]
[DisallowMultipleComponent]
public class SkierSpray : MonoBehaviour
{
    public Material material;

    [Range(0f, 3f)]
    [Tooltip("Overall amount of snow.")]
    public float amount = 1f;
    [Range(0.2f, 3f)]
    [Tooltip("How far and high the snow flies.")]
    public float power = 1f;
    [Range(0f, 400f)]
    [Tooltip("Snow clumps per second at full drift.")]
    public float clumps = 230f;
    [Range(0f, 120f)]
    [Tooltip("Powder clouds per second at full drift. Lower this first on slow phones.")]
    public float powder = 58f;

    SkierController skier;
    ParticleSystem clumpSystem;
    ParticleSystem powderSystem;
    float clumpsDue;
    float powderDue;
    float smoothAmount;
    Vector3 lastPosition;

    void Start()
    {
        skier = GetComponent<SkierController>();
        clumpSystem = Create("Snow Clumps", 420, 0.9f, 0.6f, 1f);
        powderSystem = Create("Snow Powder", 130, 0.18f, 2.6f, 0.62f);
        lastPosition = transform.position;
    }

    ParticleSystem Create(string label, int maximum, float gravity, float growth, float opacity)
    {
        GameObject child = new GameObject(label);
        child.transform.SetParent(transform, false);
        ParticleSystem system = child.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = system.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maximum;
        main.gravityModifier = gravity;

        // Particles are only added by Emit below.
        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = false;
        ParticleSystem.ShapeModule shape = system.shape;
        shape.enabled = false;

        // Air slows the snow down.
        ParticleSystem.LimitVelocityOverLifetimeModule air = system.limitVelocityOverLifetime;
        air.enabled = true;
        air.limit = 100f;
        air.drag = gravity > 0.5f ? 0.5f : 1.1f;
        air.multiplyDragByParticleSize = false;
        air.multiplyDragByParticleVelocity = false;

        ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, Mathf.Min(1f, 1f / growth), 1f, Mathf.Min(1f, growth)));

        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(opacity, 0.08f), new GradientAlphaKey(opacity * 0.7f, 0.5f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
        color.enabled = true;
        color.color = fade;

        ParticleSystemRenderer particles = child.GetComponent<ParticleSystemRenderer>();
        particles.sharedMaterial = material;
        particles.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        particles.receiveShadows = false;
        particles.maxParticleSize = 0.6f;
        return system;
    }

    void LateUpdate()
    {
        // Back at the start: no trail of snow across the whole mountain.
        if ((transform.position - lastPosition).sqrMagnitude > 100f)
        {
            clumpSystem.Clear();
            powderSystem.Clear();
            smoothAmount = 0f;
        }
        lastPosition = transform.position;

        float time = Mathf.Min(Time.deltaTime, 0.05f);
        Vector3 velocity = skier.Velocity;
        float wanted = skier.Grounded
            ? SkierSprayMath.Amount(velocity.magnitude, skier.Slide, skier.Steer, skier.deepSnow, skier.Braking)
            : 0f;
        smoothAmount = Mathf.Lerp(smoothAmount, wanted, 1f - Mathf.Exp((wanted > smoothAmount ? -18f : -7f) * time));
        if (smoothAmount < 0.02f)
            return;

        clumpsDue += clumps * amount * smoothAmount * time;
        powderDue += powder * amount * smoothAmount * time;
        while (clumpsDue >= 1f)
        {
            clumpsDue -= 1f;
            Throw(clumpSystem, velocity, Random.Range(0.5f, 1f), Random.Range(0.04f, 0.15f), 1f);
        }
        while (powderDue >= 1f)
        {
            powderDue -= 1f;
            Throw(powderSystem, velocity, Random.Range(0.6f, 1.1f), Random.Range(0.9f, 1.9f) * (0.6f + 0.4f * smoothAmount), 0.8f);
        }
    }

    void Throw(ParticleSystem system, Vector3 velocity, float life, float size, float strength)
    {
        Vector3 forward = skier.SkiDirection;
        Vector3 up = transform.up;
        Vector3 right = transform.right;

        // The outside ski carries the weight, so most snow comes from there.
        bool outsideIsLeft = skier.Steer > 0f;
        bool useLeft = Random.value < 0.75f ? outsideIsLeft : !outsideIsLeft;
        if (Mathf.Abs(skier.Steer) < 0.15f)
            useLeft = Random.value < 0.5f;
        Transform ski = useLeft ? skier.leftSki : skier.rightSki;
        Vector3 origin = ski != null ? ski.position : transform.position;

        Vector3 sideways = SkierSprayMath.Sideways(velocity, forward, right, skier.Steer);
        // Straight ahead in deep snow or braking: to both sides.
        sideways += right * ((useLeft ? -1f : 1f) * (skier.deepSnow + skier.Braking) * Random.Range(0.4f, 1.6f));

        float push = power * strength * (0.5f + 0.7f * smoothAmount);
        ParticleSystem.EmitParams particle = new ParticleSystem.EmitParams();
        particle.position = origin + forward * Random.Range(-0.75f, 0.55f) + up * 0.04f;
        particle.velocity = velocity * Random.Range(0.5f, 0.88f)
            + sideways * (push * Random.Range(0.5f, 1.25f))
            + up * (push * Random.Range(1f, 4.8f))
            + Random.insideUnitSphere * 0.9f;
        particle.startLifetime = life;
        particle.startSize = size;
        particle.rotation = Random.Range(0f, 360f);
        particle.startColor = Color.white;
        system.Emit(particle, 1);
    }
}
