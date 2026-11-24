using UnityEngine;

// Bölüm 10: Ölünce objeyi silmek yerine ragdoll'u açıyoruz.
// PDF'teki son hali + çevirmenin Animator düzeltmesi.
// Bizim modellerimiz (zombi ve Swat) Animator kullandığı için
// hem Animator hem eski Animation component'ini kontrol ediyoruz.
public class Health : MonoBehaviour
{
    [SerializeField]
    int _maximumHealth = 100;

    int _currentHealth = 0;
    bool _isDead = false;

    public bool IsDead { get { return _isDead; } }

    void Start()
    {
        _currentHealth = _maximumHealth;
    }

    public void Damage(int damageValue)
    {
        // Ölmüş birine tekrar hasar verilmesin (hata çıkmasın diye)
        if (_isDead) return;

        _currentHealth -= damageValue;

        if (_currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        _isDead = true;

        // 1) Animasyonu durdur: ragdoll ile animasyon kavga etmesin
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

        // 2) Hareket/animasyon scriptlerini sil: ölü karakter hareket etmesin
        DestroyIfExists<PlayerMovement>();
        DestroyIfExists<PlayerAnimation>();
        DestroyIfExists<EnemyMovement>();
        DestroyIfExists<EnemyAnimation>();

        // 3) Character Controller'ı sil: ölünün yerinde görünmez duvar kalmasın
        DestroyIfExists<CharacterController>();

        // 4) Ragdoll'u aç: karakter yere yığılsın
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
    // (PDF'teki "Start'ta Damage(999)" testinin kolay hali)
    [ContextMenu("Test: Hemen Öldür")]
    void KillTest()
    {
        Damage(_maximumHealth * 10);
    }
}
