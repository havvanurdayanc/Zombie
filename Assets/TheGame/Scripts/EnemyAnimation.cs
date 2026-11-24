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

    // Yürüme animasyonu normal hızda (1x) oynarken zombi saniyede kaç metre
    // ilerliyormuş gibi görünüyor. Zombi hâlâ kayıyorsa bu sayıyı küçült,
    // ayakları çok hızlı gidiyorsa büyüt.
    [SerializeField]
    float _walkAnimationMetersPerSecond = 1.4f;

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
        // Kamera görmese bile animasyon dursun istemiyoruz
        _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        if (!_animator.HasState(0, Animator.StringToHash(_walkState)))
        {
            Debug.LogWarning("EnemyAnimation: '" + _walkState + "' state'i bulunamadı. Controller: " +
                             (_animator.runtimeAnimatorController != null ? _animator.runtimeAnimatorController.name : "YOK"), this);
        }

        // Rastgele bir kareden başla (PDF'teki normalizedTime = Random.value)
        _animator.Play(_walkState, 0, Random.value);

        // Animasyon hızını zombinin gerçek yürüme hızına eşitle (kaymasın diye).
        // Zombi küçültülmüşse (scale 0.8 gibi) adımları da kısalır, onu da hesaba katıyoruz.
        EnemyMovement movement = GetComponent<EnemyMovement>();
        if (movement != null)
        {
            float stride = _walkAnimationMetersPerSecond * transform.lossyScale.y;
            _animator.speed = movement.MoveSpeed / stride;
        }

        // Teşhis için: Console'da her zombi için bir satır
        Debug.Log("[EnemyAnimation] " + name + " | controller: " +
                  (_animator.runtimeAnimatorController != null ? _animator.runtimeAnimatorController.name : "YOK") +
                  " | avatar: " + (_animator.avatar != null ? _animator.avatar.name + (_animator.avatar.isValid ? " (geçerli)" : " (GEÇERSİZ)") : "YOK") +
                  " | hız: " + _animator.speed.ToString("0.00"), this);
    }
}
