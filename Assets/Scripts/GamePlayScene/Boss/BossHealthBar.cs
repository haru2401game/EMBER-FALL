
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 画面上部に表示するボスのHPバー。
/// 毎フレームHPを確認せず、BossHealth・BossAIのイベントを受けたときだけ更新する。
/// 受けたダメージ分を遅れて減らす「残像」バーと、フェーズによる色の変化に対応する。
/// </summary>
public class BossHealthBar : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private BossAI bossAI;

    [Tooltip("表示・非表示を切り替えるパネル（HPバー全体）")]
    [SerializeField] private GameObject panel;

    [Tooltip("現在のHPを表すSlider")]
    [SerializeField] private Slider healthSlider;

    [Tooltip("ダメージの残像用Slider（任意）。healthSliderの後ろに重ねて置く")]
    [SerializeField] private Slider trailSlider;

    [Tooltip("HPバーの塗り部分（任意）。フェーズで色を変える")]
    [SerializeField] private Image fillImage;

    [SerializeField] private TMP_Text nameText;

    [Tooltip("「800 / 800」のようなHPの数値（任意）")]
    [SerializeField] private TMP_Text hpText;

    [Header("表示設定")]
    [SerializeField] private string bossName = "BOSS";
    [SerializeField] private Color phase2FillColor = new Color(0.9f, 0.15f, 0.15f);

    [Tooltip("残像バーが減り始めるまでの秒数")]
    [SerializeField, Min(0f)] private float trailDelay = 0.5f;

    [Tooltip("残像バーが減る速さ（1秒あたりに減るバーの割合）")]
    [SerializeField, Min(0.01f)] private float trailSpeed = 0.5f;

    [Tooltip("撃破後、HPバーを隠すまでの秒数")]
    [SerializeField, Min(0f)] private float hideDelayAfterDeath = 2f;

    private float targetRatio = 1f;
    private float trailStartTime;
    private float hideTime = -1f;
    private bool isSubscribed;

    // 第1フェーズのバーの色（仕切り直しで戻すため）
    private Color phase1FillColor;

    private void Awake()
    {
        SetupSlider(healthSlider);
        SetupSlider(trailSlider);

        if (nameText != null)
            nameText.text = bossName;

        if (fillImage != null)
            phase1FillColor = fillImage.color;

        // 戦闘が始まるまでは表示しない
        SetVisible(false);
    }

    private void Start()
    {
        if (bossHealth == null)
            bossHealth = FindFirstObjectByType<BossHealth>();

        if (bossAI == null && bossHealth != null)
            bossAI = bossHealth.GetComponent<BossAI>();

        if (bossHealth == null)
        {
            Debug.LogError("BossHealthBar: BossHealthが見つかりません。", this);
            enabled = false;
            return;
        }

        // 参照がそろうStartで購読する（BossHealth・BossAIのAwakeが済んでいるため）
        Subscribe();

        UpdateBar(bossHealth.CurrentHP, bossHealth.MaxHP, immediate: true);

        // すでに戦闘中なら表示する
        if (bossAI != null && bossAI.IsEngaged)
            SetVisible(true);
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Update()
    {
        // 撃破後、一定時間たったら隠す
        if (hideTime >= 0f && Time.time >= hideTime)
        {
            hideTime = -1f;
            SetVisible(false);
        }

        // 残像バーだけは時間で動かす
        if (trailSlider == null || trailSlider.value <= targetRatio)
            return;

        if (Time.time < trailStartTime)
            return;

        trailSlider.value = Mathf.MoveTowards(
            trailSlider.value,
            targetRatio,
            trailSpeed * Time.deltaTime
        );
    }

    // ========================================
    // イベントの購読
    // ========================================

    private void Subscribe()
    {
        if (isSubscribed)
            return;

        bossHealth.OnHealthChanged += HandleHealthChanged;
        bossHealth.OnDied += HandleDied;

        if (bossAI != null)
        {
            bossAI.OnEngagedChanged += HandleEngagedChanged;
            bossAI.OnPhaseChanged += HandlePhaseChanged;
        }

        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!isSubscribed)
            return;

        // ボスが先に破棄されている場合もあるため、Unityのnull判定で確認する
        if (bossHealth != null)
        {
            bossHealth.OnHealthChanged -= HandleHealthChanged;
            bossHealth.OnDied -= HandleDied;
        }

        if (bossAI != null)
        {
            bossAI.OnEngagedChanged -= HandleEngagedChanged;
            bossAI.OnPhaseChanged -= HandlePhaseChanged;
        }

        isSubscribed = false;
    }

    // ========================================
    // イベントの処理
    // ========================================

    private void HandleHealthChanged(int currentHP, int maxHP)
    {
        UpdateBar(currentHP, maxHP, immediate: false);
    }

    private void HandleEngagedChanged(bool engaged)
    {
        // 撃破後の非表示待ちの間は、表示を切り替えない
        if (hideTime >= 0f)
            return;

        SetVisible(engaged);
    }

    private void HandlePhaseChanged(BossAI.BossPhase phase)
    {
        if (fillImage == null)
            return;

        // 第2フェーズは赤、仕切り直しで第1フェーズに戻ったら元の色にする
        fillImage.color = phase == BossAI.BossPhase.Phase2
            ? phase2FillColor
            : phase1FillColor;
    }

    private void HandleDied(BossHealth _)
    {
        UpdateBar(0, bossHealth != null ? bossHealth.MaxHP : 1, immediate: false);

        hideTime = Time.time + hideDelayAfterDeath;
        Unsubscribe();
    }

    // ========================================
    // 表示
    // ========================================

    private void UpdateBar(int currentHP, int maxHP, bool immediate)
    {
        targetRatio = maxHP > 0
            ? Mathf.Clamp01((float)currentHP / maxHP)
            : 0f;

        if (healthSlider != null)
            healthSlider.value = targetRatio;

        if (hpText != null)
            hpText.text = $"{Mathf.Max(0, currentHP)} / {maxHP}";

        if (trailSlider == null)
            return;

        // HPが増えたとき（全回復など）は、残像バーもすぐに追いつかせる。
        // 残像バーは減るときにだけ遅れて動く。
        if (immediate || targetRatio >= trailSlider.value)
            trailSlider.value = targetRatio;
        else
            trailStartTime = Time.time + trailDelay;
    }

    private void SetVisible(bool visible)
    {
        if (panel != null)
            panel.SetActive(visible);
    }

    private static void SetupSlider(Slider slider)
    {
        if (slider == null)
            return;

        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.interactable = false;
        slider.value = 1f;
    }
}
