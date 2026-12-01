using UnityEngine;
using System.Collections;

// Bölüm 11: Oyuncu ölünce ekranın ortasında "Game Over" resmi gösterir.
// Sahnedeki "CombatGui" adlı boş objeye verilir (Player'a değil).
public class CombatGui : MonoBehaviour
{
    Health _playerHealth;

    [SerializeField]
    Texture2D _gameOverImage;

    void Start()
    {
        GameObject playerGameObject = GameObject.FindGameObjectWithTag("Player");
        if (playerGameObject != null)
        {
            _playerHealth = playerGameObject.GetComponent<Health>();
        }
    }

    void OnGUI()
    {
        if (_playerHealth != null && _gameOverImage != null && _playerHealth.IsDead)
        {
            // Resmi ekranın tam ortasına koy (crosshair'deki "ortalama" yöntemi)
            float x = (Screen.width - _gameOverImage.width) / 2;
            float y = (Screen.height - _gameOverImage.height) / 2;
            GUI.DrawTexture(new Rect(x, y, _gameOverImage.width, _gameOverImage.height),
                            _gameOverImage);
        }
    }
}
