using UnityEngine;

// Bölüm 10 + Bölüm 11 son hali.
// Bölüm 11'de eklenenler:
//  - ToString: canı "94 / 100" şeklinde yazar (ekranda göstermek için)
//  - IsDead property'si (CombatGui, Game Over ekranı için kullanıyor)
//  - Can 0'ın altına düşmez
//  - Ölünce RifleWeapon (ateş edemezsin) ve EnemyAttack (ölü zombi vuramaz) silinir
// Bölüm 12'de eklenenler:
//  - Zombi ölünce EnemySpawnManager.OnEnemyDeath() (yaşayan zombi sayısı 1 azalır)
//  - Ölü zombi kameranın görüş alanından çıkınca silinir (cesetler birikmesin)
// Bölüm 13'te eklenenler:
//  - Zombi ölünce oyuncunun PlayerStats'ındaki ZombiesKilled 1 artar
public class Health : MonoBehaviour
{
    [SerializeField]
    int _maximumHealth = 100;

    int _currentHealth = 0;

    override public string ToString()
    {
        return _currentHealth + " / " + _maximumHealth;
    }

    public bool IsDead { get { return _currentHealth <= 0; } }

    // Bölüm 12: zombiyi ekrana çizen component (isVisible için)
    Renderer _renderer;

    // Ekstra: ceset görünür kalsa bile en geç bu kadar saniye sonra silinsin.
    // (PDF'teki çevirmen notu: Scene penceresi cesedi görüyorsa isVisible hep true kalıyor)
    [SerializeField]
    float _corpseMaxLifetime = 20.0f;

    float _deathTime = 0.0f;

    // Bölüm 13: öldürülen zombi sayısı için
    PlayerStats _playerStats;

    void Start()
    {
        _renderer = GetComponentInChildren<Renderer>();
        _currentHealth = _maximumHealth;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            _playerStats = player.GetComponent<PlayerStats>();
        }
    }

    void Update()
    {
        // Oyuncunun cesedi silinmez, sadece zombilerinki
        if (!IsDead || tag == "Player")
        {
            return;
        }

        // Bölüm 12: ölü zombi hiçbir kameranın görüş alanında değilse sil
        bool notVisible = _renderer == null || !_renderer.isVisible;
        bool tooOld = Time.time - _deathTime > _corpseMaxLifetime;
        if (notVisible || tooOld)
        {
            Destroy(gameObject);
        }
    }

    public void Damage(int damageValue)
    {
        // Ölmüş birine tekrar hasar verilmesin (ölüm kodları iki kez çalışmasın)
        if (IsDead) return;

        _currentHealth -= damageValue;

        // Bölüm 11: can negatif olmasın
        if (_currentHealth < 0)
        {
            _currentHealth = 0;
        }

        if (_currentHealth == 0)
        {
            Die();
        }
    }

    void Die()
    {
        // 1) Animasyonu durdur: ragdoll ile animasyon kavga etmesin
        //    (PDF eski "Animation" kullanıyor, bizim modellerde "Animator" var)
        Animator animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            Destroy(animator);
        }

        Animation a = GetComponentInChildren<Animation>();
        if (a != null)
        {
            a.Stop();
        }

        // 2) Oyuncu scriptleri: ölü oyuncu yürüyemez, ateş edemez (Bölüm 11: RifleWeapon)
        DestroyIfExists<PlayerMovement>();
        DestroyIfExists<PlayerAnimation>();
        DestroyIfExists<RifleWeapon>();
        DestroyIfExists<LookX>(); // ölünce fareyle ceset döndürülmesin

        _deathTime = Time.time;

        // 3) Zombi scriptleri: ölü zombi yürüyemez, saldıramaz (Bölüm 11: EnemyAttack)
        if (tag != "Player")
        {
            // Bölüm 13: öldürülen zombi sayısını 1 artır
            if (_playerStats != null)
            {
                _playerStats.ZombiesKilled++;
            }

            // Bölüm 12: yaşayan zombi sayısını 1 azalt, yenisi spawn olabilsin
            EnemySpawnManager.OnEnemyDeath();
        }
        DestroyIfExists<EnemyMovement>();
        DestroyIfExists<EnemyAnimation>();
        EnemyAttack attack = GetComponentInChildren<EnemyAttack>(); // child objede duruyor
        if (attack != null)
        {
            Destroy(attack);
        }

        // 4) Character Controller'ı sil: ölünün yerinde görünmez duvar kalmasın
        DestroyIfExists<CharacterController>();

        // 5) Ragdoll'u aç: karakter yere yığılsın
        Ragdoll r = GetComponent<Ragdoll>();
        if (r != null)
        {
            r.OnDeath();
        }
    }

    void DestroyIfExists<T>() where T : Component
    {
        T c = GetComponent<T>();
        if (c != null)
        {
            Destroy(c);
        }
    }

    // TEST İÇİN: Play modundayken Inspector'da Health component'ine
    // sağ tıklayıp "Test: Hemen Öldür" seçersen karakter anında ölür.
    [ContextMenu("Test: Hemen Öldür")]
    void KillTest()
    {
        Damage(_maximumHealth * 10);
    }
}
