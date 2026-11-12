
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// タイトル画面の演出。
/// ・登場：カメラが寄る → 左のパネルが出る → ロゴが縮みながら現れて光る → ボタンが順番に出る
/// ・待機：ロゴがゆっくり上下に揺れて、少しだけ大きさが変わる。カメラもわずかに揺れる
/// ・退場：ボタンが押されたら、ロゴとボタンを消しながらフェードにつなげる
///
/// 登場演出は「開始からの経過時間 → 各UIの状態」を計算する関数として書いている。
/// そのため、スキップは経過時間を最後まで進めるだけで、途中の状態が残ることがない。
/// 登場演出が終わるまでは、パネルのCanvasGroupでボタンを押せないようにする。
/// </summary>
public class TitleIntroSequence : MonoBehaviour
{
    private enum Phase
    {
        Intro,
        Idle,
        Exit
    }

    [Header("参照")]
    [Tooltip("寄っていくカメラ。未設定なら Main Camera を使う")]
    [SerializeField] private Transform cameraTransform;

    [Tooltip("ロゴとボタンをまとめている左のパネル")]
    [SerializeField] private RectTransform panel;

    [SerializeField] private RectTransform logo;

    [Tooltip("上から順番に表示するボタン")]
    [SerializeField] private RectTransform[] buttons;

    [Tooltip("火の粉のパーティクル（任意）")]
    [SerializeField] private ParticleSystem embers;

    [Header("スキップ")]
    [Tooltip("登場演出中に何かキーやクリックを押したら、演出を飛ばす")]
    [SerializeField] private bool allowSkip = true;

    [Header("カメラ")]
    [Tooltip("開始時に、最終位置からどれだけ後ろに下がっているか")]
    [SerializeField] private float cameraStartBack = 3f;

    [Tooltip("開始時に、最終位置からどれだけ上にあるか")]
    [SerializeField] private float cameraStartUp = 0.6f;

    [SerializeField, Min(0.01f)] private float cameraDuration = 2.6f;

    [Tooltip("待機中にカメラがゆっくり揺れる幅。0で揺らさない")]
    [SerializeField, Min(0f)] private float cameraSwayAmount = 0.05f;

    [SerializeField, Min(0.1f)] private float cameraSwayPeriod = 7f;

    [Header("パネル")]
    [SerializeField, Min(0f)] private float panelDelay = 0.1f;
    [SerializeField, Min(0.01f)] private float panelDuration = 0.6f;

    [Header("ロゴ：登場")]
    [SerializeField, Min(0f)] private float logoDelay = 0.5f;
    [SerializeField, Min(0.01f)] private float logoDuration = 0.9f;

    [Tooltip("登場開始時の大きさ。ここから1倍まで縮みながら現れる")]
    [SerializeField, Min(0.01f)] private float logoStartScale = 1.25f;

    [Header("ロゴ：光")]
    [Tooltip("ロゴが出きった瞬間に、ロゴの残像が広がりながら消える")]
    [SerializeField, Min(0.01f)] private float flashDuration = 0.6f;

    [SerializeField, Min(1f)] private float flashScale = 1.35f;

    [SerializeField] private Color flashColor = new Color(1f, 0.75f, 0.4f, 0.8f);

    [Tooltip("光ったときに、ロゴ本体が一瞬だけ大きくなる割合")]
    [SerializeField, Min(0f)] private float logoPunch = 0.06f;

    [Header("ロゴ：待機中")]
    [Tooltip("上下に揺れる幅（UIの座標）")]
    [SerializeField, Min(0f)] private float logoFloatAmount = 8f;

    [SerializeField, Min(0.1f)] private float logoFloatPeriod = 3.2f;

    [Tooltip("大きさが変わる割合")]
    [SerializeField, Min(0f)] private float logoBreathAmount = 0.015f;

    [Header("ボタン")]
    [SerializeField, Min(0f)] private float buttonDelay = 1.6f;

    [Tooltip("次のボタンを出し始めるまでの間隔")]
    [SerializeField, Min(0f)] private float buttonInterval = 0.15f;

    [SerializeField, Min(0.01f)] private float buttonDuration = 0.45f;

    [Tooltip("どれだけ下からずらして表示するか（UIの座標）")]
    [SerializeField] private float buttonOffsetY = -40f;

    [Header("退場")]
    [SerializeField, Min(0.01f)] private float exitDuration = 0.5f;

    [Tooltip("退場時に、ロゴがどれだけ大きくなりながら消えるか")]
    [SerializeField, Min(0f)] private float exitLogoGrow = 0.1f;

    // 読み込み直後など、1フレームが極端に長いときに演出が飛ばないようにする上限
    private const float MaxDeltaTime = 1f / 30f;

    private Phase phase = Phase.Intro;
    private float introTime;
    private float idleTime;
    private float exitTime;

    private CanvasGroup panelGroup;
    private CanvasGroup logoGroup;
    private CanvasGroup[] buttonGroups;
    private Image flashImage;

