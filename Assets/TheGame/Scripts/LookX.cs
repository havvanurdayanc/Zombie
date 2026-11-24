using UnityEngine;

// Karakteri sağa/sola döndürür (Player'a verilir).
// İyileştirme: hassasiyet düşürüldü (eski 5 çok hızlıydı, nişan almak zordu).
public class LookX : MonoBehaviour
{
    [SerializeField]
    float _mouseSensitivity = 2.0f;

    void Start()
    {
        // Oyun başladığında fareyi ekrana kilitler ve gizler
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        float mouseX = Input.GetAxis("Mouse X") * _mouseSensitivity;

        // Karakteri Y ekseni etrafında döndürür
        transform.Rotate(Vector3.up * mouseX);
    }
}
