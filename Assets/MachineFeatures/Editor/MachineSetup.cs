using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MachineSetup
{
    private const string ScenePath = "Assets/Scenes/Machine.unity";
    private const string ButtonPath = "Assets/Prefabs/Button.prefab";
    private const string FireworksMaterialPath = "Assets/MachineFeatures/Fireworks.mat";

    [MenuItem("Tools/Rube Goldberg/Configure Machine", true)]
    private static bool CanConfigure()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    [MenuItem("Tools/Rube Goldberg/Configure Machine")]
    public static void Configure()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(ScenePath);
        GameObject[] roots = scene.GetRootGameObjects();
        GameObject ball = roots.Single(root => root.name == "Ball");
        GameObject button = roots.Single(root => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root) == ButtonPath);
        Camera camera = roots.Select(root => root.GetComponent<Camera>()).Single(candidate => candidate != null);
        Material purple = Load<Material>("Assets/Materials/PurplePlatforms.mat");
        Material gold = Load<Material>("Assets/Materials/GoldPlatforms.mat");
        Material red = Load<Material>("Assets/Materials/RedButton.mat");
        AudioClip clip = Load<AudioClip>("Assets/pickupCoin.wav");
        MeshRenderer cap = button.GetComponentsInChildren<MeshRenderer>(true)
            .Single(renderer => renderer.sharedMaterials.Contains(red));
        if (!cap.TryGetComponent(out Collider capCollider) || !capCollider.enabled ||
            !cap.TryGetComponent(out MeshFilter capMesh) || capMesh.sharedMesh == null)
        {
            throw new InvalidOperationException("The red cap needs its existing collider and mesh.");
        }

        int platforms = 0;
        int painted = 0;
        foreach (MeshRenderer renderer in roots.SelectMany(root => root.GetComponentsInChildren<MeshRenderer>(true)))
        {
            if (renderer.transform.IsChildOf(ball.transform) || renderer.transform.IsChildOf(button.transform))
            {
                continue;
            }

            Material[] materials = renderer.sharedMaterials;
            for (int index = 0; index < materials.Length; index++)
            {
                materials[index] = purple;
            }

            renderer.sharedMaterials = materials;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            painted++;

            // The large finish platform is named Cube (5) at the scene root.
            string name = renderer.gameObject.name;
            bool finishPlatform = name == "Cube (5)" && renderer.transform.parent == null;
            if (renderer.GetComponent<Collider>() != null &&
                (finishPlatform || name == "Plank" || NamedSurface(name, "Flat") || NamedSurface(name, "Ramp")))
            {
                SetReferences(GetOrAdd<PlatformColor>(renderer.gameObject),
                    ("surface", renderer), ("purple", purple), ("gold", gold));
                platforms++;
            }
        }

        GetOrAdd<BallContacts>(ball);
        GameObject effects = GetOrCreateRoot(roots, "Machine Effects");
        ImpactAudio audio = GetOrAdd<ImpactAudio>(effects);
        SetReferences(audio, ("collisionClip", clip));

        int reporters = 0;
        foreach (Rigidbody body in roots.SelectMany(root => root.GetComponentsInChildren<Rigidbody>(true)))
        {
            SetReferences(GetOrAdd<ImpactReporter>(body.gameObject), ("impactAudio", audio));
            reporters++;
        }

        ParticleSystem fireworks = ConfigureFireworks(effects.transform, cap.bounds);
        SetReferences(GetOrAdd<FinishButton>(cap.gameObject), ("cap", cap), ("fireworks", fireworks));
        SetReferences(GetOrAdd<BallFollowCamera>(camera.gameObject), ("target", ball.transform));

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
        {
            throw new InvalidOperationException("Could not save Machine.unity.");
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"Machine configured. Purple renderers: {painted}. Color-changing surfaces: {platforms}. Impact reporters: {reporters}.");
    }

    private static bool NamedSurface(string name, string surface)
    {
        return name == surface || name.StartsWith(surface + " (", StringComparison.Ordinal);
    }

    private static ParticleSystem ConfigureFireworks(Transform effects, Bounds capBounds)
    {
        Transform fireworksObject = effects.Find("Finish Fireworks");
        if (fireworksObject == null)
        {
            fireworksObject = new GameObject("Finish Fireworks").transform;
            fireworksObject.SetParent(effects, false);
        }

        fireworksObject.position = capBounds.center + Vector3.up * (capBounds.extents.y + 1.8f);
        ParticleSystem fireworks = GetOrAdd<ParticleSystem>(fireworksObject.gameObject);
        ParticleSystem.MainModule main = fireworks.main;
        main.loop = false;
        main.duration = 2f;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 1.25f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.26f);
        main.gravityModifier = 0.35f;
        main.maxParticles = 512;

        Gradient colors = new Gradient();
        colors.SetKeys(
            new[] {
                new GradientColorKey(new Color(1f, 0.22f, 0.42f), 0f),
                new GradientColorKey(new Color(1f, 0.85f, 0.15f), 0.33f),
                new GradientColorKey(new Color(0.35f, 0.9f, 1f), 0.66f),
                new GradientColorKey(new Color(0.84f, 0.3f, 1f), 1f)
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        main.startColor = new ParticleSystem.MinMaxGradient(colors)
        {
            mode = ParticleSystemGradientMode.RandomColor
        };

        ParticleSystem.EmissionModule emission = fireworks.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] {
            new ParticleSystem.Burst(0f, (short)100),
            new ParticleSystem.Burst(0.32f, (short)80),
            new ParticleSystem.Burst(0.65f, (short)100)
        });

        ParticleSystem.ShapeModule shape = fireworks.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;
        ParticleSystem.ColorOverLifetimeModule fade = fireworks.colorOverLifetime;
        fade.enabled = true;
        Gradient opacity = new Gradient();
        opacity.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.4f), new GradientAlphaKey(0f, 1f) });
        fade.color = new ParticleSystem.MinMaxGradient(opacity);

        ParticleSystemRenderer renderer = fireworks.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 2f;
        renderer.velocityScale = 0.06f;
        renderer.sharedMaterial = GetFireworksMaterial();
        return fireworks;
    }

    private static Material GetFireworksMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(FireworksMaterialPath);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                throw new InvalidOperationException("The URP particle shader is missing.");
            }

            material = new Material(shader);
            AssetDatabase.CreateAsset(material, FireworksMaterialPath);
        }

        material.SetFloat("_Surface", 1f);
        material.SetFloat("_Blend", 2f);
        material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static T Load<T>(string path) where T : UnityEngine.Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            throw new InvalidOperationException("Missing asset at " + path);
        }

        return asset;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        if (target.TryGetComponent(out T component))
        {
            return component;
        }

        return target.AddComponent<T>();
    }

    private static GameObject GetOrCreateRoot(GameObject[] roots, string name)
    {
        GameObject root = roots.SingleOrDefault(candidate => candidate.name == name);
        if (root == null)
        {
            root = new GameObject(name);
        }

        return root;
    }

    private static void SetReferences(Component component, params (string name, UnityEngine.Object asset)[] references)
    {
        SerializedObject settings = new SerializedObject(component);
        foreach (var reference in references)
        {
            settings.FindProperty(reference.name).objectReferenceValue = reference.asset;
        }

        settings.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(component);
    }
}
