
using System;
using UnityEngine;

/// <summary>
/// 攻撃1回分の「長さ」と「攻撃判定を出す区間」の設定。プレイヤー・雑魚・ボスで共通に使う。
/// 攻撃の進み具合は、Animatorの再生状態ではなく、攻撃を始めてからの経過時間で判断する。
/// （Animatorの切り替えは呼んだ次の更新で反映されるため、連続で攻撃すると前の攻撃の状態を
///   読み取ってしまう問題を避けるため）
/// ヒットストップで時間が遅くなっても、アニメーションと同じだけ遅れるので、見た目とずれない。
/// </summary>
[Serializable]
public class AttackHitWindow
{
    [Tooltip("攻撃アニメーションのクリップ。設定すると、攻撃の長さをクリップの長さから自動で求める")]
    public AnimationClip clip;

    [Tooltip("AnimatorのAttackステートの再生速度（Speed）。クリップから長さを求めるときに使う")]
    [Min(0.01f)] public float playbackSpeed = 1f;

    [Tooltip("クリップを設定しない場合の、攻撃の長さ（秒）")]
    [Min(0.05f)] public float duration = 1f;

    [Tooltip("攻撃判定を出し始める時点（攻撃の長さに対する割合 0〜1）")]
    [Range(0f, 1f)] public float hitStart = 0.3f;

    [Tooltip("攻撃判定を消す時点（攻撃の長さに対する割合 0〜1）")]
    [Range(0f, 1f)] public float hitEnd = 0.6f;

    // Unityのシリアライズ用
    public AttackHitWindow() { }

    public AttackHitWindow(float duration, float hitStart, float hitEnd, float playbackSpeed = 1f)
    {
        this.duration = duration;
        this.hitStart = hitStart;
        this.hitEnd = hitEnd;
        this.playbackSpeed = playbackSpeed;
    }

    /// <summary>
    /// 攻撃1回の長さ（秒）。クリップが設定されていれば、クリップの長さ÷再生速度。
    /// </summary>
    public float Duration =>
        clip != null
            ? clip.length / Mathf.Max(0.01f, playbackSpeed)
            : Mathf.Max(0.05f, duration);

    /// <summary>
    /// 攻撃を始めてからの経過時間から、進み具合（0〜1）を求める。
    /// </summary>
    public float GetProgress(float elapsed)
    {
        return Mathf.Clamp01(elapsed / Duration);
    }

    /// <summary>
    /// 攻撃判定を出す区間にいるか。
    /// </summary>
    public bool IsInHitWindow(float progress)
    {
        return progress >= hitStart && progress < hitEnd;
    }

    /// <summary>
    /// 攻撃判定を消す時点を過ぎたか。
    /// </summary>
    public bool IsPastHitWindow(float progress)
    {
        return progress >= hitEnd;
    }

    /// <summary>
    /// 攻撃が最後まで終わったか。
    /// </summary>
    public bool IsFinished(float elapsed)
    {
        return elapsed >= Duration;
    }
}
