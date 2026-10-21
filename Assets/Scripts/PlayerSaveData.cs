
using System;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// プレイヤーのセーブデータを管理する。
/// PlayerPrefsを利用してデータを永続保存する。
/// </summary>
[Serializable]
public class PlayerSaveData
{
    private const string SaveKey = "EMBERFALL_PLAYER_SAVE";
    private const int CurrentSaveVersion = 1;

    [Header("セーブデータ")]
    public int saveVersion = CurrentSaveVersion;

    [Header("レベル・経験値")]
    public int level = 1;
    public int currentExperience = 0;
    public int totalExperience = 0;

    [Header("HP")]
    public int currentHP = 100;
    public int maxHP = 100;

    [Header("アイテム所持数")]
    public List<ItemCountSaveData> itemCounts =
        new List<ItemCountSaveData>();

    [Header("スキルレベル")]
    public List<SkillLevelSaveData> skillLevels =
        new List<SkillLevelSaveData>();

    /// <summary>
    /// セーブデータが存在するか確認する。
    /// </summary>
    public static bool HasSaveData()
    {
        return PlayerPrefs.HasKey(SaveKey);
    }

    /// <summary>
    /// 現在のセーブデータを保存する。
    /// </summary>
    public void Save()
    {
        // 不正な値を防ぐ
        saveVersion = CurrentSaveVersion;
        level = Mathf.Max(1, level);
        currentExperience = Mathf.Max(0, currentExperience);
        totalExperience = Mathf.Max(0, totalExperience);
        maxHP = Mathf.Max(1, maxHP);
        currentHP = Mathf.Clamp(currentHP, 0, maxHP);

        // リストがnullの場合は空のリストにする
        if (itemCounts == null)
            itemCounts = new List<ItemCountSaveData>();

        if (skillLevels == null)
            skillLevels = new List<SkillLevelSaveData>();

        // スキルデータの不正な値を検証する
        foreach (SkillLevelSaveData skill in skillLevels)
        {
            if (skill == null)
                continue;

            skill.level = Mathf.Clamp(skill.level, 0, 3);
        }

        // オブジェクトをJSON形式に変換して保存
        string json = JsonUtility.ToJson(this);

        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save();

        Debug.Log("プレイヤーのセーブデータを保存しました。");
    }

    /// <summary>
    /// 保存済みのデータを読み込む。
    /// データが存在しない場合や使用できない場合はnullを返す。
    /// </summary>
    public static PlayerSaveData Load()
    {
        if (!HasSaveData())
        {
            Debug.Log("セーブデータがありません。");
            return null;
        }

        string json = PlayerPrefs.GetString(SaveKey);

        try
        {
            PlayerSaveData data =
                JsonUtility.FromJson<PlayerSaveData>(json);

            if (data == null)
            {
                Debug.LogWarning("セーブデータを読み込めませんでした。");
                return null;
            }

            if (data.saveVersion != CurrentSaveVersion)
            {
                Debug.LogWarning(
                    $"セーブデータのバージョンが一致しません。" +
                    $"保存データ: {data.saveVersion} / " +
                    $"対応バージョン: {CurrentSaveVersion}"
                );

                return null;
            }

            // 読み込んだ値を検証する
            data.level = Mathf.Max(1, data.level);
            data.currentExperience =
                Mathf.Max(0, data.currentExperience);
            data.totalExperience =
                Mathf.Max(0, data.totalExperience);
            data.maxHP = Mathf.Max(1, data.maxHP);
            data.currentHP =
                Mathf.Clamp(data.currentHP, 0, data.maxHP);

            // 古いセーブデータや未設定のリストに対応する
            if (data.itemCounts == null)
                data.itemCounts = new List<ItemCountSaveData>();

            if (data.skillLevels == null)
                data.skillLevels = new List<SkillLevelSaveData>();

            // スキルデータの不正な値を検証する
            foreach (SkillLevelSaveData skill in data.skillLevels)
            {
                if (skill == null)
                    continue;

                skill.level = Mathf.Clamp(skill.level, 0, 3);
            }

            Debug.Log("プレイヤーのセーブデータを読み込みました。");

            return data;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"セーブデータの読み込みに失敗しました。\n{exception.Message}"
            );

            return null;
        }
    }

    /// <summary>
    /// セーブデータを削除する。
    /// 新規ゲーム開始時などに使用する。
    /// </summary>
    public static void DeleteSaveData()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();

        Debug.Log("プレイヤーのセーブデータを削除しました。");
    }

    /// <summary>
    /// リスタート時に現在HPを最大HPまで回復して保存する。
    /// レベル・経験値などの進行状況は維持する。
    /// </summary>
    public static void RestoreHPForRestart()
    {
        PlayerSaveData saveData = Load();

        if (saveData == null)
        {
            Debug.LogWarning(
                "セーブデータがないため、リスタート時のHPを復元できません。"
            );
            return;
        }

        saveData.maxHP = Mathf.Max(1, saveData.maxHP);
        saveData.currentHP = saveData.maxHP;

        saveData.Save();

        Debug.Log(
            $"リスタート準備完了。HP: {saveData.currentHP}/{saveData.maxHP}"
        );
    }
}
