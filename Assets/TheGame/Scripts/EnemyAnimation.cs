using UnityEngine;

// Bölüm 9: Zombinin yürüme animasyonu.
// PDF eski "Animation" component'ini kullanıyor; bizim zombi modelimiz
// Humanoid olduğu için aynı işi "Animator" ile yapıyoruz.
// PDF'teki gibi her zombi animasyona rastgele bir kareden başlıyor
// (normalizedTime = Random.value), böylece hepsi aynı anda adım atmıyor.
// Enemy objesine (parent) verilir.
public class EnemyAnimation : MonoBehaviour
{
    [SerializeField]
    RuntimeAnimatorController _controller;

    [SerializeField]
    string _walkState = "Walk";

    Animator _animator;

    void Start()
    {
        _animator = GetComponentInChildren<Animator>();

        if (_animator == null)
        {
            Debug.LogWarning("EnemyAnimation: Zombinin child objesinde Animator bulunamadı.", this);
            return;
        }

        if (_controller != null)
        {
            _animator.runtimeAnimatorController = _controller;
        }

        // Animasyon zombiyi kendi başına ileri itmesin; hareketi EnemyMovement yapıyor
        _animator.applyRootMotion = false;

        // Rastgele bir kareden başla (PDF'teki normalizedTime = Random.value)
        _animator.Play(_walkState, 0, Random.value);

        // Her zombi biraz farklı hızda yürüsün (PDF'teki 3 farklı yürüme yerine)
        _animator.speed = Random.Range(0.85f, 1.15f);
    }
}
