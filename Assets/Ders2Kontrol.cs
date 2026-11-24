using UnityEngine;

public class Ders2Kontrol : MonoBehaviour
{
    int oyuncuCani = 100;

    void Start()
    {
        Debug.Log("--- DÖNGÜ ÖRNEĞİ ---");
        // 1'den 5'e kadar sayan FOR döngüsü
        for (int i = 1; i <= 5; i++)
        {
            Debug.Log("Mermi atıldı! Atış sayısı: " + i);
        }

        Debug.Log("--- FONKSİYON ÇAĞIRMA ÖRNEĞİ ---");
        // Kendi yazdığımız fonksiyonu çağırıyoruz
        HasarAl(20);
        HasarAl(35);
    }

    // Bizim yazdığımız özel fonksiyon (Method)
    void HasarAl(int vurulanHasar)
    {
        oyuncuCani = oyuncuCani - vurulanHasar;
        Debug.Log(vurulanHasar + " kadar hasar alındı. Kalan Can: " + oyuncuCani);

        if (oyuncuCani <= 0)
        {
            Debug.Log("Karakter öldü!");
        }
    }
}