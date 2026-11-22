
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// BGMと効果音を鳴らす係。シーンをまたいで1つだけ存在する。
/// ・初めて Instance が使われたときに自動で作られるので、シーンに置く必要はない
///   （エディタでどのシーンから再生しても音が鳴る）
/// ・BGMは2つのAudioSourceを交互に使い、クロスフェードで切り替える
/// ・効果音は複数のAudioSourceを順番に使い、重ねて鳴らせるようにする
/// ・音量の変化は実時間で計算するので、一時停止やヒットストップの影響を受けない
/// どの音をどのファイルにするかは SoundLibrary にまとめている。
/// </summary>
public class AudioManager : MonoBehaviour
{
    private const string LibraryResourcePath = "Audio/SoundLibrary";
    private const int SeSourceCount = 8;

    private static AudioManager instance;
    private static bool isQuitting;

    private SoundLibrary library;

    private AudioSource[] bgmSources;
    private float[] bgmTargetVolumes;
    private float[] bgmFadeSpeeds;
    private int activeBgmIndex;
    private BgmId currentBgm = BgmId.None;

    private AudioSource[] seSources;
    private int nextSeIndex;
    private readonly Dictionary<SeId, float> lastSeTimes = new Dictionary<SeId, float>();

    /// <summary>
    /// 音を鳴らす係。まだなければ自動で作る。
    /// ゲーム終了の処理中は作らない（終了時に新しいオブジェクトが残らないようにする）。
    /// </summary>
    public static AudioManager Instance
    {
        get
        {
            if (instance == null && !isQuitting)
                Create();

            return instance;
        }
    }

    /// <summary>今流しているBGM。</summary>
    public BgmId CurrentBgm => currentBgm;

    // エディタで「ドメインの再読み込み」を切っていても、再生のたびに状態を戻す
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        isQuitting = false;
    }

    private static void Create()
    {
        GameObject managerObject = new GameObject(nameof(AudioManager));
        managerObject.AddComponent<AudioManager>();   // Awake で instance が設定される
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        library = Resources.Load<SoundLibrary>(LibraryResourcePath);

        if (library == null)
        {
            Debug.LogWarning(
                $"AudioManager: SoundLibrary が見つかりません（Resources/{LibraryResourcePath}）。音は鳴りません。",
                this
            );
        }

        bgmSources = new AudioSource[2];
        bgmTargetVolumes = new float[2];
        bgmFadeSpeeds = new float[2];

        for (int i = 0; i < bgmSources.Length; i++)
        {
            bgmSources[i] = CreateSource($"BGM_{i}");
            bgmSources[i].loop = true;
        }

        seSources = new AudioSource[SeSourceCount];

        for (int i = 0; i < seSources.Length; i++)
            seSources[i] = CreateSource($"SE_{i}");
    }

    private void OnApplicationQuit()
    {
        isQuitting = true;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void Update()
    {
        // BGMの音量を、目標の音量に向けて少しずつ変える
        for (int i = 0; i < bgmSources.Length; i++)
        {
            AudioSource source = bgmSources[i];

            if (!source.isPlaying)
                continue;

            source.volume = Mathf.MoveTowards(
                source.volume,
                bgmTargetVolumes[i],
                bgmFadeSpeeds[i] * Time.unscaledDeltaTime
            );

            // 消え終わったら止める
            if (bgmTargetVolumes[i] <= 0f && source.volume <= 0f)
                source.Stop();
        }
    }

    // ========================================
    // BGM
    // ========================================

    /// <summary>
    /// BGMを切り替える。今のBGMは fadeDuration 秒かけて消し、新しいBGMは同じ秒数で大きくする。
    /// 同じBGMが流れている場合は、最初から流し直さない。
    /// </summary>
    public void PlayBgm(BgmId id, float fadeDuration = 1f)
    {
        if (id == BgmId.None)
        {
            StopBgm(fadeDuration);
            return;
        }

        if (id == currentBgm && bgmSources[activeBgmIndex].isPlaying)
        {
            // フェードアウトの途中だった場合は、元の音量に戻す
            if (library != null && library.TryGetBgm(id, out SoundLibrary.BgmEntry current))
                FadeBgmSource(activeBgmIndex, GetBgmVolume(current), fadeDuration);

            return;
        }

        if (library == null || !library.TryGetBgm(id, out SoundLibrary.BgmEntry entry))
        {
            Debug.LogWarning($"AudioManager: BGM「{id}」が SoundLibrary に設定されていません。", this);
            StopBgm(fadeDuration);
            return;
        }

        // 今のBGMを消していく
        FadeBgmSource(activeBgmIndex, 0f, fadeDuration);

        // もう一方のAudioSourceで、新しいBGMを鳴らし始める
        activeBgmIndex = 1 - activeBgmIndex;
        AudioSource next = bgmSources[activeBgmIndex];

        next.clip = entry.clip;
        next.volume = fadeDuration > 0f ? 0f : GetBgmVolume(entry);
        next.Play();

        FadeBgmSource(activeBgmIndex, GetBgmVolume(entry), fadeDuration);
        currentBgm = id;
    }

    /// <summary>BGMを fadeDuration 秒かけて消す。</summary>
    public void StopBgm(float fadeDuration = 1f)
    {
        for (int i = 0; i < bgmSources.Length; i++)
            FadeBgmSource(i, 0f, fadeDuration);

        currentBgm = BgmId.None;
    }

    private void FadeBgmSource(int index, float targetVolume, float duration)
    {
        AudioSource source = bgmSources[index];
        bgmTargetVolumes[index] = targetVolume;

        if (duration <= 0f)
        {
            source.volume = targetVolume;
            bgmFadeSpeeds[index] = 0f;

            if (targetVolume <= 0f)
                source.Stop();

            return;
        }

        // 今の音量から目標の音量まで、ちょうど duration 秒で届く速さにする
        bgmFadeSpeeds[index] = Mathf.Abs(targetVolume - source.volume) / duration;
    }

    private float GetBgmVolume(SoundLibrary.BgmEntry entry)
    {
        return entry.volume * library.bgmVolume * library.masterVolume;
    }

    // ========================================
    // 効果音
    // ========================================

    /// <summary>効果音を鳴らす。</summary>
    public void PlaySe(SeId id)
    {
        if (library == null || !library.TryGetSe(id, out SoundLibrary.SeEntry entry))
            return;

        // 同じ音が短い間に重なりすぎないようにする（範囲攻撃で複数の敵に同時に当たったときなど）
        float now = Time.unscaledTime;

        if (lastSeTimes.TryGetValue(id, out float lastTime) &&
            now - lastTime < entry.minInterval)
        {
            return;
        }

        lastSeTimes[id] = now;

        // 鳴らし終わったものから順に使い回す
        AudioSource source = seSources[nextSeIndex];
        nextSeIndex = (nextSeIndex + 1) % seSources.Length;

        source.clip = entry.clip;
        source.volume = entry.volume * library.seVolume * library.masterVolume;
        source.pitch = 1f + Random.Range(-entry.pitchVariation, entry.pitchVariation);
        source.Play();
    }

    // ========================================
    // 共通
    // ========================================

    private AudioSource CreateSource(string sourceName)
    {
        GameObject sourceObject = new GameObject(sourceName);
        sourceObject.transform.SetParent(transform, false);

        AudioSource source = sourceObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;   // 3D空間での距離による減衰をしない（どこで鳴っても同じ大きさ）

        return source;
    }
}
