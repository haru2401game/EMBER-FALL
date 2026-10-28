
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 画面上部に表示するボスのHPバー。
/// 毎フレームHPを確認せず、BossAI・EnemyHealthのイベントを受けて更新する。
/// 受けたダメージ分を遅れて減らす「ダメージ残像」バーにも対応する。
/// </summary>
public class BossHealthBarUI : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private BossAI boss;

    [Tooltip("表示・非表示を切り替えるパネル")]
    [SerializeField] private GameObject panel;

    [SerializeField] private Slider healthSlider;

    [Tooltip("ダメージ残像用のSlider（任意）。healthSliderの後ろに置く")]
    [SerializeField] private Slider trailSlider;

    [SerializeField] private TMP_Text nameText;

    [Tooltip("フェーズで色を変えるFill画像（任意）")]
    [SerializeField] private Image fillImage;

    [Header("表示設定")]
    [SerializeField] private string bossName = "BOSS";
    [SerializeField] private Color phase2FillColor = new Color(0.9f, 0.2f, 0.2f);

    [Tooltip("ダメージ残像が減り始めるまでの秒数")]
    [SerializeField, Min(0f)] private float trailDelay = 0.4f;

    [Tooltip("ダメージ残像が減る速さ（1秒あたりのバー割合）")]
    [SerializeField, Min(0.01f)] private float trailSpeed = 0.6f;

    private float targetRatio = 1f;
    private float trailDelayEndTime;

    private void Awake()
    {
        SetupSlider(healthSlider);
        SetupSlider(trailSlider);

        if (nameText != null)
            nameText.text = bossName;

        // 戦闘開始までは表示しない
        if (panel != null)
            panel.SetActive(false);
    }

    private void Start()
    {
        // イベントの購読はBossAIの初期化が済んだStartで行う
        if (boss == null)
        {
            Debug.LogError("BossHealthBarUI: BossAIが設定されていません。", this);
            enabled = false;
            return;
        }

        boss.OnBattleStarted += HandleBattleStarted;
        boss.OnPhaseChanged += HandlePhaseChanged;

        if (boss.Health != null)
            boss.Health.OnHealthChanged += HandleHealthChanged;
    }

    private void OnDestroy()
    {
        if (boss == null)
            return;

        boss.OnBattleStarted -= HandleBattleStarted;
        boss.OnPhaseChanged -= HandlePhaseChanged;

        if (boss.Health != null)
            boss.Health.OnHealthChanged -= HandleHealthChanged;
    }

    private void Update()
    {
        // ダメージ残像だけは時間で動かす
        if (trailSlider == null || trailSlider.value <= targetRatio)
            return;

        if (Time.time < trailDelayEndTime)
            return;

        trailSlider.value = Mathf.MoveTowards(
            trailSlider.value,
            targetRatio,
            trailSpeed * Time.deltaTime
        );
    }

    private void HandleBattleStarted()
    {
        if (panel != null)
            panel.SetActive(true);

        if (boss.Health != null)
            SetRatio(boss.Health.CurrentHP, boss.Health.MaxHP, immediate: true);
    }

    private void HandleHealthChanged(int currentHP, int maxHP)
    {
        SetRatio(currentHP, maxHP, immediate: false);
    }

    private void HandlePhaseChanged(int phase)
    {
        if (phase >= 2 && fillImage != null)
            fillImage.color = phase2FillColor;
    }

    private void SetRatio(int currentHP, int maxHP, bool immediate)
    {
        targetRatio = maxHP > 0 ? Mathf.Clamp01((float)currentHP / maxHP) : 0f;

        if (healthSlider != null)
            healthSlider.value = targetRatio;

        if (trailSlider != null)
        {
            if (immediate)
                trailSlider.value = targetRatio;
            else
                trailDelayEndTime = Time.time + trailDelay;
        }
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
