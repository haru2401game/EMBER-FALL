
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>BGMの種類。シーンやPrefabには数値で保存されるため、途中に追加せず末尾に足すこと。</summary>
public enum BgmId
{
    None = 0,
    Title = 1,
    Field = 2,
    Boss = 3,
    Result = 4
}

/// <summary>効果音の種類。シーンやPrefabには数値で保存されるため、途中に追加せず末尾に足すこと。</summary>
public enum SeId
{
    UISelect = 0,
    UIDecide = 1,
    PlayerSwing = 2,
    Hit = 3,
    PlayerDamage = 4,
    EnemyDeath = 5,
    BossImpact = 6,
    BossDefeat = 7
}

/// <summary>
/// どの音にどのファイルを使うか、音量や音の高さのばらつきをまとめた設定。
/// 音を差し替えたり音量を調整したりするときは、このアセットだけを変更すればよい。
/// AudioManager が Resources から読み込む（Assets/Resources/Audio/SoundLibrary.asset）。
/// </summary>
[CreateAssetMenu(fileName = "SoundLibrary", menuName = "EMBERFALL/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    [Serializable]
    public class BgmEntry
    {
        public BgmId id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.5f;
    }

    [Serializable]
    public class SeEntry
    {
        public SeId id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.8f;

        [Tooltip("鳴らすたびに音の高さを、この割合だけランダムに変える。同じ音の繰り返しで単調に聞こえないようにする")]
        [Range(0f, 0.3f)] public float pitchVariation = 0f;

        [Tooltip("同じ音を続けて鳴らせるまでの最短の秒数。同じフレームに何度も重なって音が大きくなりすぎるのを防ぐ")]
        [Min(0f)] public float minInterval = 0.05f;
    }

    [Header("全体の音量")]
    [Range(0f, 1f)] public float masterVolume = 1f;
    [Range(0f, 1f)] public float bgmVolume = 1f;
    [Range(0f, 1f)] public float seVolume = 1f;

    [Header("音の一覧")]
    [SerializeField] private List<BgmEntry> bgmList = new List<BgmEntry>();
    [SerializeField] private List<SeEntry> seList = new List<SeEntry>();

    private Dictionary<BgmId, BgmEntry> bgmTable;
    private Dictionary<SeId, SeEntry> seTable;

    public bool TryGetBgm(BgmId id, out BgmEntry entry)
    {
        BuildTables();
        return bgmTable.TryGetValue(id, out entry) && entry.clip != null;
    }

    public bool TryGetSe(SeId id, out SeEntry entry)
    {
        BuildTables();
        return seTable.TryGetValue(id, out entry) && entry.clip != null;
    }

    private void BuildTables()
    {
        if (bgmTable != null && seTable != null)
            return;

        bgmTable = new Dictionary<BgmId, BgmEntry>();
        foreach (BgmEntry entry in bgmList)
        {
            if (entry != null)
                bgmTable[entry.id] = entry;
        }

        seTable = new Dictionary<SeId, SeEntry>();
        foreach (SeEntry entry in seList)
        {
            if (entry != null)
                seTable[entry.id] = entry;
        }
    }

    private void OnValidate()
    {
        // Inspectorで変更したら、次に使うときに作り直す
        bgmTable = null;
        seTable = null;
    }
}
