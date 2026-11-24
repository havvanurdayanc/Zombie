using UnityEngine;
using System.Collections;

// Kamerayı yukarı/aşağı döndürür (LookY objesine verilir).
// İyileştirmeler:
//  - Hassasiyet düşürüldü (eski 5 çok hızlıydı, nişan almak zordu)
//  - Açı sınırı: kamera tepeye/yere dönüp ters çevrilemiyor
public class LookY : MonoBehaviour
{
    [SerializeField]
    float _mouseSensitivity = 2.0f;

    [SerializeField]
    float _minAngle = -40f;   // en fazla bu kadar yukarı bak

    [SerializeField]
    float _maxAngle = 60f;    // en fazla bu kadar aşağı bak

    float _pitch = 0.0f;

    void Start()
    {
        // Başlangıç açısını al (Unity 350 derece gibi verebilir, onu -10'a çeviriyoruz)
        _pitch = transform.localEulerAngles.x;
        if (_pitch > 180f) _pitch -= 360f;
    }

    void Update()
    {
        _pitch -= Input.GetAxis("Mouse Y") * _mouseSensitivity;
        _pitch = Mathf.Clamp(_pitch, _minAngle, _maxAngle);

        Vector3 rot = transform.localEulerAngles;
        rot.x = _pitch;
        transform.localEulerAngles = rot;
    }
}
