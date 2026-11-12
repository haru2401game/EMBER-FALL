
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// カメラとプレイヤーの間にあるステージのオブジェクトを半透明にして、プレイヤーが見えるようにする。
/// ・カメラに付ける。プレイヤーの胸のあたりからカメラへ向けて細い球を飛ばし、当たったものを半透明にする
/// ・対象は「Occluder」レイヤーのオブジェクトだけ（地面などが消えないようにする）
/// ・半透明版のマテリアルに差し替え、透明度はMaterialPropertyBlockでオブジェクトごとに変える
///   （同じマテリアルを使うほかのオブジェクトまで一緒に透けないようにするため）
/// カメラの追従処理（CameraController）が位置を決めたあとに判定するよう、実行順を遅くしている。
/// </summary>
[DefaultExecutionOrder(100)]
public class CameraOcclusionFader : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    [Header("参照")]
    [Tooltip("プレイヤー。未設定ならPlayerタグのオブジェクトを探す")]
    [SerializeField] private Transform target;

    [Tooltip("元のマテリアルと半透明版の対応表")]
    [SerializeField] private OccluderFadeMaterialTable fadeMaterialTable;

    [Header("判定")]
    [Tooltip("半透明にする対象のレイヤー")]
    [SerializeField] private LayerMask occluderLayers;

    [Tooltip("プレイヤーの足元から、判定を始める高さ（胸のあたり）")]
    [SerializeField, Min(0f)] private float focusHeight = 1.2f;

    [Tooltip("判定に使う球の半径。大きいほど、プレイヤーの周りの障害物も透ける")]
    [SerializeField, Min(0.01f)] private float castRadius = 0.3f;

    [Tooltip("一度に判定できる障害物の最大数")]
    [SerializeField, Min(1)] private int maxHits = 32;

    [Header("透明度")]
    [Tooltip("遮っているときの不透明度（0 = 完全に透明、1 = 不透明）")]
    [SerializeField, Range(0f, 1f)] private float fadedAlpha = 0.3f;

    [Tooltip("透明になる・戻るまでの秒数")]
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.2f;

    /// <summary>
    /// 半透明にしている（または戻している途中の）Rendererの状態。
    /// </summary>
    private class FadeState
    {
        public Material[] originalMaterials;
        public Color[] baseColors;     // 半透明版マテリアルの元の色（透明度だけを変えるため）
        public bool[] isFadable;       // 対応表に半透明版があったマテリアルか
        public float alpha = 1f;
        public bool isOccluding;
    }

    private readonly Dictionary<Renderer, FadeState> fadeStates =
        new Dictionary<Renderer, FadeState>();

    // 毎フレームのメモリ確保をなくすため、使い回す
    private RaycastHit[] hitBuffer;
    private readonly Dictionary<Collider, Renderer[]> renderersByCollider =
        new Dictionary<Collider, Renderer[]>();
    private readonly List<Renderer> finishedRenderers = new List<Renderer>();
    private readonly HashSet<Material> warnedMaterials = new HashSet<Material>();

    // 半透明版のマテリアルが1つもないRenderer（毎フレーム調べ直さないよう覚えておく）
    private readonly HashSet<Renderer> unfadableRenderers = new HashSet<Renderer>();
    private MaterialPropertyBlock propertyBlock;

    private void Awake()
    {
        hitBuffer = new RaycastHit[maxHits];
        propertyBlock = new MaterialPropertyBlock();

        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");

            if (player != null)
                target = player.transform;
        }

        if (fadeMaterialTable == null)
        {
            Debug.LogWarning(
                "CameraOcclusionFader: 半透明マテリアルの対応表が設定されていません。" +
                "メニュー「EMBERFALL/Camera/障害物用の半透明マテリアルを生成」で作成してください。",
                this
            );
        }

        // 未設定なら「Occluder」レイヤーを使う
        if (occluderLayers.value == 0)
            occluderLayers = LayerMask.GetMask("Occluder");

        if (occluderLayers.value == 0)
        {
            Debug.LogWarning(
                "CameraOcclusionFader: 対象のレイヤー（Occluder Layers）が設定されていません。",
                this
            );
        }
    }

    private void OnDisable()
    {
        // 無効になったら、半透明にしていたものをすべて元に戻す
        foreach (KeyValuePair<Renderer, FadeState> pair in fadeStates)
        {
            if (pair.Key != null)
                Restore(pair.Key, pair.Value);
        }

        fadeStates.Clear();
    }

    private void LateUpdate()
    {
        if (target == null || fadeMaterialTable == null)
            return;

        foreach (FadeState state in fadeStates.Values)
            state.isOccluding = false;

        FindOccluders();
        UpdateFades();
    }

    // ========================================
    // 遮っているオブジェクトを探す
    // ========================================

    private void FindOccluders()
    {
        Vector3 origin = target.position + Vector3.up * focusHeight;
        Vector3 toCamera = transform.position - origin;
        float distance = toCamera.magnitude;

        if (distance < 0.01f)
            return;

        int hitCount = Physics.SphereCastNonAlloc(
            origin,
            castRadius,
            toCamera / distance,
            hitBuffer,
            distance,
            occluderLayers,
            QueryTriggerInteraction.Ignore
        );

        for (int i = 0; i < hitCount; i++)
        {
            Collider hitCollider = hitBuffer[i].collider;

            if (hitCollider == null)
                continue;

            foreach (Renderer occluder in GetRenderers(hitCollider))
            {
                if (occluder == null)
                    continue;

                FadeState state = GetOrCreateState(occluder);

                if (state != null)
                    state.isOccluding = true;
            }
        }
    }

    /// <summary>
    /// Colliderに対応するRendererを取得する（毎回探さないよう、結果を覚えておく）。
    /// 当たり判定が見た目と別のオブジェクトに付いている場合もあるので、子と親の両方から探す。
    /// </summary>
    private Renderer[] GetRenderers(Collider hitCollider)
    {
        if (renderersByCollider.TryGetValue(hitCollider, out Renderer[] cached))
            return cached;

        Renderer[] found = hitCollider.GetComponentsInChildren<Renderer>();

        if (found.Length == 0 && hitCollider.transform.parent != null)
            found = hitCollider.transform.parent.GetComponentsInChildren<Renderer>();

        renderersByCollider[hitCollider] = found;
        return found;
    }

    // ========================================
    // 透明度の更新
    // ========================================

    private void UpdateFades()
    {
        float step = (1f - fadedAlpha) / fadeDuration * Time.unscaledDeltaTime;
        finishedRenderers.Clear();

        foreach (KeyValuePair<Renderer, FadeState> pair in fadeStates)
        {
            Renderer occluder = pair.Key;
            FadeState state = pair.Value;

            // ボスの撃破などで削除されたもの
            if (occluder == null)
            {
                finishedRenderers.Add(occluder);
                continue;
            }

            float targetAlpha = state.isOccluding ? fadedAlpha : 1f;
            state.alpha = Mathf.MoveTowards(state.alpha, targetAlpha, step);

            // 完全に不透明に戻ったら、元のマテリアルに戻す
            if (!state.isOccluding && state.alpha >= 1f)
            {
                Restore(occluder, state);
                finishedRenderers.Add(occluder);
                continue;
            }

            ApplyAlpha(occluder, state);
        }

        foreach (Renderer finished in finishedRenderers)
            fadeStates.Remove(finished);
    }

    /// <summary>
    /// 状態を取得する。初めて遮ったものなら、半透明版のマテリアルに差し替える。
    /// 半透明版が1つもない場合は、差し替えずにnullを返す。
    /// </summary>
    private FadeState GetOrCreateState(Renderer occluder)
    {
        if (fadeStates.TryGetValue(occluder, out FadeState existing))
            return existing;

        if (unfadableRenderers.Contains(occluder))
            return null;

        Material[] originals = occluder.sharedMaterials;
        Material[] swapped = new Material[originals.Length];
        Color[] colors = new Color[originals.Length];
        bool[] fadable = new bool[originals.Length];
        bool hasAnyFadable = false;

        for (int i = 0; i < originals.Length; i++)
        {
            swapped[i] = originals[i];

            if (fadeMaterialTable.TryGetFadedMaterial(originals[i], out Material faded))
            {
                swapped[i] = faded;
                colors[i] = faded.HasProperty(BaseColorId) ? faded.GetColor(BaseColorId) : Color.white;
                fadable[i] = true;
                hasAnyFadable = true;
            }
            else
            {
                WarnMissingMaterial(originals[i]);
            }
        }

        if (!hasAnyFadable)
        {
            unfadableRenderers.Add(occluder);
            return null;
        }

        occluder.sharedMaterials = swapped;

        FadeState state = new FadeState
        {
            originalMaterials = originals,
            baseColors = colors,
            isFadable = fadable
        };

        fadeStates.Add(occluder, state);
        return state;
    }

    /// <summary>
    /// 透明度を、このRendererのマテリアルごとに反映する。
    /// マテリアル自体は変更しないので、同じマテリアルを使うほかのオブジェクトには影響しない。
    /// </summary>
    private void ApplyAlpha(Renderer occluder, FadeState state)
    {
        for (int i = 0; i < state.isFadable.Length; i++)
        {
            if (!state.isFadable[i])
                continue;

            Color color = state.baseColors[i];
            color.a *= state.alpha;

            occluder.GetPropertyBlock(propertyBlock, i);
            propertyBlock.SetColor(BaseColorId, color);
            occluder.SetPropertyBlock(propertyBlock, i);
        }
    }

    /// <summary>
    /// 元のマテリアルに戻し、透明度の上書きを消す。
    /// </summary>
    private void Restore(Renderer occluder, FadeState state)
    {
        occluder.sharedMaterials = state.originalMaterials;

        propertyBlock.Clear();

        for (int i = 0; i < state.originalMaterials.Length; i++)
            occluder.SetPropertyBlock(propertyBlock, i);
    }

    private void WarnMissingMaterial(Material material)
    {
        if (material == null || !warnedMaterials.Add(material))
            return;

        Debug.LogWarning(
            $"CameraOcclusionFader: 「{material.name}」の半透明版がありません。" +
            "メニュー「EMBERFALL/Camera/障害物用の半透明マテリアルを生成」を実行し直してください。",
            this
        );
    }

    private void OnDrawGizmosSelected()
    {
        if (target == null)
            return;

        Vector3 origin = target.position + Vector3.up * focusHeight;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin, transform.position);
        Gizmos.DrawWireSphere(origin, castRadius);
    }
}
