
/// <summary>
/// クリア時の結果を、ゲームシーンからリザルトシーンへ受け渡す。
/// シーンをまたいで値を持つため static にしている。
/// </summary>
public static class GameResult
{
    public static bool HasResult { get; private set; }
    public static float ClearTimeSeconds { get; private set; }
    public static int EnemiesDefeated { get; private set; }
    public static int PlayerLevel { get; private set; }

    public static void Set(float clearTimeSeconds, int enemiesDefeated, int playerLevel)
    {
        ClearTimeSeconds = clearTimeSeconds;
        EnemiesDefeated = enemiesDefeated;
        PlayerLevel = playerLevel;
        HasResult = true;
    }

    public static void Clear()
    {
        ClearTimeSeconds = 0f;
        EnemiesDefeated = 0;
        PlayerLevel = 0;
        HasResult = false;
    }

    /// <summary>
    /// 秒数を「時:分:秒」または「分:秒」の文字列にする。
    /// </summary>
    public static string FormatTime(float seconds)
    {
        int total = UnityEngine.Mathf.Max(0, UnityEngine.Mathf.FloorToInt(seconds));
        int hours = total / 3600;
        int minutes = total % 3600 / 60;
        int secs = total % 60;

        return hours > 0
            ? $"{hours}:{minutes:00}:{secs:00}"
            : $"{minutes:00}:{secs:00}";
    }
}
