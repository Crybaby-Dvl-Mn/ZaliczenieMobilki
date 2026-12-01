using System;
using System.Collections;
using UnityEngine;

public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance;

    [Header("Walka")]
    public FighterController player1;
    public FighterController player2;
    public Transform spawnPoint1;
    public Transform spawnPoint2;

    [Header("UI Walki")]
    [Tooltip("Panel MobileUI / Canvases - wlaczany w trakcie bijatyki i chowany podczas szachow.")]
    public GameObject mobileUIObject;

    [Header("Dogrywka")]
    [Tooltip("Okno czasowe, w ktorym dwa KO sa traktowane jako jednoczesne.")]
    public float drawWindow = 0.5f;
    public float overtimeDelay = 1f;

    [Header("Kamery")]
    public Camera chessCamera;
    public Camera battleCamera;

    [Header("Debug")]
    public bool logEvents = true;

    private float? _firstKoTime;
    private FighterController _firstKoLoser;
    private bool _battleEnded;
    private bool _battleActive;
    private FighterController _attacker;
    private FighterController _defender;
    private Action<bool> _onBattleFinished;

    public bool IsBattleActive => _battleActive;

    void Awake()
    {
        Instance = this;
        if (battleCamera != null) battleCamera.enabled = false;
        if (chessCamera != null) chessCamera.enabled = true;

        FindReferencesIfNull();

        // Mobile UI powinno byc schowane podczas gry w szachy
        if (mobileUIObject != null)
        {
            mobileUIObject.SetActive(false);
        }
    }

    void Start()
    {
        FindReferencesIfNull();

        if (mobileUIObject != null)
        {
            mobileUIObject.SetActive(false);
        }
    }

    void FindReferencesIfNull()
    {
        if (player1 == null)
        {
            var p1Obj = GameObject.Find("P1");
            if (p1Obj != null) player1 = p1Obj.GetComponent<FighterController>();
        }

        if (player2 == null)
        {
            var p2Obj = GameObject.Find("P2");
            if (p2Obj != null) player2 = p2Obj.GetComponent<FighterController>();
        }

        if (mobileUIObject == null)
        {
            mobileUIObject = GameObject.Find("MobileUI_Canvas");
            if (mobileUIObject == null)
            {
                var mUI = FindFirstObjectByType<MobileUI>();
                if (mUI != null) mobileUIObject = mUI.gameObject;
            }
        }
    }

    /// <summary>
    /// Startuje walke. onFinished(true) = atakujacy wygral, onFinished(false) = atakujacy przegral.
    /// </summary>
    public void StartBattle(
        FighterController attackerFighter,
        FighterController defenderFighter,
        Action<bool> onFinished)
    {
        if (_battleActive)
        {
            Debug.LogWarning("[BattleManager] Walka juz trwa - ignoruje StartBattle.");
            return;
        }

        FindReferencesIfNull();

        _attacker = attackerFighter;
        _defender = defenderFighter;
        _onBattleFinished = onFinished;

        _battleEnded = false;
        _battleActive = true;
        _firstKoTime = null;
        _firstKoLoser = null;

        _attacker.opponent = _defender;
        _defender.opponent = _attacker;

        _attacker.Health.OnDeath += HandleDeath;
        _defender.Health.OnDeath += HandleDeath;

        // P1 (Bialy) zawsze po lewej (spawnPoint1), P2 (Czarny) zawsze po prawej (spawnPoint2)
        if (player1 != null)
        {
            player1.ResetForBattle(spawnPoint1 != null ? spawnPoint1.position : player1.transform.position);
        }
        if (player2 != null)
        {
            player2.ResetForBattle(spawnPoint2 != null ? spawnPoint2.position : player2.transform.position);
        }

        // Przelaczenie kamer
        if (chessCamera != null) chessCamera.enabled = false;
        if (battleCamera != null) battleCamera.enabled = true;

        // Pokazanie Mobile UI i paskow zycia podczas walki
        if (mobileUIObject != null) mobileUIObject.SetActive(true);

        if (logEvents) Debug.Log($"[BattleManager] Walka rozpoczeta! Atakujacy: {_attacker.name}, Obronca: {_defender.name}");
    }

    void HandleDeath(Health deadHealth)
    {
        if (!_battleActive || _battleEnded) return;

        FighterController loser =
            deadHealth == _attacker.Health ? _attacker :
            deadHealth == _defender.Health ? _defender : null;
        if (loser == null) return;

        if (_firstKoTime == null)
        {
            _firstKoTime = Time.time;
            _firstKoLoser = loser;
            loser.DisableInput();
            if (logEvents) Debug.Log($"[BattleManager] Pierwsze KO: {loser.name}");
        }
        else
        {
            if (Time.time - _firstKoTime.Value <= drawWindow)
            {
                if (logEvents) Debug.Log("[BattleManager] Drugie KO w oknie dogrywki - DOGRYWKA!");
                StartCoroutine(Overtime());
            }
            else
            {
                FighterController winner = (_firstKoLoser == _attacker) ? _defender : _attacker;
                EndBattle(winner);
            }
        }
    }

    void Update()
    {
        if (!_battleActive || _battleEnded || _firstKoTime == null) return;

        if (Time.time - _firstKoTime.Value > drawWindow)
        {
            FighterController winner = (_firstKoLoser == _attacker) ? _defender : _attacker;
            EndBattle(winner);
        }
    }

    IEnumerator Overtime()
    {
        yield return new WaitForSeconds(overtimeDelay);

        _firstKoTime = null;
        _firstKoLoser = null;

        // Odrodzenie na pozycjach startowych
        if (player1 != null)
        {
            player1.ResetForBattle(spawnPoint1 != null ? spawnPoint1.position : player1.transform.position);
        }
        if (player2 != null)
        {
            player2.ResetForBattle(spawnPoint2 != null ? spawnPoint2.position : player2.transform.position);
        }

        if (logEvents) Debug.Log("[BattleManager] Dogrywka - gracze odrodzeni!");
    }

    void EndBattle(FighterController winner)
    {
        _battleEnded = true;
        _battleActive = false;

        _attacker.Health.OnDeath -= HandleDeath;
        _defender.Health.OnDeath -= HandleDeath;

        _attacker.DisableInput();
        _defender.DisableInput();

        FighterController loser = (winner == _attacker) ? _defender : _attacker;
        if (winner != null) winner.TriggerVictory();
        if (loser != null) loser.TriggerDefeat();

        bool attackerWon = (winner == _attacker);

        // Reset pozycji wojownikow na spawn pointy (gotowi na nastepna walke)
        if (player1 != null && spawnPoint1 != null)
        {
            player1.transform.position = spawnPoint1.position;
            if (player1.GetComponent<Rigidbody2D>() != null)
                player1.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        }
        if (player2 != null && spawnPoint2 != null)
        {
            player2.transform.position = spawnPoint2.position;
            if (player2.GetComponent<Rigidbody2D>() != null)
                player2.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        }

        // Przelaczenie kamer z powrotem na szachownice
        if (battleCamera != null) battleCamera.enabled = false;
        if (chessCamera != null) chessCamera.enabled = true;

        // Ukrycie Mobile UI po zakonczeniu walki
        if (mobileUIObject != null) mobileUIObject.SetActive(false);

        if (logEvents) Debug.Log($"[BattleManager] Koniec walki. Zwyciezca: {winner.name} (Atakujacy wygral: {attackerWon})");

        var callback = _onBattleFinished;
        _onBattleFinished = null;
        callback?.Invoke(attackerWon);
    }
}
