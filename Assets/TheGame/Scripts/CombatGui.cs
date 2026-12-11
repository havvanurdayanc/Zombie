using UnityEngine;
using System.Collections;

// Bölüm 11 + 13: Oyun bitince ekranın ortasında resim gösterir.
//  - Oyuncu öldüyse "Game Over" resmi
//  - Oyunu kazandıysa (helikoptere bindiyse) "Win" resmi
//  - İkisinde de altında öldürülen zombi sayısı (Bölüm 13: PlayerStats)
// Sahnedeki "CombatGui" adlı boş objeye verilir (Player'a değil).
public class CombatGui : MonoBehaviour
{
    Health _playerHealth;
    PlayerStats _playerStats;
    Helicopter _helicopter; // ekstra: geri sayım için

    [SerializeField]
    Texture2D _gameOverImage;

    [SerializeField]
    Texture2D _winImage;

    GUIStyle _bigStyle;

    void Start()
    {
        GameObject playerGameObject = GameObject.FindGameObjectWithTag("Player");
        if (playerGameObject != null)
        {
            _playerHealth = playerGameObject.GetComponent<Health>();
            _playerStats = playerGameObject.GetComponent<PlayerStats>();
        }
        _helicopter = FindFirstObjectByType<Helicopter>();
    }

    void OnGUI()
    {
        if (_bigStyle == null)
        {
            _bigStyle = new GUIStyle(GUI.skin.label);
            _bigStyle.fontSize = 26;
            _bigStyle.fontStyle = FontStyle.Bold;
            _bigStyle.alignment = TextAnchor.MiddleCenter;
            _bigStyle.normal.textColor = Color.white;
        }

        if (_playerHealth != null && _playerHealth.IsDead)
        {
            DrawCentered(_gameOverImage);
        }
        else if (GameManager.HasPlayerWon)
        {
            DrawCentered(_winImage);
        }
        else
        {
            DrawHelicopterInfo();
        }
    }

    // Resmi ekranın tam ortasına çizer, altına öldürülen zombi sayısını yazar
    void DrawCentered(Texture2D image)
    {
        float y = Screen.height / 2;
        if (image != null)
        {
            float x = (Screen.width - image.width) / 2;
            y = (Screen.height - image.height) / 2;
            GUI.DrawTexture(new Rect(x, y, image.width, image.height), image);
            y += image.height;
        }

        if (_playerStats != null)
        {
            GUI.Label(new Rect(0, y, Screen.width, 40), "Zombies killed: " + _playerStats.ZombiesKilled, _bigStyle);
        }
    }

    // Ekstra: ekranın üstünde helikoptere kalan süre
    void DrawHelicopterInfo()
    {
        if (_helicopter == null) return;

        string text;
        if (_helicopter.HasLanded)
        {
            text = "Helikopter indi! Kapısına koş!";
        }
        else if (_helicopter.IsLanding)
        {
            text = "Helikopter iniyor...";
        }
        else
        {
            int s = Mathf.CeilToInt(_helicopter.SecondsUntilLanding);
            text = "Helikopter: " + (s / 60) + ":" + (s % 60).ToString("00");
        }
        GUI.Label(new Rect(0, 10, Screen.width, 40), text, _bigStyle);
    }
}
