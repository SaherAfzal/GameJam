using UnityEditor;
using UnityEngine;

/// <summary>Builds one chunky toy kart (ball + model + effects) and simple particle systems. Editor only.</summary>
public static class KartFactory
{
    static GameObject Piece(Transform p, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material m, Vector3? euler = null)
    {
        var go = GameObject.CreatePrimitive(type);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name; go.transform.SetParent(p, false);
        go.transform.localPosition = pos; go.transform.localScale = scale;
        go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    public static KartController Make(Transform parent, string name, string bodyColor, bool player, Transform slot)
    {
        var root = new GameObject(name).transform; root.SetParent(parent, false);
        Material bodyM = KartWorldBuilder.Mat(bodyColor), dark = KartWorldBuilder.Mat("Dark"), cream = KartWorldBuilder.Mat("Cream");
        Material plum = KartWorldBuilder.Mat("Plum");

        // Physics ball
        var ball = new GameObject("Sphere");
        ball.transform.SetParent(root, false); ball.transform.position = slot.position + Vector3.up * 0.2f;
        ball.AddComponent<SphereCollider>().radius = 0.6f;
        var rb = ball.AddComponent<Rigidbody>();
        rb.mass = 1f; rb.linearDamping = 0.15f; rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        // Model (pivot on the ground)
        var model = new GameObject("Model").transform;
        model.SetParent(root, false); model.SetPositionAndRotation(slot.position - Vector3.up * 0.5f, slot.rotation);
        Piece(model, PrimitiveType.Cube, "Body", new Vector3(0f, 0.45f, 0f), new Vector3(1.3f, 0.35f, 2.0f), bodyM);
        Piece(model, PrimitiveType.Cube, "Nose", new Vector3(0f, 0.42f, 1.15f), new Vector3(1.0f, 0.28f, 0.5f), bodyM);
        Piece(model, PrimitiveType.Cube, "Bumper", new Vector3(0f, 0.3f, 1.42f), new Vector3(1.45f, 0.16f, 0.2f), dark);
        Piece(model, PrimitiveType.Cube, "Stripe", new Vector3(0f, 0.63f, 0.3f), new Vector3(0.25f, 0.02f, 1.6f), cream);
        Piece(model, PrimitiveType.Cube, "SeatBack", new Vector3(0f, 0.85f, -0.5f), new Vector3(0.75f, 0.55f, 0.15f), plum);
        Piece(model, PrimitiveType.Cube, "Wing", new Vector3(0f, 0.95f, -0.95f), new Vector3(1.3f, 0.08f, 0.35f), bodyM);
        foreach (float x in new[] { -0.75f, 0.75f })
        {
            Piece(model, PrimitiveType.Cylinder, "WheelF", new Vector3(x, 0.3f, 0.75f), new Vector3(0.55f, 0.13f, 0.55f), dark, new Vector3(0f, 0f, 90f));
            Piece(model, PrimitiveType.Cylinder, "WheelB", new Vector3(x, 0.35f, -0.7f), new Vector3(0.68f, 0.16f, 0.68f), dark, new Vector3(0f, 0f, 90f));
            Piece(model, PrimitiveType.Cylinder, "Exhaust", new Vector3(x * 0.4f, 0.5f, -1.1f), new Vector3(0.14f, 0.12f, 0.14f), KartWorldBuilder.Mat("Amber"), new Vector3(90f, 0f, 0f));
        }
        // Driver: Kip with his big hat for the player, round helmets for the rivals.
        Piece(model, PrimitiveType.Cube, "Driver", new Vector3(0f, 0.9f, -0.2f), new Vector3(0.5f, 0.5f, 0.35f), player ? KartWorldBuilder.Mat("Teal") : plum);
        Piece(model, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.35f, -0.18f), Vector3.one * 0.45f, cream);
        if (player)
        {
            Material hat = KartWorldBuilder.Mat("HatRed"); hat.SetColor("_BaseColor", KartWorldBuilder.Hex("C8402F"));
            Piece(model, PrimitiveType.Cylinder, "HatBrim", new Vector3(0f, 1.55f, -0.18f), new Vector3(1.0f, 0.03f, 1.0f), hat);
            Piece(model, PrimitiveType.Cylinder, "HatTop", new Vector3(0f, 1.68f, -0.18f), new Vector3(0.48f, 0.12f, 0.48f), hat);
            Piece(model, PrimitiveType.Cube, "HatBand", new Vector3(0f, 1.6f, -0.18f), new Vector3(0.5f, 0.05f, 0.5f), KartWorldBuilder.Mat("Amber"));
            foreach (float x in new[] { -0.4f, 0.4f })
            {
                Piece(model, PrimitiveType.Cube, "Headlamp", new Vector3(x, 0.45f, 1.41f), new Vector3(0.25f, 0.14f, 0.05f), cream);
                var l = new GameObject("Headlight").AddComponent<Light>();
                l.transform.SetParent(model, false); l.transform.localPosition = new Vector3(x, 0.5f, 1.5f);
                l.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                l.type = LightType.Spot; l.range = 24f; l.spotAngle = 70f; l.intensity = 9f; l.color = new Color(1f, 0.95f, 0.8f);
                l.enabled = false;
            }
        }
        else Piece(model, PrimitiveType.Sphere, "Helmet", new Vector3(0f, 1.45f, -0.2f), Vector3.one * 0.5f, bodyM);

        // Controller + drift effects
        var kart = root.gameObject.AddComponent<KartController>();
        kart.sphere = rb; kart.model = model; kart.isPlayer = player;
        var drift = root.gameObject.AddComponent<KartDrift>();
        kart.drift = drift;
        drift.sparksL = Particles(model, "SparksL", new Vector3(-0.75f, 0.12f, -0.85f), 1, false);
        drift.sparksR = Particles(model, "SparksR", new Vector3(0.75f, 0.12f, -0.85f), 1, false);
        drift.smoke = Particles(model, "Smoke", new Vector3(0f, 0.2f, -1.1f), 2, false);
        if (player)
        {
            kart.engine = Loop(root, "Engine", "kart_engine");
            drift.screech = Loop(root, "Screech", "kart_screech"); drift.screech.playOnAwake = false;
        }
        return kart;
    }

