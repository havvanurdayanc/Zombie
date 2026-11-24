using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    [SerializeField] private Animator _anim;

    void Start()
    {
        // Eğer Inspector'dan elle atanmadıysa otomatik bul
        if (_anim == null)
        {
            _anim = GetComponentInChildren<Animator>();
        }

        // Hala bulunamadıysa sahnedeki en yakın Animator'ü ara
        if (_anim == null)
        {
            _anim = FindFirstObjectByType<Animator>();
        }
    }

    void Update()
    {
        // Animator bağlı değilse hata verme, çık
        if (_anim == null) return;

        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");

        _anim.SetFloat("Horizontal", h);
        _anim.SetFloat("Vertical", v);

        if (!Mathf.Approximately(h, 0f) || !Mathf.Approximately(v, 0f))
        {
            _anim.SetBool("Motion", true);
        }
        else
        {
            _anim.SetBool("Motion", false);
        }
    }
}