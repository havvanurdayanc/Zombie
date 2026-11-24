using UnityEngine;

public class LookX : MonoBehaviour
{
    [SerializeField]
    float _sensitivity = 5.0f;

    void Start()
    {
        // Oy başladıgında fareyi ekrana kilitler ve gizler
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        float mouseX = Input.GetAxis("Mouse X") * _sensitivity;

        // Karakteri Y ekseni etrafında döndürür
        transform.Rotate(Vector3.up * mouseX);
    }
}