using UnityEngine;
using System.Collections;

public class RifleWeapon : MonoBehaviour
{
    [SerializeField]
    int _damage = 20;

    [SerializeField]
    float _range = 100f;

    // Nişan alma yardımı: mermi ışını bu kalınlıkta (metre) bir "boru" gibi düşünülür.
    // Nişangah zombiye tam değmese de bu kadar yakından geçiyorsa isabet sayılır.
    // 0 yaparsan yardım kapanır (PDF'teki gibi ince ışın).
    [SerializeField]
    float _aimAssistRadius = 0.6f;

    Camera _fpsCamera;

    // PlayerGui, isabet olunca nişangahı kısa süre büyütmek için bunu okuyor
    public float LastHitTime { get; private set; }

    void Start()
    {
        _fpsCamera = Camera.main;
        LastHitTime = -10f;
    }

    void Update()
    {
        if (Input.GetButtonDown("Fire1"))
        {
            Shoot();
        }
    }

    void Shoot()
    {
        RaycastHit hit;
        if (TryGetAimHit(out hit))
        {
            // Zombinin bir kemiğine (child) çarpmış olabiliriz,
            // Health ise parent Enemy objesinde. O yüzden GetComponentInParent.
            Health health = hit.collider.GetComponentInParent<Health>();
            if (health != null && !health.IsDead)
            {
                health.Damage(_damage);
                LastHitTime = Time.time;
            }
        }
    }

    // Nişangahın baktığı yerdeki canlı düşman (yoksa null). PlayerGui kullanıyor.
    public Health GetAimedEnemy()
    {
        RaycastHit hit;
        if (TryGetAimHit(out hit))
        {
            Health health = hit.collider.GetComponentInParent<Health>();
            if (health != null && !health.IsDead) return health;
        }
        return null;
    }

    // Bölüm 10 düzeltmesi: Artık karakterlerin içinde ragdoll kemikleri
    // (collider'lar) var. Kamera oyuncunun arkasında olduğu için ışın önce
    // kendi bedenimize çarpabilir. Bu yüzden ışının çarptığı her şeyi
    // yakından uzağa sıralayıp kendi bedenimizi atlıyoruz.
    bool TryGetAimHit(out RaycastHit result)
    {
        result = new RaycastHit();
        if (_fpsCamera == null) return false;

        Vector3 origin = _fpsCamera.transform.position;
        Vector3 dir = _fpsCamera.transform.forward;

        // 1) İnce ışın (PDF'teki gibi): kendi bedenimizi atlayıp ilk çarptığımız şey
        bool hasSolid = false;
        RaycastHit solid = new RaycastHit();
        RaycastHit[] hits = Physics.RaycastAll(origin, dir, _range);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            // Oyuncunun kendisi veya child objeleri -> atla
            if (hit.transform.IsChildOf(transform)) continue;
            solid = hit;
            hasSolid = true;
            break;
        }

        // Tam isabet bir zombiyse bitti
        if (hasSolid && IsLivingEnemy(solid.collider))
        {
            result = solid;
            return true;
        }

        // 2) Nişan alma yardımı: kalın ışın ile yakından geçtiğimiz zombiyi bul.
        //    Ama duvarın/arazinin arkasındaki zombiyi vurmasın diye
        //    ince ışının çarptığı yerden daha uzaktakileri saymıyoruz.
        if (_aimAssistRadius > 0.0f)
        {
            RaycastHit[] fat = Physics.SphereCastAll(origin, _aimAssistRadius, dir, _range);
            System.Array.Sort(fat, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in fat)
            {
                if (hit.transform.IsChildOf(transform)) continue;
                if (hasSolid && hit.distance > solid.distance + 0.5f) break;
                if (IsLivingEnemy(hit.collider))
                {
                    result = hit;
                    return true;
                }
            }
        }

        // Zombi yok; ilk çarptığımız şeyi döndür (mermi duvara çarptı)
        if (hasSolid)
        {
            result = solid;
            return true;
        }
        return false;
    }

    bool IsLivingEnemy(Collider c)
    {
        Health h = c.GetComponentInParent<Health>();
        return h != null && !h.IsDead && h.tag != "Player";
    }
}
