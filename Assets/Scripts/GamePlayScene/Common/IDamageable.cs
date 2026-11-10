
/// <summary>
/// ダメージを受けられるものの共通インターフェース。
/// プレイヤーの攻撃は、相手が雑魚かボスかを区別せず、このインターフェースだけを通して扱う。
/// 新しい種類の敵や壊せるオブジェクトを追加するときは、このインターフェースを実装すればよい。
/// </summary>
public interface IDamageable
{
    /// <summary>すでに死亡（破壊）しているか。</summary>
    bool IsDead { get; }

    /// <summary>ダメージを受ける。</summary>
    void TakeDamage(int damage);
}
