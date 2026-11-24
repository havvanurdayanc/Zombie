using UnityEngine;

public class Health : MonoBehaviour
{
    [SerializeField]
    int _maximumHealth = 100;

    int _currentHealth = 0;

    void Start()
    {
        _currentHealth = _maximumHealth;
    }

    public void Damage(int damageValue)
    {
        _currentHealth -= damageValue;

        // Can 0 veya altına düştüğünde düşmanı sahneden sil
        if (_currentHealth <= 0)
        {
            Destroy(gameObject);
        }
    }
}