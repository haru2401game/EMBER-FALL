using UnityEngine;

public class EnemyDamageTester : MonoBehaviour
{
    [SerializeField] private EnemyHealth enemyHealth;
    [SerializeField] private int testDamage = 25;

    private void Awake()
    {
        if (enemyHealth == null)
        {
            enemyHealth = GetComponent<EnemyHealth>();
        }
    }

    private void Update()
    {
        // Tキーでテストダメージを与える
        if (Input.GetKeyDown(KeyCode.T))
        {
            enemyHealth?.TakeDamage(testDamage);
        }
    }
}