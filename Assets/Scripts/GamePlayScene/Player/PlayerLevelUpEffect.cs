
using UnityEngine;

public class PlayerLevelUpEffect : MonoBehaviour
{
    [Header("レベルアップエフェクト")]
    [SerializeField]
    private GameObject levelUpEffectPrefab;

    [SerializeField]
    private Vector3 effectOffset = new Vector3(0f, 0.2f, 0f);

    [Header("参照")]
    [SerializeField]
    private PlayerStats playerStats;

    private void Awake()
    {
        if (playerStats == null)
        {
            playerStats = GetComponent<PlayerStats>();
        }

        if (playerStats == null)
        {
            playerStats = FindFirstObjectByType<PlayerStats>();
        }
    }

    private void OnEnable()
    {
        if (playerStats == null)
        {
            playerStats = GetComponent<PlayerStats>();
        }

        if (playerStats == null)
        {
            playerStats = FindFirstObjectByType<PlayerStats>();
        }

        if (playerStats != null)
        {
            // 二重登録を防止してから購読する
            playerStats.OnLevelUp -= HandleLevelUp;
            playerStats.OnLevelUp += HandleLevelUp;
        }
        else
        {
            Debug.LogWarning(
                "PlayerStats が見つかりません。",
                this
            );
        }
    }

    private void OnDisable()
    {
        if (playerStats != null)
        {
            playerStats.OnLevelUp -= HandleLevelUp;
        }
    }

    private void HandleLevelUp(int newLevel)
    {
        if (levelUpEffectPrefab == null)
        {
            Debug.LogWarning(
                "レベルアップエフェクトのPrefabが設定されていません。",
                this
            );
            return;
        }

        Vector3 spawnPosition =
            transform.position + effectOffset;

        Instantiate(
            levelUpEffectPrefab,
            spawnPosition,
            Quaternion.identity
        );

        GameLog.Log(
            $"レベルアップエフェクト再生：Lv.{newLevel}",
            this
        );
    }
}
