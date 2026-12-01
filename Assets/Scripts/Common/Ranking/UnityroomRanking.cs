
using unityroom.Api;
using UnityEngine;

/// <summary>
/// unityroom のランキングにスコアを送る窓口。
/// unityroom のライブラリを直接呼ぶのはこのクラスだけにして、
/// ほかのクラスは「レベルを送って」と頼むだけにする（ライブラリを差し替えても、ここだけ直せばよい）。
///
/// ・ランキング：プレイヤーの最大レベル（ボードNo.1、記録方法は「常に記録」）
/// ・NEW GAME でセーブデータを消したときはレベル1を送り、ランキングの記録も1に戻す
/// ・送信の間隔はライブラリが管理する（短い間に何度送っても、最後の値だけが間隔をおいて送られる）
/// ・エディタで実行した場合、ライブラリはサーバーに送らず、ログを表示するだけ
/// </summary>
public static class UnityroomRanking
{
    // unityroom のスコアボード設定と合わせる
    private const int MaxLevelBoardNo = 1;
    private const ScoreboardWriteMode MaxLevelWriteMode = ScoreboardWriteMode.Always;

    /// <summary>
    /// プレイヤーの最大レベルを送る。
    /// </summary>
    public static void ReportMaxLevel(int level)
    {
        // UnityroomApiClient はタイトルシーンに置いてあり、シーンをまたいで残る。
        // エディタでゲーム画面から直接再生した場合などは存在しないので、エラーを出さずに送信をやめる
        // （ライブラリの Instance は、見つからないとエラーログを出すため、先に自分で確認する）
        UnityroomApiClient client = Object.FindFirstObjectByType<UnityroomApiClient>();

        if (client == null)
        {
            GameLog.Log($"[Ranking] UnityroomApiClient がないため、レベル{level}を送信しませんでした。");
            return;
        }

        client.SendScore(MaxLevelBoardNo, Mathf.Max(1, level), MaxLevelWriteMode);
    }
}
