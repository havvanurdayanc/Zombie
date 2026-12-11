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

        if (_helicopter.IsLanding || _helicopter.HasLanded)
        {
            DrawHelicopterMarker();
        }
    }

    // Ekstra: helikopterin nerede olduğunu gösteren işaret ve mesafe.
    // Ekrandaysa helikopterin üstünde, ekran dışındaysa kenarda ok olarak durur.
    void DrawHelicopterMarker()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 target = _helicopter.transform.position + Vector3.up * 2.0f;
        float meters = 0.0f;
        if (_playerHealth != null)
        {
            meters = Vector3.Distance(_playerHealth.transform.position, _helicopter.transform.position);
        }

        Vector3 sp = cam.WorldToScreenPoint(target);
        bool behind = sp.z < 0.0f;
        if (behind) sp = -sp; // arkadaysa yönü ters çevir

        // GUI'de y aşağı doğru artar
        float x = sp.x;
        float y = Screen.height - sp.y;
        float margin = 60.0f;
        bool onScreen = !behind && x > margin && x < Screen.width - margin && y > margin && y < Screen.height - margin;

        string arrow = "▼";
        if (!onScreen)
        {
            // Ekranın kenarına sıkıştır ve okun yönünü seç
            Vector2 c = new Vector2(Screen.width / 2.0f, Screen.height / 2.0f);
            Vector2 d = new Vector2(x, y) - c;
            if (d.sqrMagnitude < 0.01f) d = Vector2.up;
            float sx = (Screen.width / 2.0f - margin) / Mathf.Max(0.001f, Mathf.Abs(d.x));
            float sy = (Screen.height / 2.0f - margin) / Mathf.Max(0.001f, Mathf.Abs(d.y));
            d *= Mathf.Min(sx, sy);
            x = c.x + d.x;
            y = c.y + d.y;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) arrow = d.x > 0 ? "►" : "◄";
            else arrow = d.y > 0 ? "▼" : "▲";
        }

        Color old = GUI.color;
        GUI.color = new Color(1.0f, 0.8f, 0.0f, 1.0f);
        GUI.Label(new Rect(x - 150, y - 50, 300, 40), "HELİKOPTER " + Mathf.RoundToInt(meters) + " m", _bigStyle);
        GUI.Label(new Rect(x - 150, y - 20, 300, 40), arrow, _bigStyle);
        GUI.color = old;
    }
}
