using UnityEngine;

/// <summary>
/// Mobilne UI - sterowanie Graczem 2 (P2) przez przyciski ekranowe.
/// </summary>
public class MobileUI : MonoBehaviour
{
    [Header("Gracz kontrolowany przez przyciski (P2)")]
    public FighterController player2;

    void Start()
    {
        FindPlayer2();
    }

    void OnEnable()
    {
        // Po kazdym wlaczeniu (np. po przelaczeniu z szachow na bijatyce)
        // upewniamy sie ze mamy referencje do P2
        FindPlayer2();
    }

    void FindPlayer2()
    {
        if (player2 != null) return;

        var p2Obj = GameObject.Find("P2");
        if (p2Obj != null)
            player2 = p2Obj.GetComponent<FighterController>();

        if (player2 == null)
        {
            // Szukaj po nazwie zawierajacej Player2 lub player2
            var all = FindObjectsByType<FighterController>(FindObjectsSortMode.None);
            foreach (var f in all)
            {
                if (f.name.Contains("P2") || f.name.Contains("Player2") || f.name.Contains("player2"))
                {
                    player2 = f;
                    break;
                }
            }
        }

        if (player2 != null)
            Debug.Log($"[MobileUI] Znaleziono gracza P2: {player2.name}");
        else
            Debug.LogWarning("[MobileUI] NIE znaleziono gracza P2!");
    }

    public void OnLeftDown()
    {
        if (player2 != null) player2.MobilePressLeft(true);
    }

    public void OnLeftUp()
    {
        if (player2 != null) player2.MobilePressLeft(false);
    }

    public void OnRightDown()
    {
        if (player2 != null) player2.MobilePressRight(true);
    }

    public void OnRightUp()
    {
        if (player2 != null) player2.MobilePressRight(false);
    }

    public void OnJump()
    {
        if (player2 != null) player2.MobileJump();
    }

    public void OnHighAttack()
    {
        if (player2 != null) player2.MobileHighAttack();
    }

    public void OnLowAttack()
    {
        if (player2 != null) player2.MobileLowAttack();
    }

    public void OnSpecialAttack()
    {
        if (player2 != null) player2.MobileSpecialAttack();
    }
}
