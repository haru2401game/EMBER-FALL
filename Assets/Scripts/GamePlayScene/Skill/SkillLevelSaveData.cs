
using System;
using UnityEngine;

/// <summary>
/// 個別スキルのレベルを保存するデータ。
/// セーブデータ全体の管理はPlayerSaveDataに委譲する。
/// </summary>
[Serializable]
public class SkillLevelSaveData
{
    [Tooltip("スキルを識別する一意のID")]
    public string skillId;

    [Tooltip("現在のスキルレベル")]
    public int level;
}