    // シーンに配置した状態（＝演出の最終状態）
    private Vector3 cameraEndPosition;
    private Vector2 logoBasePosition;
    private Vector3 logoBaseScale;
    private Vector2[] buttonBasePositions;

    /// <summary>登場演出が終わって、ボタンを押せる状態になったか。</summary>
    public bool IsReady => phase == Phase.Idle;

    /// <summary>登場演出全体の長さ。</summary>
    private float IntroDuration
    {
        get
        {
            float buttonsEnd = buttonDelay +
                               buttonInterval * Mathf.Max(0, ButtonCount - 1) +
                               buttonDuration;

            float logoEnd = logoDelay + logoDuration + flashDuration;

            return Mathf.Max(cameraDuration, panelDelay + panelDuration, logoEnd, buttonsEnd);
        }
    }

    private int ButtonCount => buttons != null ? buttons.Length : 0;

    private void Awake()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (cameraTransform != null)
            cameraEndPosition = cameraTransform.position;

        if (panel != null)
            panelGroup = GetOrAddCanvasGroup(panel);

        if (logo != null)
        {
            logoGroup = GetOrAddCanvasGroup(logo);
            logoBasePosition = logo.anchoredPosition;
            logoBaseScale = logo.localScale;
            flashImage = CreateFlashImage(logo);
        }

        buttonGroups = new CanvasGroup[ButtonCount];
        buttonBasePositions = new Vector2[ButtonCount];

        for (int i = 0; i < ButtonCount; i++)
        {
            if (buttons[i] == null)
                continue;

            buttonGroups[i] = GetOrAddCanvasGroup(buttons[i]);
            buttonBasePositions[i] = buttons[i].anchoredPosition;
        }

        // 登場演出が終わるまでは、ボタンを押せないようにする
        SetInputEnabled(false);

