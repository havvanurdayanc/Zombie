using UnityEngine;

public class PlayerGui : MonoBehaviour
{
    // Buraya nişangah resmini (yeni indirdiğini) sürükleyeceksin
    [SerializeField]
    Texture2D crosshairImage;

    // Nişangahın ekrandaki boyutu (Piksel).
    // Burayı artırarak nişangahı büyütebilirsin. Örn: 64 veya 100.
    [SerializeField]
    float crosshairSize = 64f;

    // İsteğe bağlı: Nişangahın rengi (Örn: Tam beyaz yapmak için)
    [SerializeField]
    Color crosshairColor = Color.white;

    // Nişangah bir zombinin üstündeyken bu renge döner
    [SerializeField]
    Color targetColor = Color.red;

    RifleWeapon _rifle;
    bool _onTarget = false;

    // Bölüm 11: oyuncunun canını ekranda göstermek için
    Health _playerHealth;
    GUIStyle _healthStyle;

    void Start()
    {
        _rifle = GetComponent<RifleWeapon>();
        _playerHealth = GetComponent<Health>();
    }

    void Update()
    {
        // Her karede bir kez: nişangah bir düşmanın üstünde mi?
        _onTarget = _rifle != null && _rifle.GetAimedEnemy() != null;
    }

    void OnGUI()
    {
        // Bölüm 11: sol üstte can ("Health: 94 / 100").
        // _playerHealth yazınca ToString() otomatik çağrılır.
        if (_playerHealth != null)
        {
            if (_healthStyle == null)
            {
                _healthStyle = new GUIStyle(GUI.skin.label);
                _healthStyle.fontSize = 22;
                _healthStyle.fontStyle = FontStyle.Bold;
                _healthStyle.normal.textColor = Color.white;
            }
            GUI.Label(new Rect(10, 10, 300, 40), "Health: " + _playerHealth, _healthStyle);
        }

        // Ölünce nişangahı gösterme (zaten ateş edemiyoruz)
        bool dead = _playerHealth != null && _playerHealth.IsDead;

        if (crosshairImage != null && !dead)
        {
            float size = crosshairSize;

            // Az önce isabet ettiysek nişangah kısa süre büyüsün (vurduğunu anla)
            bool justHit = _rifle != null && Time.time - _rifle.LastHitTime < 0.15f;
            if (justHit) size *= 1.4f;

            // Resmi ekranın tam ortasına yerleştirecek matematik
            float posX = (Screen.width - size) / 2;
            float posY = (Screen.height - size) / 2;

            // Düşmanın üstündeyken kırmızı, değilse normal renk
            Color c = _onTarget ? targetColor : crosshairColor;
            GUI.color = new Color(c.r, c.g, c.b, 1f);

            // Resmi ekranda çiziyoruz
            GUI.DrawTexture(new Rect(posX, posY, size, size), crosshairImage, ScaleMode.ScaleToFit, true);

            // Nişangah resmi koyu renkliyse kırmızı belli olmayabilir;
            // o yüzden düşmanın üstündeyken ortaya küçük kırmızı bir nokta da koyuyoruz
            if (_onTarget)
            {
                float dot = 6f;
                GUI.color = targetColor;
                GUI.DrawTexture(new Rect((Screen.width - dot) / 2, (Screen.height - dot) / 2, dot, dot), Texture2D.whiteTexture);
            }

            GUI.color = Color.white;
        }
    }
}
