using UnityEngine;
using System.Collections;

public class EnemyMovement : MonoBehaviour
{
    CharacterController _controller;
    Transform _player;

    [SerializeField]
    float _moveSpeed = 5.0f;

    [SerializeField]
    float _gravity = 2.0f;

    float _yVelocity = 0.0f;

    // EnemyAnimation, yürüme animasyonunun hızını buna göre ayarlıyor
    public float MoveSpeed { get { return _moveSpeed; } }

    // EnemyAnimation: zombi duruyorsa yürüme animasyonunu durdursun diye
    public bool IsWalking { get { return !Helicopter.PlayerIsSafe; } }

    void Start()
    {
        GameObject playerGameObject = GameObject.FindGameObjectWithTag("Player");
        _player = playerGameObject.transform;
        _controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        Vector3 direction = _player.position - transform.position;
        direction.Normalize();

        Vector3 velocity = direction * _moveSpeed;

        // Ekstra: oyuncu helikopterin yanındaki güvenli bölgedeyse zombi yerinde dursun
        // (sadece yerçekimi çalışsın, oyuncuya doğru yürümesin)
        if (Helicopter.PlayerIsSafe)
        {
            velocity = Vector3.zero;
        }

        if (!_controller.isGrounded)
        {
            _yVelocity -= _gravity;
        }

        velocity.y = _yVelocity;

        direction.y = 0;
        if (direction != Vector3.zero) // oyuncunun tam üstündeyken uyarı vermesin
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }

        _controller.Move(velocity * Time.deltaTime);
    }
}