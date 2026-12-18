using System;
using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    [SerializeField] private ProjectileWeapon weapon;

    private Camera _mainCamera;

    private void Start()
    {
        _mainCamera = Camera.main;

        if (weapon == null)
        {
            weapon = GetComponent<ProjectileWeapon>();
        }
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Shoot();
        }
    }

    private void Shoot()
    {
        if (weapon == null || _mainCamera == null) return;
        
        Vector3 mousePos = _mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0f;
        
        Vector3 fireOrigin = weapon.transform.position;
        fireOrigin.z = 0f;

        Vector2 shootDirection = (mousePos - fireOrigin).normalized;
        weapon.Fire(shootDirection);
    }
}
