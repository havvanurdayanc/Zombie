using UnityEngine;
using System.Collections;

public class RifleWeapon : MonoBehaviour
{
    [SerializeField]
    int _damage = 20;

    [SerializeField]
    float _range = 100f;

    Camera _fpsCamera;

    void Start()
    {
        _fpsCamera = Camera.main;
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
        // Bölüm 10 düzeltmesi: Artık karakterlerin içinde ragdoll kemikleri
        // (collider'lar) var. Kamera oyuncunun arkasında olduğu için ışın önce
        // kendi bedenimize çarpabilir. Bu yüzden ışının çarptığı her şeyi
        // yakından uzağa sıralayıp kendi bedenimizi atlıyoruz.
        RaycastHit[] hits = Physics.RaycastAll(_fpsCamera.transform.position, _fpsCamera.transform.forward, _range);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            // Oyuncunun kendisi veya child objeleri -> atla
            if (hit.transform.IsChildOf(transform))
            {
                continue;
            }

            // Zombinin bir kemiğine (child) çarpmış olabiliriz,
            // Health ise parent Enemy objesinde. O yüzden GetComponentInParent.
            Health health = hit.collider.GetComponentInParent<Health>();
            if (health != null)
            {
                health.Damage(_damage);
            }

            // İlk çarptığımız şeyde dur (mermi duvarın arkasına geçmesin)
            break;
        }
    }
}