        // 最初のフレームから演出の開始状態にしておく（一瞬だけ最終状態が見えないように）
        ApplyIntro(0f);
    }

    private void Start()
    {
        if (embers != null && !embers.isPlaying)
            embers.Play();
    }

    private void Update()
    {
        float deltaTime = Mathf.Min(Time.unscaledDeltaTime, MaxDeltaTime);

        switch (phase)
        {
            case Phase.Intro:
                UpdateIntro(deltaTime);
                break;

            case Phase.Idle:
                idleTime += deltaTime;
                ApplyIdle(idleTime);
                break;

            case Phase.Exit:
                exitTime += deltaTime;
                ApplyExit(exitTime);
                break;
        }
    }

    // ========================================
    // 登場
    // ========================================

    private void UpdateIntro(float deltaTime)
    {
        introTime += deltaTime;

        // 何か押されたら、経過時間を最後まで進める
        // （このプロジェクトは旧Input Managerも有効にしている）
        if (allowSkip && Input.anyKeyDown)
            introTime = IntroDuration;

        ApplyIntro(introTime);

        if (introTime >= IntroDuration)
            FinishIntro();
    }

    /// <summary>
    /// 登場演出の経過時間から、カメラ・パネル・ロゴ・ボタンの状態を決める。
    /// </summary>
    private void ApplyIntro(float time)
    {
        // カメラ：後ろの少し上から、最終位置まで寄る
        if (cameraTransform != null)
        {
            float t = EaseOutCubic(Progress(time, 0f, cameraDuration));
            Vector3 startOffset = -cameraTransform.forward * cameraStartBack +
                                  Vector3.up * cameraStartUp;
            cameraTransform.position = cameraEndPosition + startOffset * (1f - t);
        }

        // パネル
        if (panelGroup != null)
            panelGroup.alpha = Progress(time, panelDelay, panelDuration);

        // ロゴ：大きい状態から縮みながら現れる → 光る
        if (logo != null)
        {
            float appear = EaseOutCubic(Progress(time, logoDelay, logoDuration));

            logoGroup.alpha = appear;

            float flash = Progress(time, logoDelay + logoDuration, flashDuration);

            // 光った瞬間に一瞬だけ大きくなり、すぐ戻る
            float punch = flash > 0f && flash < 1f
                ? Mathf.Sin(flash * Mathf.PI) * logoPunch
                : 0f;

            float scale = Mathf.Lerp(logoStartScale, 1f, appear) + punch;
            logo.localScale = logoBaseScale * scale;
            logo.anchoredPosition = logoBasePosition;

            ApplyFlash(flash);
        }

        // ボタン：上から順番に、下からずらして表示する
        for (int i = 0; i < ButtonCount; i++)
        {
            if (buttons[i] == null)
                continue;

            float t = EaseOutCubic(
                Progress(time, buttonDelay + buttonInterval * i, buttonDuration)
            );

            buttonGroups[i].alpha = t;
            buttons[i].anchoredPosition =
                buttonBasePositions[i] + new Vector2(0f, buttonOffsetY * (1f - t));
        }
    }

    /// <summary>
    /// ロゴの残像を、広がりながら消えるように表示する。
    /// </summary>
    private void ApplyFlash(float progress)
    {
        if (flashImage == null)
            return;

        bool visible = progress > 0f && progress < 1f;
        flashImage.enabled = visible;

        if (!visible)
            return;

        float t = EaseOutCubic(progress);

        Color color = flashColor;
        color.a *= 1f - t;
        flashImage.color = color;

        flashImage.rectTransform.localScale =
            logoBaseScale * Mathf.Lerp(1f, flashScale, t);
    }

    private void FinishIntro()
    {
        phase = Phase.Idle;
        idleTime = 0f;

        ApplyIntro(IntroDuration);
        SetInputEnabled(true);
    }

    // ========================================
    // 待機
    // ========================================

    /// <summary>
    /// 待機中のゆっくりした動き。
    /// どれも sin(0) = 0 から始まるので、登場演出の最終状態から途切れずにつながる。
    /// </summary>
    private void ApplyIdle(float time)
    {
        if (logo != null)
        {
            float wave = Mathf.Sin(time * Mathf.PI * 2f / logoFloatPeriod);

            logo.anchoredPosition = logoBasePosition + new Vector2(0f, wave * logoFloatAmount);

            // 上下の揺れとずらして、大きさは半分の速さで変える
            float breath = Mathf.Sin(time * Mathf.PI / logoFloatPeriod);
            logo.localScale = logoBaseScale * (1f + breath * logoBreathAmount);
        }

        if (cameraTransform != null && cameraSwayAmount > 0f)
        {
            float phaseTime = time * Mathf.PI * 2f / cameraSwayPeriod;

            // 横と縦で周期をずらして、単調な往復に見えないようにする
            Vector3 sway =
                cameraTransform.right * Mathf.Sin(phaseTime) * cameraSwayAmount +
                Vector3.up * Mathf.Sin(phaseTime * 0.7f) * cameraSwayAmount * 0.5f;

            cameraTransform.position = cameraEndPosition + sway;
        }
    }

    // ========================================
    // 退場
    // ========================================

    /// <summary>
    /// ボタンが押されたときに呼ぶ。ボタンを押せなくして、ロゴとボタンを消していく。
    /// 画面を暗くする処理は SceneFader が同時に行う。
    /// </summary>
    public void PlayExit()
    {
        if (phase == Phase.Exit)
            return;

        // 登場演出の途中で呼ばれた場合も、最終状態にそろえてから消す
        if (phase == Phase.Intro)
            ApplyIntro(IntroDuration);

        phase = Phase.Exit;
        exitTime = 0f;

        SetInputEnabled(false);
    }

    private void ApplyExit(float time)
    {
        float t = EaseOutCubic(Progress(time, 0f, exitDuration));

        if (panelGroup != null)
            panelGroup.alpha = 1f - t;

        if (logo != null)
            logo.localScale = logoBaseScale * (1f + exitLogoGrow * t);
    }

    // ========================================
    // 共通
    // ========================================

    private void SetInputEnabled(bool isEnabled)
    {
        if (panelGroup != null)
        {
            panelGroup.interactable = isEnabled;
            panelGroup.blocksRaycasts = isEnabled;
        }
        else
        {
            // パネルが未設定のときは、ボタンごとに止める
            for (int i = 0; i < ButtonCount; i++)
            {
                if (buttonGroups[i] == null)
                    continue;

                buttonGroups[i].interactable = isEnabled;
                buttonGroups[i].blocksRaycasts = isEnabled;
            }
        }
    }

    /// <summary>
    /// ロゴと同じ画像の残像を、ロゴのすぐ後ろに作る。
    /// </summary>
    private static Image CreateFlashImage(RectTransform source)
    {
        Image sourceImage = source.GetComponent<Image>();

        if (sourceImage == null || sourceImage.sprite == null)
            return null;

        GameObject flashObject = new GameObject("LogoFlash", typeof(RectTransform), typeof(Image));
        RectTransform rect = flashObject.GetComponent<RectTransform>();

        rect.SetParent(source.parent, false);
        rect.SetSiblingIndex(source.GetSiblingIndex());   // ロゴの後ろに描く

        rect.anchorMin = source.anchorMin;
        rect.anchorMax = source.anchorMax;
        rect.pivot = source.pivot;
        rect.anchoredPosition = source.anchoredPosition;
        rect.sizeDelta = source.sizeDelta;

        Image image = flashObject.GetComponent<Image>();
        image.sprite = sourceImage.sprite;
        image.preserveAspect = sourceImage.preserveAspect;
        image.raycastTarget = false;
        image.enabled = false;

        return image;
    }

    private static CanvasGroup GetOrAddCanvasGroup(Component target)
    {
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        return group != null ? group : target.gameObject.AddComponent<CanvasGroup>();
    }

    /// <summary>
    /// delay秒後から duration秒かけて 0→1 に進む値。
    /// </summary>
    private static float Progress(float time, float delay, float duration)
    {
        return Mathf.Clamp01((time - delay) / duration);
    }

    private static float EaseOutCubic(float t)
    {
        float inv = 1f - t;
        return 1f - inv * inv * inv;
    }
}
