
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

    // 読み込めなかったデータを退避するキー。
    // 次の保存で本体が上書きされても、元のデータを失わないようにする。
    private const string BackupKey = SaveKey + "_BACKUP";

    // セーブデータの構造を変えたら、この番号を上げて TryMigrate に移行処理を追加する。
    private const int CurrentSaveVersion = 2;

    /// <summary>
    /// 読み込み結果の種類。
    /// </summary>
    public enum LoadResult
    {
        NoData,        // セーブデータがない
        Loaded,        // そのまま読み込めた
        Migrated,      // 古いバージョンから移行して読み込めた
        Corrupted,     // 壊れている、または移行できない
        NewerVersion   // このビルドより新しいバージョンのデータ
    }

    [Header("セーブデータ")]
    // 初期値は0（＝不正）にしておく。
    // JSONにバージョンの項目がない場合、正しいデータとして扱われないようにするため。
    // 保存時に Save() で必ず現在のバージョンが書き込まれる。
    public int saveVersion;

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

    [Header("プレイ記録（バージョン2で追加）")]
    public float playTimeSeconds = 0f;
    public int enemiesDefeated = 0;

    /// <summary>
    /// 「つづきから」で使える（読み込み可能な）セーブデータがあるか確認する。
    /// キーが存在していても、壊れているデータや新しすぎるデータの場合はfalseを返す。
    /// </summary>
    public static bool HasSaveData()
    {
        LoadResult result = TryLoad(out _);

        return result == LoadResult.Loaded ||
               result == LoadResult.Migrated;
    }

    /// <summary>
    /// 現在のセーブデータを保存する。
    /// </summary>
    public void Save()
    {
        saveVersion = CurrentSaveVersion;
        Sanitize();

        // オブジェクトをJSON形式に変換して保存
        string json = JsonUtility.ToJson(this);

        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save();

        GameLog.Log("プレイヤーのセーブデータを保存しました。");
    }

    /// <summary>
    /// 保存済みのデータを読み込む。
    /// データが存在しない場合や使用できない場合はnullを返す。
    /// 理由を知りたい場合は TryLoad を使う。
    /// </summary>
    public static PlayerSaveData Load()
    {
        TryLoad(out PlayerSaveData data);
        return data;
    }

    /// <summary>
    /// 保存済みのデータを読み込み、結果の種類を返す。
    /// 古いバージョンは移行し、移行後のデータをその場で保存し直す。
    /// 使えないデータは消さずにバックアップへ退避する。
    /// </summary>
    public static LoadResult TryLoad(out PlayerSaveData data)
    {
        data = null;

        if (!PlayerPrefs.HasKey(SaveKey))
            return LoadResult.NoData;

        string json = PlayerPrefs.GetString(SaveKey);
        PlayerSaveData loaded;

        try
        {
            loaded = JsonUtility.FromJson<PlayerSaveData>(json);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"セーブデータの解析に失敗しました。\n{exception.Message}"
            );

            BackupRawData(json);
            return LoadResult.Corrupted;
        }

        if (loaded == null || loaded.saveVersion <= 0)
        {
            Debug.LogError("セーブデータが壊れているため読み込めません。");

            BackupRawData(json);
            return LoadResult.Corrupted;
        }

        // 新しいビルドで保存されたデータは、古いビルドでは正しく扱えない。
        // 上書きして壊さないよう、読み込まずにバックアップする。
        if (loaded.saveVersion > CurrentSaveVersion)
        {
            Debug.LogError(
                "このビルドより新しいバージョンのセーブデータです。" +
                $"保存データ: {loaded.saveVersion} / " +
                $"対応バージョン: {CurrentSaveVersion}"
            );

            BackupRawData(json);
            return LoadResult.NewerVersion;
        }

        LoadResult result = LoadResult.Loaded;

        if (loaded.saveVersion < CurrentSaveVersion)
        {
            // 移行に失敗しても元に戻せるよう、移行前のデータを退避しておく。
            BackupRawData(json);

            int fromVersion = loaded.saveVersion;

            if (!TryMigrate(loaded))
            {
                Debug.LogError(
                    $"セーブデータをバージョン{fromVersion}から" +
                    $"{CurrentSaveVersion}へ移行できませんでした。"
                );

                return LoadResult.Corrupted;
            }

            GameLog.Log(
                $"セーブデータをバージョン{fromVersion}から" +
                $"{CurrentSaveVersion}へ移行しました。"
            );

            // 次回以降に同じ移行を繰り返さないよう、移行後のデータを保存する。
            loaded.Save();

            result = LoadResult.Migrated;
        }

        loaded.Sanitize();
        data = loaded;

        return result;
    }

    /// <summary>
    /// 古いバージョンのデータを、1バージョンずつ現在のバージョンまで移行する。
    /// 対応していないバージョンの場合はfalseを返す。
    /// </summary>
    private static bool TryMigrate(PlayerSaveData data)
    {
        while (data.saveVersion < CurrentSaveVersion)
        {
            switch (data.saveVersion)
            {
                // セーブデータの構造を変えたら、ここに移行処理を追加する。

                // バージョン1→2：プレイ記録（プレイ時間・撃破数）を追加。
                // バージョン1の時点の記録は存在しないため、0から数え始める。
                case 1:
                    data.playTimeSeconds = 0f;
                    data.enemiesDefeated = 0;
                    data.saveVersion = 2;
                    break;

                default:
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// 不正な値を正しい範囲に収める。
    /// 保存時と読み込み時の両方で使う。
    /// スキルの最大レベルのようなゲームのルールは、ここでは扱わない。
    /// </summary>
    private void Sanitize()
    {
        level = Mathf.Max(1, level);
        currentExperience = Mathf.Max(0, currentExperience);
        totalExperience = Mathf.Max(0, totalExperience);
        maxHP = Mathf.Max(1, maxHP);
        currentHP = Mathf.Clamp(currentHP, 0, maxHP);

        if (float.IsNaN(playTimeSeconds) || float.IsInfinity(playTimeSeconds))
            playTimeSeconds = 0f;

        playTimeSeconds = Mathf.Max(0f, playTimeSeconds);
        enemiesDefeated = Mathf.Max(0, enemiesDefeated);

        // リストがnullの場合は空のリストにする
        if (itemCounts == null)
            itemCounts = new List<ItemCountSaveData>();

        if (skillLevels == null)
            skillLevels = new List<SkillLevelSaveData>();

        foreach (SkillLevelSaveData skill in skillLevels)
        {
            if (skill == null)
                continue;

            skill.level = Mathf.Max(0, skill.level);
        }
    }

    /// <summary>
    /// 読み込めなかった生のデータをバックアップ用のキーへ退避する。
    /// </summary>
    private static void BackupRawData(string json)
    {
        if (string.IsNullOrEmpty(json))
            return;

        // 同じ内容をすでに退避済みなら何もしない
        if (PlayerPrefs.GetString(BackupKey, string.Empty) == json)
            return;

        PlayerPrefs.SetString(BackupKey, json);
        PlayerPrefs.Save();

        Debug.LogWarning(
            $"読み込めなかったセーブデータを「{BackupKey}」に退避しました。"
        );
    }

    /// <summary>
    /// セーブデータを削除する。
    /// 新規ゲーム開始時などに使用する。
    /// バックアップは、誤操作からの復旧に使えるよう残しておく。
    /// </summary>
    public static void DeleteSaveData()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();

        GameLog.Log("プレイヤーのセーブデータを削除しました。");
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

        GameLog.Log(
            $"リスタート準備完了。HP: {saveData.currentHP}/{saveData.maxHP}"
        );
    }
}
