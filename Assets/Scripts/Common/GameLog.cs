
using System.Diagnostics;

/// <summary>
/// 開発中だけ出す情報ログ。
/// [Conditional] を付けているため、UNITY_EDITOR と DEVELOPMENT_BUILD のどちらでもない
/// 本番ビルドでは、呼び出しそのもの（引数の文字列を組み立てる処理も含む）がコンパイル時に取り除かれる。
/// 警告・エラーは本番でも原因を追えるよう、Debug.LogWarning / Debug.LogError をそのまま使う。
/// </summary>
public static class GameLog
{
    [Conditional("UNITY_EDITOR")]
    [Conditional("DEVELOPMENT_BUILD")]
    public static void Log(object message, UnityEngine.Object context = null)
    {
        UnityEngine.Debug.Log(message, context);
    }
}
