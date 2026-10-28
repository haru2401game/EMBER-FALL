
using UnityEditor;
using UnityEngine;

/// <summary>
/// セーブデータの異常系を確認するためのエディタ専用メニュー。
/// Editorフォルダにあるため、ビルドには含まれない。
/// </summary>
public static class SaveDataDebugMenu
{
    private const string SaveKey = "EMBERFALL_PLAYER_SAVE";
    private const string BackupKey = SaveKey + "_BACKUP";
    private const string MenuRoot = "EMBERFALL/Debug/SaveData/";

    [MenuItem(MenuRoot + "現在のセーブ内容をログに出す")]
    private static void LogSaveData()
    {
        Debug.Log($"[本体] {PlayerPrefs.GetString(SaveKey, "(なし)")}");
        Debug.Log($"[バックアップ] {PlayerPrefs.GetString(BackupKey, "(なし)")}");
        Debug.Log($"[読み込み結果] {PlayerSaveData.TryLoad(out _)}");
    }

    [MenuItem(MenuRoot + "壊れたセーブを書き込む")]
    private static void WriteCorruptedData()
    {
        PlayerPrefs.SetString(SaveKey, "{ this is broken json");
        PlayerPrefs.Save();
        Debug.Log("壊れたセーブデータを書き込みました。");
    }

    [MenuItem(MenuRoot + "未来のバージョンのセーブを書き込む")]
    private static void WriteNewerVersionData()
    {
        PlayerPrefs.SetString(
            SaveKey,
            "{\"saveVersion\":999,\"level\":10,\"currentHP\":50,\"maxHP\":200}"
        );
        PlayerPrefs.Save();
        Debug.Log("バージョン999のセーブデータを書き込みました。");
    }

    [MenuItem(MenuRoot + "バックアップを本体に戻す")]
    private static void RestoreBackup()
    {
        if (!PlayerPrefs.HasKey(BackupKey))
        {
            Debug.LogWarning("バックアップがありません。");
            return;
        }

        PlayerPrefs.SetString(SaveKey, PlayerPrefs.GetString(BackupKey));
        PlayerPrefs.Save();
        Debug.Log("バックアップを本体に戻しました。");
    }

    [MenuItem(MenuRoot + "本体とバックアップをすべて削除")]
    private static void DeleteAll()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.DeleteKey(BackupKey);
        PlayerPrefs.Save();
        Debug.Log("セーブデータとバックアップを削除しました。");
    }
}
