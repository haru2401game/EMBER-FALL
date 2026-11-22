
using UnityEngine;

/// <summary>
/// 戦闘中の出来事に合わせて、効果音とBGMの切り替えを AudioManager に依頼する。
/// CombatFeedback（ヒットストップ・カメラの揺れ）と同じく、各クラスのイベントを受け取るだけにして、
/// プレイヤーや敵・ボスのクラスは音のことを知らないようにしている。
/// </summary>
public class BattleSoundFeedback : MonoBehaviour
{
    [Header("参照（未設定ならシーンから探す）")]
    [SerializeField] private PlayerStateController playerState;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private BossAI bossAI;
    [SerializeField] private BossHealth bossHealth;

    [Header("BGM")]
    [Tooltip("ボスが戦闘を始めたときに流すBGM")]
    [SerializeField] private BgmId bossBgm = BgmId.Boss;

    [Tooltip("ボスが戦闘をやめた（初期位置に戻った）ときに戻すBGM")]
    [SerializeField] private BgmId fieldBgm = BgmId.Field;

    [SerializeField, Min(0f)] private float bgmFadeDuration = 1f;

    [Tooltip("ボスを倒したときに、BGMを消す秒数")]
    [SerializeField, Min(0f)] private float defeatBgmFadeDuration = 0.5f;

    private bool isSubscribed;
    private bool isBossDefeated;

    private void Start()
    {
        // 参照先のAwakeが済んでから探して購読する
        if (playerState == null)
            playerState = FindFirstObjectByType<PlayerStateController>();

        if (playerCombat == null)
            playerCombat = FindFirstObjectByType<PlayerCombat>();

        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (bossAI == null)
            bossAI = FindFirstObjectByType<BossAI>();

        if (bossHealth == null)
            bossHealth = FindFirstObjectByType<BossHealth>();

        Subscribe();
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Subscribe()
    {
        if (isSubscribed)
            return;

        if (playerState != null)
            playerState.OnAttackSwing += HandlePlayerSwing;

        if (playerCombat != null)
            playerCombat.OnHitTarget += HandlePlayerHit;

        if (playerHealth != null)
            playerHealth.OnDamaged += HandlePlayerDamaged;

        if (bossAI != null)
        {
            bossAI.OnEngagedChanged += HandleBossEngagedChanged;
            bossAI.OnAttackImpact += HandleBossAttackImpact;
        }

        if (bossHealth != null)
            bossHealth.OnDied += HandleBossDefeated;

        EnemyHealth.AnyEnemyDied += HandleEnemyDied;

        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!isSubscribed)
            return;

        // 相手が先に削除されている場合もあるため、Unityのnull判定で確認する
        if (playerState != null)
            playerState.OnAttackSwing -= HandlePlayerSwing;

        if (playerCombat != null)
            playerCombat.OnHitTarget -= HandlePlayerHit;

        if (playerHealth != null)
            playerHealth.OnDamaged -= HandlePlayerDamaged;

        if (bossAI != null)
        {
            bossAI.OnEngagedChanged -= HandleBossEngagedChanged;
            bossAI.OnAttackImpact -= HandleBossAttackImpact;
        }

        if (bossHealth != null)
            bossHealth.OnDied -= HandleBossDefeated;

        // staticイベントは、解除しないとシーンが変わっても呼ばれ続けてしまう
        EnemyHealth.AnyEnemyDied -= HandleEnemyDied;

        isSubscribed = false;
    }

    // ========================================
    // イベントの受け取り
    // ========================================

    private void HandlePlayerSwing()
    {
        PlaySe(SeId.PlayerSwing);
    }

    private void HandlePlayerHit(IDamageable target, bool killed)
    {
        PlaySe(SeId.Hit);
    }

    private void HandlePlayerDamaged(int damage)
    {
        PlaySe(SeId.PlayerDamage);
    }

    private void HandleEnemyDied(EnemyHealth enemy)
    {
        PlaySe(SeId.EnemyDeath);
    }

    private void HandleBossAttackImpact(BossAI.AttackType attackType, Vector3 position)
    {
        PlaySe(SeId.BossImpact);
    }

    private void HandleBossEngagedChanged(bool engaged)
    {
        // 倒したあとに「戦闘終了」が届いても、フィールドのBGMに戻さない
        if (isBossDefeated)
            return;

        AudioManager audioManager = AudioManager.Instance;

        if (audioManager != null)
            audioManager.PlayBgm(engaged ? bossBgm : fieldBgm, bgmFadeDuration);
    }

    private void HandleBossDefeated(BossHealth boss)
    {
        isBossDefeated = true;

        PlaySe(SeId.BossDefeat);

        // 撃破の音を聞かせるため、BGMはすぐに消す（リザルト画面で次のBGMが始まる）
        AudioManager audioManager = AudioManager.Instance;

        if (audioManager != null)
            audioManager.StopBgm(defeatBgmFadeDuration);
    }

    private static void PlaySe(SeId id)
    {
        AudioManager audioManager = AudioManager.Instance;

        if (audioManager != null)
            audioManager.PlaySe(id);
    }
}
