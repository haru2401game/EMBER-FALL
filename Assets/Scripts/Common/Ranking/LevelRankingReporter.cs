
using UnityEngine;

/// <summary>
/// プレイヤーがレベルアップしたときに、ランキングへ最大レベルを送るよう頼む。
/// ゲーム画面に1つ置く。PlayerStats はランキングのことを知らず、レベルアップを知らせるだけ。
/// </summary>
public class LevelRankingReporter : MonoBehaviour
{
    [Tooltip("未設定ならシーンから探す")]
    [SerializeField] private PlayerStats playerStats;

    private bool isSubscribed;

    private void Start()
    {
        // 参照先のAwakeが済んでから探して購読する
        if (playerStats == null)
            playerStats = FindFirstObjectByType<PlayerStats>();

        if (playerStats == null)
        {
            Debug.LogWarning("LevelRankingReporter: PlayerStats が見つかりません。", this);
            return;
        }

        playerStats.OnLevelUp += HandleLevelUp;
        isSubscribed = true;
    }

    private void OnDestroy()
    {
        if (isSubscribed && playerStats != null)
            playerStats.OnLevelUp -= HandleLevelUp;
    }

    private void HandleLevelUp(int level)
    {
        // 経験値をまとめて得て一度に何レベルも上がった場合は、1レベルごとに呼ばれる。
        // ライブラリは最後の値だけを送るので、ここではそのまま渡してよい
        UnityroomRanking.ReportMaxLevel(level);
    }
}
