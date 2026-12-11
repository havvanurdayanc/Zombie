using UnityEngine;
using System.Collections;

// Bölüm 13: Kurtarma helikopteri.
// "Helicopter" objesine verilir. Bu objede bir Animation component'i ve içinde
// "Landing" (iniş) animasyonu var. Bu animasyon "Body" child objesini 40 metre
// yukarıdan yere indirir; 3D model, collider'lar ve kapılar Body'nin içinde.
// (Böylece Helicopter objesini sahnede istediğin yere taşıyabilirsin.)
//
// PDF'teki modelde "Flying" (pervane döner) ve "Landed" (kapılar açılır)
// animasyonları hazır geliyor. Bizim modelde bunlar varsa onları kullanıyoruz;
// yoksa pervaneyi kod ile döndürüyoruz.
//
// Not: PDF eski Unity için yazıldığından "animation[...]" yazıyor; yeni Unity'de
// bunun yerine GetComponent<Animation>() kullanmak gerekiyor.
public class Helicopter : MonoBehaviour
{
    // Kaç saniye sonra iniş başlasın (test ederken Inspector'dan 10 yap)
    [SerializeField]
    float _secondsToLand = 180.0f;

    // Model kendi pervane animasyonunu getirmiyorsa: döndürülecek pervane parçası
    [SerializeField]
    Transform _rotor;

    [SerializeField]
    float _rotorSpeed = 900.0f; // derece / saniye

    Animation _anim;        // Helicopter objesindeki: "Landing"
    Animation _modelAnim;   // 3D modeldeki (varsa): "Flying", "Landed"

    float _landTime;
    bool _landingStarted = false;

    public bool HasLanded { get; private set; }

    // Ekranda geri sayım göstermek için (CombatGui kullanıyor)
    public float SecondsUntilLanding
    {
        get { return _landingStarted ? 0.0f : Mathf.Max(0.0f, _landTime - Time.time); }
    }

    public bool IsLanding { get { return _landingStarted && !HasLanded; } }

    void Start()
    {
        _anim = GetComponent<Animation>();
        foreach (Animation a in GetComponentsInChildren<Animation>())
        {
            if (a != _anim)
            {
                _modelAnim = a;
                break;
            }
        }

        if (_modelAnim != null)
        {
            _modelAnim.playAutomatically = false;
            if (_modelAnim["Flying"] != null)
            {
                _modelAnim["Flying"].wrapMode = WrapMode.Loop;
                _modelAnim.Blend("Flying", 1.0f, 0.01f);
            }
            // Bizim modelde kuyruk pervanesinin ayrı bir animasyonu var
            if (_modelAnim["TailRotor"] != null)
            {
                _modelAnim["TailRotor"].wrapMode = WrapMode.Loop;
                _modelAnim.Blend("TailRotor", 1.0f, 0.01f);
            }
            if (_modelAnim["Landed"] != null)
            {
                _modelAnim["Landed"].wrapMode = WrapMode.ClampForever;
            }
        }

        if (_anim != null && _anim["Landing"] != null)
        {
            _anim["Landing"].wrapMode = WrapMode.ClampForever;
            _anim.Blend("Landing", 1.0f, 0.01f);

            // Oyunun başında iniş animasyonunu durdur (havada bekle)
            _anim["Landing"].speed = 0;
        }
        else
        {
            Debug.LogWarning("Helicopter: 'Landing' animasyonu yok. 'Zombi Odev > 6' menüsünü çalıştır.", this);
        }

        _landTime = Time.time + _secondsToLand;
        Invoke("Land", _secondsToLand);
    }

    public void Land()
    {
        _landingStarted = true;
        if (_anim != null && _anim["Landing"] != null)
        {
            _anim["Landing"].speed = 1;
        }
    }

    void Update()
    {
        // Model kendi pervane animasyonunu getirmiyorsa pervaneyi kodla döndür
        bool hasFlyingClip = _modelAnim != null && _modelAnim["Flying"] != null;
        if (!hasFlyingClip && _rotor != null)
        {
            _rotor.Rotate(0.0f, _rotorSpeed * Time.deltaTime, 0.0f, Space.Self);
        }

        // "Landing" son karesine geldiyse helikopter yere indi
        if (!HasLanded && _anim != null && _anim["Landing"] != null &&
            _anim["Landing"].normalizedTime >= 1.0f)
        {
            HasLanded = true;
            if (_modelAnim != null && _modelAnim["Landed"] != null)
            {
                _modelAnim.Blend("Landed", 1.0f, 0.01f);
            }
        }
    }
}
