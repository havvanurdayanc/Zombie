using UnityEngine;
using System.Collections;

public class RifleWeapon : MonoBehaviour
{
    [SerializeField]
    int _damage = 20;

    [SerializeField]
    float _range = 100f;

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

        RaycastHit[] hits = Physics.RaycastAll(_fpsCamera.transform.position, _fpsCamera.transform.forward, _range);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            // Oyuncunun kendisi veya child objeleri -> atla
            if (hit.transform.IsChildOf(transform))
            {
                continue;
            }

            // İlk çarptığımız şey (mermi duvarın arkasına geçmesin)
            result = hit;
            return true;
        }
        return false;
    }
}
