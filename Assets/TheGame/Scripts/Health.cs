using UnityEngine;

// Bölüm 10 + Bölüm 11 son hali.
// Bölüm 11'de eklenenler:
//  - ToString: canı "94 / 100" şeklinde yazar (ekranda göstermek için)
//  - IsDead property'si (CombatGui, Game Over ekranı için kullanıyor)
//  - Can 0'ın altına düşmez
//  - Ölünce RifleWeapon (ateş edemezsin) ve EnemyAttack (ölü zombi vuramaz) silinir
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

    void Start()
    {
        _currentHealth = _maximumHealth;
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

        // 3) Zombi scriptleri: ölü zombi yürüyemez, saldıramaz (Bölüm 11: EnemyAttack)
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
