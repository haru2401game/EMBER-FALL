
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 「Occluder」レイヤーのオブジェクトが使っているマテリアルから、半透明版を自動で作るエディタ専用メニュー。
/// メニュー「EMBERFALL/Camera/障害物用の半透明マテリアルを生成」から、対象のシーンを開いた状態で実行する。
/// 作った対応表は、シーン内のCameraOcclusionFaderに自動で設定する。
/// 障害物を増やしたり、マテリアルを変えたりしたら、もう一度実行する。
/// </summary>
public static class OccluderFadeMaterialCreator
{
    private const string OccluderLayerName = "Occluder";
    private const string OutputFolder = "Assets/Materials/OccluderFade";
    private const string TablePath = OutputFolder + "/OccluderFadeMaterialTable.asset";

    [MenuItem("EMBERFALL/Camera/障害物用の半透明マテリアルを生成")]
    private static void CreateAll()
    {
        int layer = LayerMask.NameToLayer(OccluderLayerName);

        if (layer < 0)
        {
            Debug.LogError($"「{OccluderLayerName}」レイヤーがありません。Tags and Layersで作成してください。");
            return;
        }

        List<Material> originals = CollectOccluderMaterials(layer);

        if (originals.Count == 0)
        {
            Debug.LogError(
                $"「{OccluderLayerName}」レイヤーのオブジェクトが見つかりません。" +
                "半透明にしたいオブジェクトのレイヤーを設定してから実行してください。"
            );
            return;
        }

        EnsureFolder(OutputFolder);

        var entries = new List<OccluderFadeMaterialTable.Entry>();

        foreach (Material original in originals)
        {
            Material faded = CreateFadedMaterial(original);

            entries.Add(new OccluderFadeMaterialTable.Entry
            {
                original = original,
                faded = faded
            });
        }

        OccluderFadeMaterialTable table = LoadOrCreateTable();
        table.SetEntries(entries);
        EditorUtility.SetDirty(table);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        int assigned = AssignTableToFaders(table);

        Debug.Log(
            $"半透明マテリアルを {entries.Count} 個作成しました: {OutputFolder}" +
            (assigned > 0 ? $"（CameraOcclusionFader {assigned} 個に対応表を設定。シーンを保存してください）" : "")
        );
    }

    /// <summary>
    /// 開いているシーンの「Occluder」レイヤーのRendererが使っているマテリアルを集める。
    /// </summary>
    private static List<Material> CollectOccluderMaterials(int layer)
    {
        var result = new List<Material>();
        var seen = new HashSet<Material>();

        Renderer[] renderers = Object.FindObjectsByType<Renderer>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (Renderer renderer in renderers)
        {
            if (renderer.gameObject.layer != layer)
                continue;

            if (renderer is ParticleSystemRenderer)
                continue;

            foreach (Material material in renderer.sharedMaterials)
            {
                // すでに半透明版のもの（実行中に差し替わったもの）は除く
                if (material == null || material.name.EndsWith("_Fade"))
                    continue;

                if (seen.Add(material))
                    result.Add(material);
            }
        }

        return result;
    }

    /// <summary>
    /// 元のマテリアルを複製し、URPの半透明（Transparent・Alpha合成）の設定にする。
    /// すでにある場合は、元のマテリアルの内容で作り直す。
    /// </summary>
    private static Material CreateFadedMaterial(Material original)
    {
        string path = $"{OutputFolder}/{original.name}_Fade.mat";
        Material faded = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (faded == null)
        {
            faded = new Material(original) { name = original.name + "_Fade" };
            AssetDatabase.CreateAsset(faded, path);
        }
        else
        {
            faded.shader = original.shader;
            faded.CopyPropertiesFromMaterial(original);
        }

        // URPの「Surface Type: Transparent」「Blending Mode: Alpha」と同じ設定にする
        faded.SetFloat("_Surface", 1f);
        faded.SetFloat("_Blend", 0f);
        faded.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        faded.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        faded.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        faded.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        faded.SetFloat("_ZWrite", 0f);
        faded.SetOverrideTag("RenderType", "Transparent");
        faded.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        faded.DisableKeyword("_ALPHATEST_ON");
        faded.SetShaderPassEnabled("DepthOnly", false);
        faded.renderQueue = (int)RenderQueue.Transparent;

        EditorUtility.SetDirty(faded);
        return faded;
    }

    private static OccluderFadeMaterialTable LoadOrCreateTable()
    {
        var table = AssetDatabase.LoadAssetAtPath<OccluderFadeMaterialTable>(TablePath);

        if (table == null)
        {
            table = ScriptableObject.CreateInstance<OccluderFadeMaterialTable>();
            AssetDatabase.CreateAsset(table, TablePath);
        }

        return table;
    }

    /// <summary>
    /// シーン内のCameraOcclusionFaderに、対応表を設定する。
    /// </summary>
    private static int AssignTableToFaders(OccluderFadeMaterialTable table)
    {
        CameraOcclusionFader[] faders = Object.FindObjectsByType<CameraOcclusionFader>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (CameraOcclusionFader fader in faders)
        {
            var serialized = new SerializedObject(fader);
            serialized.FindProperty("fadeMaterialTable").objectReferenceValue = table;
            serialized.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(fader.gameObject.scene);
        }

        return faders.Length;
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
