
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 障害物の「元のマテリアル」と「半透明版のマテリアル」の対応表。
/// 半透明版はエディタのメニュー（EMBERFALL/Camera/障害物用の半透明マテリアルを生成）で事前に作る。
/// 実行中に作らないのは、ビルド時に使われていないシェーダーの機能が削られ、
/// WebGLなどで半透明が正しく表示されなくなるのを防ぐため。
/// </summary>
[CreateAssetMenu(
    fileName = "OccluderFadeMaterialTable",
    menuName = "EMBERFALL/Occluder Fade Material Table"
)]
public class OccluderFadeMaterialTable : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public Material original;
        public Material faded;
    }

    [SerializeField] private List<Entry> entries = new List<Entry>();

    private Dictionary<Material, Material> lookup;

    public int Count => entries.Count;

    /// <summary>
    /// 元のマテリアルに対応する半透明版を取得する。
    /// </summary>
    public bool TryGetFadedMaterial(Material original, out Material faded)
    {
        if (lookup == null)
            BuildLookup();

        faded = null;
        return original != null && lookup.TryGetValue(original, out faded) && faded != null;
    }

    /// <summary>
    /// 対応表を作り直す（エディタのメニューから使う）。
    /// </summary>
    public void SetEntries(List<Entry> newEntries)
    {
        entries = newEntries ?? new List<Entry>();
        lookup = null;
    }

    private void BuildLookup()
    {
        lookup = new Dictionary<Material, Material>();

        foreach (Entry entry in entries)
        {
            if (entry == null || entry.original == null || entry.faded == null)
                continue;

            lookup[entry.original] = entry.faded;
        }
    }

    private void OnValidate()
    {
        // Inspectorで編集されたら作り直す
        lookup = null;
    }
}
