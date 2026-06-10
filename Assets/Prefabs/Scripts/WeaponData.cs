using UnityEngine;

public class WeaponData : MonoBehaviour
{
    public int bulletIndex = 0;
    public float bulletSpeed = 20f;
    public float cooldownFire = 0.1f;
    public float weapon_damage = 1.1f;
    public float weapon_reloading = 2f;
    public int weapon_magazineCapacity = 15;
    public int current_magazineCapacity = 15;
    public int weapon_additional_magazineCapacity = 0;
}
