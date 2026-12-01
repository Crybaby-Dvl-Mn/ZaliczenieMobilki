using UnityEngine;

/// <summary>
/// Definiuje archetypy walki dla 6 figur szachowych zgodnie z moodboardami:
/// - Pionek: Basic Shoto (szybki, messy obrotowy atak)
/// - Kon: Rushdown (szlachcic/lokaj, wysoka mobilnosc, nieustanna presja)
/// - Wieza: Grappler (ciezki rycerz, kolos, chwyty i potezne uderzenia)
/// - Goniec: Zoner (zakapturzony mag, pociski magiczne, kontrola przestrzeni)
/// - Krolowa: All-Rounder (anielska istota, lewitacja, wielostronne ciecia)
/// - Krol: Shoto Mag (klasyczne fundamenty shoto z wybuchem magii z rozdzki)
/// </summary>
public static class FighterArchetype
{
    public static void ApplyArchetype(FighterController fighter, ChessPieceType pieceType)
    {
        if (fighter == null) return;

        switch (pieceType)
        {
            case ChessPieceType.Pawn:
                ApplyPawnShoto(fighter);
                break;
            case ChessPieceType.Knight:
                ApplyKnightRushdown(fighter);
                break;
            case ChessPieceType.Rook:
                ApplyRookGrappler(fighter);
                break;
            case ChessPieceType.Bishop:
                ApplyBishopZoner(fighter);
                break;
            case ChessPieceType.Queen:
                ApplyQueenAllRounder(fighter);
                break;
            case ChessPieceType.King:
                ApplyKingShotoMage(fighter);
                break;
        }

        Debug.Log($"[{fighter.name}] Zastosowano archetyp figury: {pieceType}");
    }

    // 1. PIONEK: Basic Shoto (Hattori Hanzo / Giermek)
    private static void ApplyPawnShoto(FighterController f)
    {
        f.moveSpeed = 5.8f;
        f.jumpForce = 13.5f;
        f.fallGravityMultiplier = 2.0f;
        f.maxAirJumps = 1;

        f.highAttack = CreateAttack("Pawn_LightSlash", AttackType.High, HitLevel.Light, 6, 4f, 0.12f,
            new Vector2(0.8f, 0.1f), new Vector2(0.9f, 0.6f), 0.04f, 0.08f, 0.12f);

        f.lowAttack = CreateAttack("Pawn_HeavyThrust", AttackType.Low, HitLevel.Medium, 12, 6f, 0.22f,
            new Vector2(0.9f, -0.2f), new Vector2(1.0f, 0.5f), 0.07f, 0.1f, 0.18f);

        // Specjalny: Wirujacy atak mieczem
        f.specialAttack = CreateAttack("Pawn_SpinAttack", AttackType.Special, HitLevel.Medium, 16, 7.5f, 0.3f,
            new Vector2(0.4f, 0.1f), new Vector2(1.5f, 1.1f), 0.06f, 0.22f, 0.25f);
    }

    // 2. KON: Rushdown (Szlachcic / Lokaj)
    private static void ApplyKnightRushdown(FighterController f)
    {
        f.moveSpeed = 7.6f;
        f.jumpForce = 14.5f;
        f.groundAcceleration = 80f;
        f.fallGravityMultiplier = 2.2f;
        f.maxAirJumps = 1;

        f.highAttack = CreateAttack("Knight_Jab", AttackType.High, HitLevel.Light, 5, 3.5f, 0.10f,
            new Vector2(0.8f, 0.2f), new Vector2(0.8f, 0.5f), 0.03f, 0.07f, 0.09f);

        f.lowAttack = CreateAttack("Knight_FierceKick", AttackType.Low, HitLevel.Medium, 11, 5.5f, 0.20f,
            new Vector2(0.9f, -0.2f), new Vector2(1.0f, 0.6f), 0.05f, 0.09f, 0.14f);

        // Specjalny: Szarza / Dash strike z szybka choreografia
        f.specialAttack = CreateAttack("Knight_RushDash", AttackType.Special, HitLevel.Hard, 18, 9f, 0.32f,
            new Vector2(1.2f, 0f), new Vector2(1.4f, 0.8f), 0.05f, 0.15f, 0.20f);
    }

    // 3. WIEZA: Grappler (Ciezki Rycerz / Zangief)
    private static void ApplyRookGrappler(FighterController f)
    {
        f.moveSpeed = 3.9f;
        f.jumpForce = 11.0f;
        f.groundAcceleration = 45f;
        f.fallGravityMultiplier = 2.6f; // Bardzo ciezki, szybko spada
        f.maxAirJumps = 1;

        f.highAttack = CreateAttack("Rook_HeavyPunch", AttackType.High, HitLevel.Medium, 12, 6f, 0.25f,
            new Vector2(0.9f, 0.1f), new Vector2(1.1f, 0.8f), 0.08f, 0.12f, 0.22f);

        f.lowAttack = CreateAttack("Rook_GroundSmash", AttackType.Low, HitLevel.Hard, 18, 9f, 0.35f,
            new Vector2(0.9f, -0.3f), new Vector2(1.2f, 0.7f), 0.12f, 0.15f, 0.28f);

        // Specjalny: Potezny Chwyt / Command Grab o druzgocacej sile
        f.specialAttack = CreateAttack("Rook_CommandGrab", AttackType.Special, HitLevel.Hard, 26, 11f, 0.45f,
            new Vector2(0.7f, 0.0f), new Vector2(1.3f, 1.2f), 0.10f, 0.18f, 0.35f);
    }

