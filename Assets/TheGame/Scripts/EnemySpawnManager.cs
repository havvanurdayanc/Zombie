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

    // İki spawn arasındaki süre (saniye) - zorluk en yüksekken
    [SerializeField]
    float _spawnDelay = 1.0f;

    // Aynı anda en fazla kaç zombi olabilir - zorluk en yüksekken
    [SerializeField]
    int _enemyLimit = 30;

    // Ekstra: zorluk yavaş yavaş artsın, oyuncu baştan sıkışmasın.
    // Oyun başında bu değerlerle başlar, _rampDuration saniyede
    // yukarıdaki _spawnDelay ve _enemyLimit değerlerine ulaşır.
    [SerializeField]
    float _startSpawnDelay = 4.0f;

    [SerializeField]
    int _startEnemyLimit = 5;

    [SerializeField]
    float _rampDuration = 180.0f;

    float _startTime = 0.0f;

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
        _startTime = Time.time;
    }

    // 0 = oyunun başı (kolay), 1 = _rampDuration saniye geçti (en zor)
    float Difficulty()
    {
        if (_rampDuration <= 0.0f) return 1.0f;
        return Mathf.Clamp01((Time.time - _startTime) / _rampDuration);
    }

    void Update()
    {
        // Bölüm 13: oyunu kazandıysak spawn sistemini kapat
        if (GameManager.HasPlayerWon)
        {
            Destroy(this);
            return;
        }

        // Ekstra: oyuncu helikopterin yanındaysa (güvenli bölge) yeni zombi gelmesin
        if (Helicopter.PlayerIsSafe)
        {
            return;
        }

        // Ekstra: oyuncu öldüyse (Game Over) yeni zombi gelmesin
        if (_playerHealth != null && _playerHealth.IsDead)
        {
            return;
        }

        float d = Difficulty();
        int currentLimit = Mathf.RoundToInt(Mathf.Lerp(_startEnemyLimit, _enemyLimit, d));
        float currentDelay = Mathf.Lerp(_startSpawnDelay, _spawnDelay, d);

        if (Time.time >= _nextSpawnTime && _livingZombies < currentLimit && Camera.main != null)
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
                _nextSpawnTime = Time.time + currentDelay;
                ++_livingZombies;
            }
        }
    }
}
