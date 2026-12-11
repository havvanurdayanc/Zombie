using UnityEngine;
using System.Collections;

// Bölüm 13: Öldürülen zombi sayısını tutar. Player (Capsule) objesine verilir.
public class PlayerStats : MonoBehaviour
{
    int _zombiesKilled = 0;
    public int ZombiesKilled { get { return _zombiesKilled; } set { _zombiesKilled = value; } }
}
