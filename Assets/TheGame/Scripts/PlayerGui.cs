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

    void OnGUI()
    {
        if (crosshairImage != null)
        {
            // Resmi ekranın tam ortasına yerleştirecek matematik
            float posX = (Screen.width - crosshairSize) / 2;
            float posY = (Screen.height - crosshairSize) / 2;

            // Şeffaflığı ve rengi ayarlıyoruz
            GUI.color = new Color(crosshairColor.r, crosshairColor.g, crosshairColor.b, 1f);

            // Resmi ekranda çiziyoruz
            GUI.DrawTexture(new Rect(posX, posY, crosshairSize, crosshairSize), crosshairImage, ScaleMode.ScaleToFit, true);
        }
    }
}