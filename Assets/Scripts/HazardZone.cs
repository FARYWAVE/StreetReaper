using System;
using UnityEngine;

public class HazardZone : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent<HealthComponent>(out HealthComponent healthComponent))
        {
            healthComponent.Kill();
        }
    }
}
