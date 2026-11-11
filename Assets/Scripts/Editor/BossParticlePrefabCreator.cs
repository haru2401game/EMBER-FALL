
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// ボス戦で使うパーティクルのPrefabを自動で作るエディタ専用メニュー。
/// メニュー「EMBERFALL/Effects/ボス用パーティクルを生成」から実行する。
/// すでにある場合は同じファイルに上書きする（GUIDは変わらないので、Inspectorの設定は外れない）。
/// 手で調整したあとに実行すると調整が消える点に注意。
/// </summary>
public static class BossParticlePrefabCreator
{
    private const string PrefabFolder = "Assets/Prefabs/Boss";
    private const string MaterialFolder = PrefabFolder + "/Materials";

    // URPに標準で入っている、ふちがぼやけた丸い粒のマテリアル
    private const string BaseParticleMaterialPath =
        "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat";

    // 範囲攻撃の半径（BossAIの Area Attack Range と合わせる）
    private const float ShockwaveRadius = 7f;

    // 砂ぼこりの色（地面より明るくして目立たせる）
    private static readonly Color DustLight = new Color(0.86f, 0.78f, 0.64f, 0.85f);
    private static readonly Color DustDark = new Color(0.66f, 0.56f, 0.44f, 0.85f);

    // 火花・火の粉の色（1を超える値にして、加算合成で強く光らせる）
    private static readonly Color EmberBright = new Color(2.2f, 1.2f, 0.3f, 1f);
    private static readonly Color EmberDeep = new Color(1.8f, 0.5f, 0.05f, 1f);

