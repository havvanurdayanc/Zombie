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
        RaycastHit hit;
        if (Physics.Raycast(_fpsCamera.transform.position, _fpsCamera.transform.forward, out hit, _range))
        {
            Health health = hit.transform.GetComponent<Health>();
            if (health != null)
            {
                health.Damage(_damage);
            }
        }
    }
}