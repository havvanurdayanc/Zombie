using UnityEngine;
using System.Collections;

// Bölüm 11: Zombi yakınına gelince oyuncuya hasar verir.
// Zombinin child'ı olan "EnemyAttack" objesine verilir.
// O objede "Is Trigger" işaretli bir Sphere Collider var: oyuncu bu kürenin
// içinde kaldığı sürece OnTriggerStay her frame çalışır.
public class EnemyAttack : MonoBehaviour
{
    float _nextTimeAttackIsAllowed = -1.0f;

    // Kaç saniyede bir vurabilir
    [SerializeField]
    float _attackDelay = 1.0f;

    // Her vuruşta kaç hasar verir
    [SerializeField]
    int _damageDealt = 5;

    void OnTriggerStay(Collider other)
    {
        // Ekstra: oyunu kazandıktan sonra zombiler artık hasar vermesin
        if (GameManager.HasPlayerWon) return;
        // Ekstra: helikopterin yanındaki güvenli bölgede saldırı yok
        if (Helicopter.PlayerIsSafe) return;

        // Saniyede 60 kez hasar vermesin diye Time.time ile bekletiyoruz
        if (other.tag == "Player" && Time.time >= _nextTimeAttackIsAllowed)
        {
            Health playerHealth = other.GetComponent<Health>();
            if (playerHealth != null)
            {
                playerHealth.Damage(_damageDealt);
            }
            _nextTimeAttackIsAllowed = Time.time + _attackDelay;
        }
    }
}