    static AudioSource Loop(Transform parent, string name, string clip)
    {
        var a = new GameObject(name).AddComponent<AudioSource>();
        a.transform.SetParent(parent, false);
        a.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Kart/Audio/" + clip + ".wav");
        a.loop = true; a.playOnAwake = true; a.spatialBlend = 0f; a.volume = 0f;
        return a;
    }

    /// <summary>kind 0 = confetti burst, 1 = drift sparks, 2 = tyre smoke.</summary>
    public static ParticleSystem Particles(Transform parent, string name, Vector3 localPos, int kind, bool burst)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = localPos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; var em = ps.emission; var shape = ps.shape;
        main.simulationSpace = ParticleSystemSimulationSpace.World; main.playOnAwake = kind != 0; main.loop = kind != 0;
        shape.shapeType = ParticleSystemShapeType.Cone;
        if (kind == 0)
        {
            main.duration = 1f; main.startLifetime = 2.6f; main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.14f); main.gravityModifier = 0.7f;
            main.startColor = new ParticleSystem.MinMaxGradient(KartWorldBuilder.Hex("E8479B"), KartWorldBuilder.Hex("FFB347")) { mode = ParticleSystemGradientMode.TwoColors };
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 90), new ParticleSystem.Burst(0.25f, 50) });
            shape.angle = 35f; go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        }
        else if (kind == 1)
        {
            main.startLifetime = 0.25f; main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f); main.gravityModifier = 0.6f;
            em.rateOverTime = 25f; em.enabled = false; shape.angle = 30f;
            go.transform.localRotation = Quaternion.Euler(-30f, 180f, 0f);
        }
        else
        {
            main.startLifetime = 0.6f; main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.55f); main.startColor = new Color(1f, 0.95f, 0.88f, 0.55f);
            em.rateOverTime = 22f; em.enabled = false; shape.angle = 20f;
            go.transform.localRotation = Quaternion.Euler(-20f, 180f, 0f);
            var sol = ps.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
        }
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = ParticleMat();
        return ps;
    }

    static Material ParticleMat()
    {
        string p = "Assets/Kart/Materials/Kart_Particle.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, p); }
        return m;
    }
}