    [MenuItem("EMBERFALL/Effects/ボス用パーティクルを生成")]
    private static void CreateAll()
    {
        Material baseMaterial =
            AssetDatabase.LoadAssetAtPath<Material>(BaseParticleMaterialPath);

        if (baseMaterial == null)
        {
            Debug.LogError(
                $"パーティクルの元になるマテリアルが見つかりません: {BaseParticleMaterialPath}"
            );
            return;
        }

        EnsureFolder(PrefabFolder);
        EnsureFolder(MaterialFolder);

        Material dustMaterial = CreateMaterial(baseMaterial, "BossDust", additive: false);
        Material emberMaterial = CreateMaterial(baseMaterial, "BossEmber", additive: true);

        CreateWindupEmbers(emberMaterial);
        CreateImpactDust(dustMaterial, emberMaterial);
        CreateShockwaveDust(dustMaterial);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"ボス用のパーティクルを作成しました: {PrefabFolder}");
    }

    // ========================================
    // 振りかぶり：腕にまとわりつく光と火の粉
    // ========================================

    private static void CreateWindupEmbers(Material material)
    {
        GameObject root = new GameObject("BossWindupEmbers");

        // 舞い上がる火の粉
        ParticleSystem embers = AddParticleSystem(root, material);

        var main = embers.main;
        main.duration = 1f;
        main.loop = true;                      // BossAIが止めるまで出し続ける
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
        main.startColor = new ParticleSystem.MinMaxGradient(EmberBright, EmberDeep);
        main.gravityModifier = -0.5f;          // 火の粉なので上に舞い上がる
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;

        var emission = embers.emission;
        emission.rateOverTime = 90f;

        var shape = embers.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 1.2f;

        SetFadeOut(embers, Color.white, new Color(1f, 0.3f, 0.05f));
        SetSizeOverLifetime(embers, 1f, 0f);   // だんだん小さくなって消える

        // 腕そのものが光って見える、大きくぼんやりした光
        GameObject glowObject = AddChild(root, "Glow");
        ParticleSystem glow = AddParticleSystem(glowObject, material);

        var glowMain = glow.main;
        glowMain.duration = 1f;
        glowMain.loop = true;
        glowMain.startLifetime = 0.35f;
        glowMain.startSpeed = 0f;
        glowMain.startSize = new ParticleSystem.MinMaxCurve(2.5f, 3.5f);
        glowMain.startColor = new Color(1.6f, 0.6f, 0.1f, 0.5f);
        // 腕と一緒に動くよう、腕からの相対位置で動かす
        glowMain.simulationSpace = ParticleSystemSimulationSpace.Local;
        glowMain.stopAction = ParticleSystemStopAction.None;   // 削除は親に任せる

        var glowEmission = glow.emission;
        glowEmission.rateOverTime = 14f;

        var glowShape = glow.shape;
        glowShape.enabled = false;

        SetFadeOut(glow, Color.white, Color.white);
        SetSizeOverLifetime(glow, 0.8f, 1.2f);

        SavePrefab(root);
    }

    // ========================================
    // 近接攻撃の着弾：砂ぼこり＋火花
    // ========================================

    private static void CreateImpactDust(Material dustMaterial, Material emberMaterial)
    {
        GameObject root = new GameObject("BossImpactDust");

        // 舞い上がる砂ぼこり
        ParticleSystem dust = AddParticleSystem(root, dustMaterial);

        var main = dust.main;
        main.duration = 1.6f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.8f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(DustLight, DustDark);
        main.gravityModifier = 0.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 100;

        var emission = dust.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });

        var shape = dust.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 1.5f;
        shape.rotation = new Vector3(-90f, 0f, 0f);   // 半球を上向きにする

        SetDrag(dust, 0.12f);                         // 勢いよく広がってふわっと止まる
        SetFadeOut(dust, Color.white, Color.white);
        SetSizeOverLifetime(dust, 0.6f, 1.8f);        // 広がりながら薄くなる

        // 叩きつけた瞬間に飛び散る火花
        GameObject sparkObject = AddChild(root, "Sparks");
        ParticleSystem sparks = AddParticleSystem(sparkObject, emberMaterial);

        var sparkMain = sparks.main;
        sparkMain.duration = 1.6f;
        sparkMain.loop = false;
        sparkMain.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
        sparkMain.startSpeed = new ParticleSystem.MinMaxCurve(8f, 16f);
        sparkMain.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
        sparkMain.startColor = new ParticleSystem.MinMaxGradient(EmberBright, EmberDeep);
        sparkMain.gravityModifier = 1.5f;             // 弧を描いて落ちる
        sparkMain.simulationSpace = ParticleSystemSimulationSpace.World;
        sparkMain.stopAction = ParticleSystemStopAction.None;

        var sparkEmission = sparks.emission;
        sparkEmission.rateOverTime = 0f;
        sparkEmission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });

        var sparkShape = sparks.shape;
        sparkShape.shapeType = ParticleSystemShapeType.Hemisphere;
        sparkShape.radius = 0.5f;
        sparkShape.rotation = new Vector3(-90f, 0f, 0f);

        // 速さの方向に引き伸ばして、線のような火花にする
        ParticleSystemRenderer sparkRenderer = sparkObject.GetComponent<ParticleSystemRenderer>();
        sparkRenderer.renderMode = ParticleSystemRenderMode.Stretch;
        sparkRenderer.velocityScale = 0.06f;
        sparkRenderer.lengthScale = 1f;

        SetFadeOut(sparks, Color.white, new Color(1f, 0.3f, 0.05f));

        SavePrefab(root);
    }

    // ========================================
    // 範囲攻撃の衝撃波：地面を広がる砂ぼこりの輪＋土煙＋破片
    // ========================================

    private static void CreateShockwaveDust(Material material)
    {
        GameObject root = new GameObject("BossShockwaveDust");

        // 地面を輪になって広がる砂ぼこり
        ParticleSystem ring = AddParticleSystem(root, material);
        const float ringLifetime = 0.9f;

        var main = ring.main;
        main.duration = 1.8f;
        main.loop = false;
        main.startLifetime = ringLifetime;
        // 寿命のうちに範囲攻撃の半径まで届く速さにする
        main.startSpeed = ShockwaveRadius / ringLifetime;
        main.startSize = new ParticleSystem.MinMaxCurve(1.8f, 3.4f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startColor = new ParticleSystem.MinMaxGradient(DustLight, DustDark);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 300;

        var emission = ring.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 220) });

        var shape = ring.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.8f;
        shape.radiusThickness = 0f;                   // 円のふちから外向きに出す
        shape.rotation = new Vector3(90f, 0f, 0f);    // 円を地面と平行にする
        shape.position = new Vector3(0f, 0.4f, 0f);

        SetFadeOut(ring, Color.white, Color.white);
        SetSizeOverLifetime(ring, 0.7f, 1.4f);

        // 中心から高く上がる土煙
        GameObject puffObject = AddChild(root, "CenterPuff");
        ParticleSystem puff = AddParticleSystem(puffObject, material);

        var puffMain = puff.main;
        puffMain.duration = 1.8f;
        puffMain.loop = false;
        puffMain.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.6f);
        puffMain.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
        puffMain.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
        puffMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        puffMain.startColor = new ParticleSystem.MinMaxGradient(DustLight, DustDark);
        puffMain.simulationSpace = ParticleSystemSimulationSpace.World;
        puffMain.stopAction = ParticleSystemStopAction.None;   // 削除は親に任せる

        var puffEmission = puff.emission;
        puffEmission.rateOverTime = 0f;
        puffEmission.SetBursts(new[] { new ParticleSystem.Burst(0f, 40) });

        var puffShape = puff.shape;
        puffShape.shapeType = ParticleSystemShapeType.Hemisphere;
        puffShape.radius = 2.5f;
        puffShape.rotation = new Vector3(-90f, 0f, 0f);

        SetDrag(puff, 0.15f);
        SetFadeOut(puff, Color.white, Color.white);
        SetSizeOverLifetime(puff, 0.6f, 1.6f);

        // 地面から跳ね上がる石の破片
        GameObject debrisObject = AddChild(root, "Debris");
        ParticleSystem debris = AddParticleSystem(debrisObject, material);

        var debrisMain = debris.main;
        debrisMain.duration = 1.8f;
        debrisMain.loop = false;
        debrisMain.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
        debrisMain.startSpeed = new ParticleSystem.MinMaxCurve(5f, 10f);
        debrisMain.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
        debrisMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.35f, 0.28f, 0.22f, 1f),
            new Color(0.22f, 0.18f, 0.14f, 1f)
        );
        debrisMain.gravityModifier = 2f;              // 放物線を描いて落ちる
        debrisMain.simulationSpace = ParticleSystemSimulationSpace.World;
        debrisMain.stopAction = ParticleSystemStopAction.None;

        var debrisEmission = debris.emission;
        debrisEmission.rateOverTime = 0f;
        debrisEmission.SetBursts(new[] { new ParticleSystem.Burst(0f, 50) });

        var debrisShape = debris.shape;
        debrisShape.shapeType = ParticleSystemShapeType.Cone;
        debrisShape.angle = 45f;
        debrisShape.radius = ShockwaveRadius * 0.6f;  // 範囲全体から跳ね上がる
        debrisShape.rotation = new Vector3(-90f, 0f, 0f);

        SavePrefab(root);
    }

    // ========================================
    // 共通処理
    // ========================================

    private static GameObject AddChild(GameObject parent, string name)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent.transform, false);
        return child;
    }

    private static ParticleSystem AddParticleSystem(GameObject target, Material material)
    {
        ParticleSystem ps = target.AddComponent<ParticleSystem>();

        // 設定を変更する前に停止しておく（再生中はdurationを変更できない）
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = true;
        // 再生が終わったら自動で削除する（生成したまま残らないように）
        main.stopAction = ParticleSystemStopAction.Destroy;
        // 親（3倍に拡大されたボスの骨など）の大きさの影響を受けないようにする
        main.scalingMode = ParticleSystemScalingMode.Local;

        ParticleSystemRenderer renderer = target.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        return ps;
    }

    /// <summary>
    /// 寿命に合わせて色を変えながら透明にして消す。
    /// </summary>
    private static void SetFadeOut(ParticleSystem ps, Color startColor, Color endColor)
    {
        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(startColor, 0f),
                new GradientColorKey(endColor, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(1f, 0.08f),
                new GradientAlphaKey(0.7f, 0.6f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);
    }

    private static void SetSizeOverLifetime(ParticleSystem ps, float startScale, float endScale)
    {
        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(
            1f,
            AnimationCurve.Linear(0f, startScale, 1f, endScale)
        );
    }

    /// <summary>
    /// 空気抵抗のように、時間とともに速度を落とす。
    /// </summary>
    private static void SetDrag(ParticleSystem ps, float dampen)
    {
        var limitVelocity = ps.limitVelocityOverLifetime;
        limitVelocity.enabled = true;
        limitVelocity.limit = 0f;
        limitVelocity.dampen = dampen;
    }

    private static Material CreateMaterial(Material baseMaterial, string name, bool additive)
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

        if (additive)
        {
            // 加算合成：重なるほど明るくなる（火の粉・火花向け）
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    private static void SavePrefab(GameObject root)
    {
        string path = $"{PrefabFolder}/{root.name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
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
