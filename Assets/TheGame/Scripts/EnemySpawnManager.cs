using UnityEngine;
using System.Collections;

// Bölüm 12: Zombileri ekranın dışında, rastgele bir noktada spawn eder.
// Sahnedeki "EnemySpawnManager" adlı boş objeye verilir.
public class EnemySpawnManager : MonoBehaviour
{
    // Şu an hayatta olan (spawn edilmiş) zombi sayısı.
    // static: tüm EnemySpawnManager'lar için tek bir değişken var.
    static int _livingZombies = 0;

    // Bir zombi ölünce Health scripti bunu çağırır
    static public void OnEnemyDeath()
    {
        // Sahnede baştan duran 3 zombi sayılmadığı için eksiye düşmesin
        if (_livingZombies > 0)
        {
            --_livingZombies;
        }
    }

    // Play'e her basışta sayacı sıfırla (Unity bazı ayarlarda static değerleri hatırlıyor)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCounter()
    {
        _livingZombies = 0;
    }

    [SerializeField]
    GameObject _enemyToSpawn;

    // İki spawn arasındaki süre (saniye)
    [SerializeField]
    float _spawnDelay = 1.0f;

    // Aynı anda en fazla kaç zombi olabilir
    [SerializeField]
    int _enemyLimit = 30;

    float _nextSpawnTime = -1.0f;

    // Raycast ışını sadece bu layer'lara çarpar (Default = zemin).
    // Böylece zombiler başka bir zombinin kafasında spawn olmaz.
    [SerializeField]
    LayerMask _spawnLayer;

    Health _playerHealth;

    void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            _playerHealth = player.GetComponent<Health>();
        }
    }

    void Update()
    {
        // Ekstra: oyuncu öldüyse (Game Over) yeni zombi gelmesin
        if (_playerHealth != null && _playerHealth.IsDead)
        {
            return;
        }

        if (Time.time >= _nextSpawnTime && _livingZombies < _enemyLimit && Camera.main != null)
        {
            // Viewport space: (0,0) sol alt, (1,1) sağ üst köşe.
            // X = 1.25 -> ekranın sağ kenarının biraz dışı (spawn olurken görmeyelim)
            // Y = rastgele -> sağ kenarın herhangi bir yüksekliği
            Vector3 edgeOfScreen = new Vector3(1.25f, Random.value, 8.0f);

            // %50 ihtimalle sol kenarın dışından spawn ol
            if (Random.value > 0.5f)
            {
                edgeOfScreen.x = -0.25f;
            }

            // O noktadan ileri bir ışın gönder; zemine çarptığı yerde zombi doğsun.
            // Işın gökyüzüne giderse (zemine çarpmazsa) bu karede spawn yok,
            // bir sonraki karede tekrar denenir.
            Ray ray = Camera.main.ViewportPointToRay(edgeOfScreen);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, Mathf.Infinity, _spawnLayer.value))
            {
                Vector3 placeToSpawn = hit.point;
                Quaternion directionToFace = Quaternion.identity;
                Instantiate(_enemyToSpawn, placeToSpawn, directionToFace);
                _nextSpawnTime = Time.time + _spawnDelay;
                ++_livingZombies;
            }
        }
    }
}
