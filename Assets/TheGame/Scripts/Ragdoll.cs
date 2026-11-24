using UnityEngine;

// Bölüm 10: Ragdoll başta kapalı (Is Kinematic açık),
// karakter ölünce açılır (Is Kinematic kapanır, fizik devreye girer).
// Enemy prefab'ına ve Player (Capsule) objesine verilir.
public class Ragdoll : MonoBehaviour
{
    void Start()
    {
        DisableRagdoll();
    }

    void DisableRagdoll()
    {
        Rigidbody[] allRigidbodies = GetComponentsInChildren<Rigidbody>();

        foreach (Rigidbody r in allRigidbodies)
        {
            r.isKinematic = true;
        }
    }

    void EnableRagdoll()
    {
        Rigidbody[] allRigidbodies = GetComponentsInChildren<Rigidbody>();

        foreach (Rigidbody r in allRigidbodies)
        {
            r.isKinematic = false;
        }
    }

    public void OnDeath()
    {
        EnableRagdoll();
    }
}
