
using UnityEngine;

/// <summary>
/// カメラを揺らす。Main Camera（CameraRootの子）に付ける。
/// 親のCameraRootが追従を担当するので、このスクリプトは子のずれ（位置と角度）だけを動かし、追従の処理とぶつからない。
///
/// 揺れ方は「トラウマ方式」：揺れの強さ（トラウマ、0〜1）を貯めて時間とともに減らし、強さの2乗で揺らす。
/// 小さな衝撃は控えめに、大きな衝撃は派手になり、衝撃が重なっても自然につながる。
/// 揺れの形はパーリンノイズ（なめらかに変化する乱数）で作り、ガタガタではなくグラグラと揺らす。
/// ヒットストップで時間が止まっていても揺れるよう、実時間で処理する。
/// </summary>
[DefaultExecutionOrder(50)]
public class CameraShaker : MonoBehaviour
{
    [Header("設定")]
    [Tooltip("オフにするとカメラを揺らさない（画面の揺れが苦手な人向け）")]
    [SerializeField] private bool enableShake = true;

    [Header("揺れの大きさ（強さ1のとき）")]
    [Tooltip("位置のずれの最大値（m）")]
    [SerializeField, Min(0f)] private float maxOffset = 0.5f;

    [Tooltip("角度のずれの最大値（度）")]
    [SerializeField, Min(0f)] private float maxAngle = 4f;

    [Header("揺れの速さ")]
    [Tooltip("揺れの細かさ。大きいほど速く揺れる")]
    [SerializeField, Min(0.1f)] private float frequency = 22f;

    [Tooltip("揺れの強さが1秒あたりに減る量")]
    [SerializeField, Min(0.01f)] private float decayPerSecond = 1.6f;

    private Vector3 baseLocalPosition;
    private Quaternion baseLocalRotation;

    private float trauma;
    private float sustainEndTime;

    // パーリンノイズの読み取り位置を軸ごとにずらし、軸ごとに違う揺れ方にする
    private float noiseSeed;

    public bool EnableShake
    {
        get => enableShake;
        set
        {
            enableShake = value;

            if (!enableShake)
                ResetShake();
        }
    }

    private void Awake()
    {
        baseLocalPosition = transform.localPosition;
        baseLocalRotation = transform.localRotation;
        noiseSeed = Random.Range(0f, 100f);
    }

    private void OnDisable()
    {
        ResetShake();
    }

    /// <summary>
    /// カメラを揺らす。
    /// </summary>
    /// <param name="strength">揺れの強さ（0〜1）</param>
    /// <param name="sustainDuration">この秒数のあいだ、強さを保ってから減らし始める</param>
    public void Shake(float strength, float sustainDuration = 0f)
    {
        if (!enableShake || strength <= 0f)
            return;

        trauma = Mathf.Clamp01(Mathf.Max(trauma, strength));

        if (sustainDuration > 0f)
            sustainEndTime = Mathf.Max(sustainEndTime, Time.unscaledTime + sustainDuration);
    }

    /// <summary>
    /// 衝撃の場所からの距離に応じて弱めながら、カメラを揺らす。
    /// </summary>
    /// <param name="strength">衝撃の場所にいるときの揺れの強さ（0〜1）</param>
    /// <param name="position">衝撃の場所</param>
    /// <param name="radius">この距離より遠いと揺れない（m）</param>
    public void ShakeAt(float strength, Vector3 position, float radius, float sustainDuration = 0f)
    {
        if (radius <= 0f)
            return;

        float distance = Vector3.Distance(transform.position, position);
        float falloff = 1f - Mathf.Clamp01(distance / radius);

        Shake(strength * falloff, sustainDuration);
    }

    private void LateUpdate()
    {
        if (trauma <= 0f)
            return;

        float now = Time.unscaledTime;

        // 強さを保つ時間が過ぎたら、だんだん弱める
        if (now >= sustainEndTime)
            trauma = Mathf.Max(0f, trauma - decayPerSecond * Time.unscaledDeltaTime);

        if (trauma <= 0f)
        {
            ResetShake();
            return;
        }

        // 強さの2乗で揺らす（小さな衝撃は控えめ、大きな衝撃は派手に）
        float shake = trauma * trauma;
        float t = now * frequency;

        Vector3 offset = new Vector3(
            Noise(t, 0f),
            Noise(t, 1f),
            Noise(t, 2f) * 0.5f
        ) * (maxOffset * shake);

        Vector3 angles = new Vector3(
            Noise(t, 3f),
            Noise(t, 4f),
            Noise(t, 5f)
        ) * (maxAngle * shake);

        transform.localPosition = baseLocalPosition + offset;
        transform.localRotation = baseLocalRotation * Quaternion.Euler(angles);
    }

    /// <summary>
    /// -1〜1のなめらかな乱数を返す。
    /// </summary>
    private float Noise(float t, float axis)
    {
        return Mathf.PerlinNoise(t, noiseSeed + axis * 10f) * 2f - 1f;
    }

    private void ResetShake()
    {
        trauma = 0f;
        sustainEndTime = 0f;
        transform.localPosition = baseLocalPosition;
        transform.localRotation = baseLocalRotation;
    }
}
