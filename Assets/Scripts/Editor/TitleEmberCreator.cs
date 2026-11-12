
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// タイトル画面に舞う火の粉のPrefabを作り、開いているタイトルシーンに配置するエディタ専用メニュー。
/// メニュー「EMBERFALL/Effects/タイトル用の火の粉を生成して配置」から実行する。
/// ・Prefabは同じファイルに上書きする（GUIDは変わらない）
/// ・シーンにすでに置いてある場合は置き直す（カメラの前の位置に合わせ直す）
/// ・シーンの TitleIntroSequence に参照を設定する
/// 実行後はシーンを保存すること。
/// </summary>
public static class TitleEmberCreator
{
    private const string PrefabFolder = "Assets/Prefabs/Title";
    private const string MaterialFolder = PrefabFolder + "/Materials";
    private const string PrefabName = "TitleEmbers";

    // URPに標準で入っている、ふちがぼやけた丸い粒のマテリアル
    private const string BaseParticleMaterialPath =
        "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";

    // カメラからどれだけ前・下に置くか
    private const float DistanceFromCamera = 5f;
    private const float HeightBelowCamera = 2.5f;

    // 火の粉の色（1を超える値にして、加算合成で光らせる）
    private static readonly Color EmberBright = new Color(2.4f, 1.3f, 0.4f, 1f);
    private static readonly Color EmberDeep = new Color(2.0f, 0.55f, 0.08f, 1f);

    [MenuItem("EMBERFALL/Effects/タイトル用の火の粉を生成して配置")]
    private static void CreateAndPlace()
    {
        Material baseMaterial =
            AssetDatabase.LoadAssetAtPath<Material>(BaseParticleMaterialPath);

        if (baseMaterial == null)
        {
            Debug.LogError($"パーティクルの元になるマテリアルが見つかりません: {BaseParticleMaterialPath}");
            return;
        }

        EnsureFolder(PrefabFolder);
        EnsureFolder(MaterialFolder);

        Material material = CreateAdditiveMaterial(baseMaterial, "TitleEmber");
        GameObject prefab = CreatePrefab(material);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        PlaceInScene(prefab);
    }

    // ========================================
    // Prefab
    // ========================================

    private static GameObject CreatePrefab(Material material)
    {
        GameObject root = new GameObject(PrefabName);

        ParticleSystem ps = root.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 5f;
        main.loop = true;
        main.prewarm = true;                   // 画面が明るくなった時点で、もう舞っているようにする
        main.playOnAwake = true;
        main.stopAction = ParticleSystemStopAction.None;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
        main.startSpeed = 0f;                  // 動きは下の「速度」と「ノイズ」で決める
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
        main.startColor = new ParticleSystem.MinMaxGradient(EmberBright, EmberDeep);
        main.gravityModifier = -0.02f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.maxParticles = 300;

        var emission = ps.emission;
        emission.rateOverTime = 28f;

        // 画面の横幅より広い、平たい箱の中から出す
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(12f, 0.5f, 6f);

        // ゆっくり上に昇る
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.35f, 0.9f);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);

        // ふらふらと揺れながら昇る（まっすぐ昇ると作り物っぽく見える）
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.35f;
        noise.frequency = 0.4f;
        noise.scrollSpeed = 0.15f;
        noise.quality = ParticleSystemNoiseQuality.Medium;

        // 出てくるときと消えるときは透明にし、明るい黄色から赤っぽい色に冷めていく
        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(1f, 0.35f, 0.1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.15f),
                new GradientAlphaKey(0.8f, 0.7f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        // だんだん小さくなる
        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(
            1f,
            AnimationCurve.Linear(0f, 1f, 1f, 0.3f)
        );

        ParticleSystemRenderer renderer = root.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        string path = $"{PrefabFolder}/{PrefabName}.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);

        Debug.Log($"タイトル用の火の粉を作成しました: {path}");
        return prefab;
    }

    // ========================================
    // シーンへの配置
    // ========================================

    private static void PlaceInScene(GameObject prefab)
    {
        if (prefab == null)
            return;

        TitleIntroSequence intro = Object.FindFirstObjectByType<TitleIntroSequence>();

        if (intro == null)
        {
            Debug.LogWarning(
                "開いているシーンに TitleIntroSequence がないため、配置はしませんでした。" +
                "タイトルシーンを開いてから、もう一度実行してください。"
            );
            return;
        }

        Camera camera = Camera.main;

        if (camera == null)
        {
            Debug.LogWarning("Main Camera が見つからないため、配置はしませんでした。");
            return;
        }

        // すでに置いてある場合は置き直す
        GameObject existing = GameObject.Find(PrefabName);

        if (existing != null)
            Undo.DestroyObjectImmediate(existing);

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, intro.gameObject.scene);
        Undo.RegisterCreatedObjectUndo(instance, "タイトル用の火の粉を配置");

        // カメラの前方・下側に置き、画面の下から舞い上がるようにする
        Transform cam = camera.transform;
        Vector3 forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;

        if (forward.sqrMagnitude < 0.001f)
            forward = Vector3.forward;

        instance.transform.SetPositionAndRotation(
            cam.position + forward * DistanceFromCamera + Vector3.down * HeightBelowCamera,
            Quaternion.LookRotation(forward, Vector3.up)
        );

        // TitleIntroSequence に参照を設定する
        SerializedObject serialized = new SerializedObject(intro);
        serialized.FindProperty("embers").objectReferenceValue = instance.GetComponent<ParticleSystem>();
        serialized.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(intro.gameObject.scene);
        Selection.activeGameObject = instance;

        Debug.Log("タイトル用の火の粉をシーンに配置しました。シーンを保存してください。");
    }

    // ========================================
    // 共通
    // ========================================

    private static Material CreateAdditiveMaterial(Material baseMaterial, string name)
    {
        string path = $"{MaterialFolder}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (material == null)
        {
            material = new Material(baseMaterial) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        else
        {
            material.CopyPropertiesFromMaterial(baseMaterial);
        }

        // 加算合成：重なるほど明るくなる
        material.SetFloat("_Blend", 2f);
        material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        material.SetFloat("_DstBlend", (float)BlendMode.One);
        material.SetFloat("_DstBlendAlpha", (float)BlendMode.One);

        EditorUtility.SetDirty(material);
        return material;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;

        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        string folderName = System.IO.Path.GetFileName(path);

        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folderName);
    }
}
