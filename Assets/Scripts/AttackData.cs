using UnityEngine;

public enum AttackType { High, Low, Special } // High = reka / lekki, Low = kopniecie / mocny, Special = cios specjalny klasy

[CreateAssetMenu(fileName = "NewAttack", menuName = "Fighting/Attack Data")]
public class AttackData : ScriptableObject
{
    [Header("Typ ataku")]
    public AttackType attackType = AttackType.High;
    public HitLevel hitLevel = HitLevel.Light;

    [Header("Obrazenia i odepchniecie")]
    [Tooltip("Jesli true, uzywa domyslnych wartosci z HitLevelDefaults. Jesli false - uzywa pol ponizej.")]
    public bool useDefaultsFromHitLevel = true;

    public int damage = 5;
    public float knockbackForce = 3f;
    public float hitstunDuration = 0.15f;

    [Header("Hitbox")]
    [Tooltip("Przesuniecie hitboxa wzgledem postaci. X dodatni = w strone patrzenia.")]
    public Vector2 hitboxOffset = new Vector2(0.8f, 0f);
    public Vector2 hitboxSize = new Vector2(0.8f, 0.6f);

    [Header("Timing")]
    [Tooltip("Po jakim czasie od startu ataku hitbox sie aktywuje.")]
    public float startupTime = 0.05f;
    [Tooltip("Jak dlugo hitbox jest aktywny.")]
    public float activeTime = 0.1f;
    [Tooltip("Po ataku - cooldown, zanim mozna zaatakowac ponownie.")]
    public float recoveryTime = 0.2f;

    [Header("Pocisk (np. dla Zoner / Mag)")]
    public bool spawnsProjectile = false;
    public float projectileSpeed = 10f;
    public float projectileLifetime = 3f;

    // Wyliczone wartosci - uzywane przez AttackExecutor
    public int GetDamage() =>
        useDefaultsFromHitLevel ? HitLevelDefaults.GetDamage(hitLevel) : damage;

    public float GetKnockbackForce() =>
        useDefaultsFromHitLevel ? HitLevelDefaults.GetKnockbackForce(hitLevel) : knockbackForce;

    public float GetHitstunDuration() =>
        useDefaultsFromHitLevel ? HitLevelDefaults.GetHitstunDuration(hitLevel) : hitstunDuration;
}