    // 4. GONIEC: Zoner (Zakapturzony Mag z Rozdzka)
    private static void ApplyBishopZoner(FighterController f)
    {
        f.moveSpeed = 4.9f;
        f.jumpForce = 13.5f;
        f.fallGravityMultiplier = 1.8f;
        f.maxAirJumps = 1;

        f.highAttack = CreateAttack("Bishop_WandStrike", AttackType.High, HitLevel.Light, 6, 3.5f, 0.14f,
            new Vector2(1.0f, 0.2f), new Vector2(1.1f, 0.5f), 0.05f, 0.09f, 0.14f);

        f.lowAttack = CreateAttack("Bishop_StaffSweep", AttackType.Low, HitLevel.Medium, 10, 5.5f, 0.20f,
            new Vector2(1.1f, -0.3f), new Vector2(1.3f, 0.6f), 0.08f, 0.11f, 0.20f);

        // Specjalny: Wystrzelenie pocisku magicznego z rozdzki
        var projAttack = CreateAttack("Bishop_MagicOrb", AttackType.Special, HitLevel.Hard, 18, 7f, 0.30f,
            new Vector2(0.9f, 0.1f), new Vector2(0.8f, 0.8f), 0.07f, 0.10f, 0.25f);
        projAttack.spawnsProjectile = true;
        projAttack.projectileSpeed = 11f;
        f.specialAttack = projAttack;
    }

    // 5. KROLOWA: All-Rounder (Anielska Istota / Lewitacja / Seth SFV)
    private static void ApplyQueenAllRounder(FighterController f)
    {
        f.moveSpeed = 6.4f;
        f.jumpForce = 15.0f;
        f.fallGravityMultiplier = 1.5f; // Anielska, plynna grawitacja / lewitacja
        f.maxAirJumps = 2; // Podwojny skok / szybowanie

        f.highAttack = CreateAttack("Queen_AngelicSlash", AttackType.High, HitLevel.Light, 8, 4.5f, 0.15f,
            new Vector2(0.9f, 0.2f), new Vector2(1.1f, 0.7f), 0.04f, 0.08f, 0.12f);

        f.lowAttack = CreateAttack("Queen_SawSweep", AttackType.Low, HitLevel.Hard, 15, 8f, 0.28f,
            new Vector2(1.0f, -0.2f), new Vector2(1.3f, 0.8f), 0.07f, 0.12f, 0.20f);

        // Specjalny: Potezny promien anielski / wielokrotne ciecie
        f.specialAttack = CreateAttack("Queen_AngelicBurst", AttackType.Special, HitLevel.Hard, 22, 10f, 0.38f,
            new Vector2(1.2f, 0.1f), new Vector2(1.6f, 1.3f), 0.08f, 0.16f, 0.28f);
    }

    // 6. KROL: Shoto Mag (Klasyczny Mag z silnym wybuchem magii)
    private static void ApplyKingShotoMage(FighterController f)
    {
        f.moveSpeed = 5.3f;
        f.jumpForce = 13.5f;
        f.fallGravityMultiplier = 2.0f;
        f.maxAirJumps = 1;

        f.highAttack = CreateAttack("King_RoyalJab", AttackType.High, HitLevel.Light, 7, 4f, 0.15f,
            new Vector2(0.8f, 0.2f), new Vector2(0.9f, 0.5f), 0.04f, 0.08f, 0.12f);

        f.lowAttack = CreateAttack("King_ScepterSmash", AttackType.Low, HitLevel.Medium, 13, 6.5f, 0.24f,
            new Vector2(0.9f, -0.2f), new Vector2(1.1f, 0.7f), 0.08f, 0.11f, 0.20f);

        // Specjalny: Krolewski Potezny Pocisk / Wybuch Magii
        var royalSpell = CreateAttack("King_RoyalMagicBlast", AttackType.Special, HitLevel.Hard, 24, 9.5f, 0.40f,
            new Vector2(0.9f, 0.2f), new Vector2(1.0f, 1.0f), 0.09f, 0.12f, 0.30f);
        royalSpell.spawnsProjectile = true;
        royalSpell.projectileSpeed = 9.5f;
        f.specialAttack = royalSpell;
    }

    private static AttackData CreateAttack(
        string name, AttackType type, HitLevel level, int dmg, float knockback, float hitstun,
        Vector2 offset, Vector2 size, float startup, float active, float recovery)
    {
        var data = ScriptableObject.CreateInstance<AttackData>();
        data.name = name;
        data.attackType = type;
        data.hitLevel = level;
        data.useDefaultsFromHitLevel = false;
        data.damage = dmg;
        data.knockbackForce = knockback;
        data.hitstunDuration = hitstun;
        data.hitboxOffset = offset;
        data.hitboxSize = size;
        data.startupTime = startup;
        data.activeTime = active;
        data.recoveryTime = recovery;
        return data;
    }
}
