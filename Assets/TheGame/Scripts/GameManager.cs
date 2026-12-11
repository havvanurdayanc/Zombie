using UnityEngine;
using System.Collections;

// Bölüm 13: Oyunu kazanıp kazanmadığımızı tutar.
// Son halinde (PDF'in sonundaki gibi) sadece static değişken ve fonksiyonlar var;
// 3 dakikalık süreyi artık Helicopter scripti sayıyor.
public class GameManager : MonoBehaviour
{
    static bool _hasPlayerWon = false;

    public static bool HasPlayerWon { get { return _hasPlayerWon; } }

    // HelicopterDoors, oyuncu helikopterin kapısına değince bunu çağırır
    public static void WinPlayer()
    {
        _hasPlayerWon = true;
    }

    // Play'e her basışta sıfırla (static değişkenler bazı ayarlarda bir önceki oyundan kalabiliyor)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState()
    {
        _hasPlayerWon = false;
    }
}
