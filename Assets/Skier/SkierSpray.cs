using UnityEngine;

/// <summary>
/// Snow thrown up by the skis, in three layers: a fast sheet of fine grains, torn wisps that
/// curl away from it, and a light mist that hangs behind. Builds its particle systems by itself.
/// </summary>
[RequireComponent(typeof(SkierController))]
[DisallowMultipleComponent]
public class SkierSpray : MonoBehaviour
{
    public Material material;

    [Range(0f, 3f)]
    [Tooltip("Overall amount of snow. Lower this first on slow phones.")]
    public float amount = 1f;
    [Range(0.2f, 3f)]
    [Tooltip("How far and high the snow flies.")]
    public float power = 1f;

    [Header("Particles per second at full drift")]
    [Range(0f, 1500f)] public float grains = 850f;
    [Range(0f, 300f)] public float wisps = 120f;
    [Range(0f, 60f)] public float mist = 20f;

    // Frames of the 2 x 2 texture: three wisps, then the grain.
    const float WispFrames = 0.749f;
    const float GrainFrame = 0.8f;

    SkierController skier;
    ParticleSystem grainSystem, wispSystem, mistSystem;
    float grainsDue, wispsDue, mistDue;
    float smoothAmount;
    Vector3 lastPosition, lastLeft, lastRight;

    void Start()
    {
        skier = GetComponent<SkierController>();

        grainSystem = Create("Snow Grains", 1100, 1f, 0.35f, 1f, 1f, 1f);
        ParticleSystemRenderer streaks = grainSystem.GetComponent<ParticleSystemRenderer>();
        streaks.renderMode = ParticleSystemRenderMode.Stretch;
        streaks.velocityScale = 0.004f;
        streaks.lengthScale = 1f;
        SetFrames(grainSystem, GrainFrame, GrainFrame);

        wispSystem = Create("Snow Wisps", 220, 0.42f, 1.9f, 0.3f, 1f, 0.8f);
        SetFrames(wispSystem, 0f, WispFrames);

        mistSystem = Create("Snow Mist", 60, 0.03f, 2.4f, 0.4f, 1f, 0.2f);
        SetFrames(mistSystem, 0f, WispFrames);
        ParticleSystem.NoiseModule swirl = mistSystem.noise;
        swirl.enabled = true;
        swirl.strength = 0.5f;
        swirl.frequency = 0.35f;
        swirl.quality = ParticleSystemNoiseQuality.Low;

        Remember();
    }

    ParticleSystem Create(string label, int maximum, float gravity, float drag, float sizeAtBirth, float sizeAtEnd, float opacity)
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

        // Air slows light snow much more than grains.
        ParticleSystem.LimitVelocityOverLifetimeModule air = system.limitVelocityOverLifetime;
        air.enabled = true;
        air.limit = 100f;
        air.drag = drag;
        air.multiplyDragByParticleSize = false;
        air.multiplyDragByParticleVelocity = false;

