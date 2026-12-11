using UnityEngine;
using System.Collections;

// Bölüm 13: Helikopterin kapısındaki "Is Trigger" collider'a verilir
// (DoorsRight ve DoorsLeft objeleri). Oyuncu değince oyunu kazanır.
public class HelicopterDoors : MonoBehaviour
{
    void OnTriggerEnter(Collider c)
    {
        TryWin(c);
    }

    // Ekstra: oyuncu helikopter inerken zaten kapının yanında bekliyorsa
    // OnTriggerEnter bir daha çalışmaz; o yüzden içeride durmayı da kontrol ediyoruz.
    void OnTriggerStay(Collider c)
    {
        TryWin(c);
    }

    void TryWin(Collider c)
    {
        if (GameManager.HasPlayerWon) return;

        if (c.transform.root.tag == "Player")
        {
            // Ekstra: helikopter havadayken kapısına zıplayıp kazanmak olmasın
            Helicopter heli = GetComponentInParent<Helicopter>();
            if (heli != null && !heli.HasLanded) return;

            // Ekstra: ölü oyuncu kazanamaz
            Health h = c.transform.root.GetComponent<Health>();
            if (h != null && h.IsDead) return;

            GameManager.WinPlayer();
        }
    }
}
