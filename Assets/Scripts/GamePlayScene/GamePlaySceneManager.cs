
using UnityEngine;
using UnityEngine.SceneManagement;

public class GamePlaySceneManager : MonoBehaviour
{
    [Header("シーン設定")]
    [SerializeField] private string resultSceneName = "ResultScene";

    private void Start()
    {
        // カーソルを画面中央に固定して非表示にする
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    /// <summary>
    /// ResultSceneへ遷移する
    /// 外部クラスから呼び出し可能
    /// </summary>
    public void LoadResultScene()
    {
        // シーン遷移前にカーソルを解放する
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(resultSceneName);
    }
}
