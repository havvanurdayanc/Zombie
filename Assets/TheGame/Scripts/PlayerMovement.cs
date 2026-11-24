using UnityEngine;
using System.Collections;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField]
    private float _moveSpeed = 5f;
    [SerializeField]
    private float _jumpSpeed = 8f;
    [SerializeField]
    private float _gravity = 9.81f;

    private CharacterController _controller;
    private float _yVelocity = 0f;

    void Start()
    {
        _controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        // Klavyeden yön tuşlarını alıyoruz
        Vector3 direction = new Vector3(Input.GetAxis("Horizontal"), 0, Input.GetAxis("Vertical"));
        Vector3 velocity = direction * _moveSpeed;

        if (_controller.isGrounded)
        {
            if (Input.GetButtonDown("Jump"))
            {
                _yVelocity = _jumpSpeed;
            }
        }
        else
        {
            _yVelocity -= _gravity * Time.deltaTime; // Veya mevcut gravite mantığın
        }

        velocity.y = _yVelocity;

        // İŞTE KRİTİK SATIR: Yerel uzaydaki hareketi global uzaya çeviriyoruz
        velocity = transform.TransformDirection(velocity);

        _controller.Move(velocity * Time.deltaTime);
    }
}