        // Opens quickly, then spreads slowly.
        AnimationCurve open = new AnimationCurve(new Keyframe(0f, sizeAtBirth), new Keyframe(0.35f, Mathf.Lerp(sizeAtBirth, sizeAtEnd, 0.62f)), new Keyframe(1f, sizeAtEnd));
        ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, open);

        Gradient fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(opacity * 0.4f, 0f), new GradientAlphaKey(opacity, 0.07f), new GradientAlphaKey(opacity * 0.6f, 0.45f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
        color.enabled = true;
        color.color = fade;

        ParticleSystemRenderer particles = child.GetComponent<ParticleSystemRenderer>();
        particles.sharedMaterial = material;
        particles.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        particles.receiveShadows = false;
        particles.maxParticleSize = 0.7f;
        particles.flip = new Vector3(0.5f, 0f, 0f);
        return system;
    }

    static void SetFrames(ParticleSystem system, float from, float to)
    {
        ParticleSystem.TextureSheetAnimationModule sheet = system.textureSheetAnimation;
        sheet.enabled = true;
        sheet.numTilesX = 2;
        sheet.numTilesY = 2;
        sheet.animation = ParticleSystemAnimationType.WholeSheet;
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
        sheet.startFrame = new ParticleSystem.MinMaxCurve(from, to);
    }

    void Remember()
    {
        lastPosition = transform.position;
        lastLeft = skier.leftSki != null ? skier.leftSki.position : lastPosition;
        lastRight = skier.rightSki != null ? skier.rightSki.position : lastPosition;
    }

    void LateUpdate()
    {
        // Back at the start: no trail of snow across the whole mountain.
        if ((transform.position - lastPosition).sqrMagnitude > 100f)
        {
            grainSystem.Clear();
            wispSystem.Clear();
            mistSystem.Clear();
            smoothAmount = 0f;
            Remember();
        }

        float time = Mathf.Min(Time.deltaTime, 0.05f);
        Vector3 velocity = skier.Velocity;
        float wanted = skier.Grounded
            ? SkierSprayMath.Amount(velocity.magnitude, skier.Slide, skier.Steer, skier.deepSnow, skier.Braking)
            : 0f;
        smoothAmount = Mathf.Lerp(smoothAmount, wanted, 1f - Mathf.Exp((wanted > smoothAmount ? -20f : -8f) * time));

        if (smoothAmount > 0.02f)
        {
            float rate = amount * smoothAmount * time;
            grainsDue += grains * rate;
            wispsDue += wisps * rate;
            mistDue += mist * rate;
            for (; grainsDue >= 1f; grainsDue -= 1f)
            {
                // Mostly fine grains with a few bigger crumbs.
                float size = Random.value < 0.06f ? Random.Range(0.05f, 0.10f) : Random.Range(0.012f, 0.038f);
                Throw(grainSystem, velocity, Random.Range(0.35f, 0.95f), size, 1.1f, 0.35f, 0.62f, 0.9f);
            }
            for (; wispsDue >= 1f; wispsDue -= 1f)
                Throw(wispSystem, velocity, Random.Range(0.4f, 0.85f), Random.Range(0.7f, 1.5f) * (0.55f + 0.45f * smoothAmount), 0.95f, 0.3f, 0.6f, 0.85f);
            for (; mistDue >= 1f; mistDue -= 1f)
                Throw(mistSystem, velocity, Random.Range(1f, 1.9f), Random.Range(1.8f, 3.4f), 0.6f, 0.6f, 0.4f, 0.7f);
        }
        Remember();
    }

    void Throw(ParticleSystem system, Vector3 velocity, float life, float size, float strength, float scatter, float carryLow, float carryHigh)
    {
        Vector3 forward = skier.SkiDirection;
        Vector3 up = transform.up;
        Vector3 right = transform.right;

        // The outside ski carries the weight, so most snow comes from there.
        bool outsideIsLeft = skier.Steer > 0f;
        bool useLeft = Random.value < 0.8f ? outsideIsLeft : !outsideIsLeft;
        if (Mathf.Abs(skier.Steer) < 0.15f)
            useLeft = Random.value < 0.5f;

        // Anywhere between last frame and now, so fast skiing leaves an even sheet without gaps.
        Transform ski = useLeft ? skier.leftSki : skier.rightSki;
        Vector3 now = ski != null ? ski.position : transform.position;
        Vector3 origin = Vector3.Lerp(useLeft ? lastLeft : lastRight, now, Random.value);

        Vector3 sideways = SkierSprayMath.Sideways(velocity, forward, right, skier.Steer);
        // Straight ahead in deep snow or braking: to both sides.
        sideways += right * ((useLeft ? -1f : 1f) * (skier.deepSnow + skier.Braking) * 2f);

        // More snow low in the fan than high.
        float rise = Random.value;
        rise *= Mathf.Lerp(rise, 1f, 0.4f);

        ParticleSystem.EmitParams particle = new ParticleSystem.EmitParams();
        particle.position = origin + forward * Random.Range(-0.8f, 0.5f) + up * 0.03f;
        particle.velocity = velocity * Random.Range(carryLow, carryHigh)
            + SkierSprayMath.Launch(sideways, up, velocity.magnitude, smoothAmount, power * strength * Random.Range(0.8f, 1.15f), rise)
            + Random.insideUnitSphere * scatter;
        particle.startLifetime = life;
        particle.startSize = size;
        // Light and shade are painted from above, so puffs only tip a little.
        particle.rotation = Random.Range(-25f, 25f);
        // Some snow is lit, some is in the shade of the rest.
        particle.startColor = Color.Lerp(new Color(0.70f, 0.79f, 0.91f, 1f), Color.white, Random.value * 1.4f);
        system.Emit(particle, 1);
    }
}
