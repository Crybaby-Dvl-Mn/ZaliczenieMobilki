using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Glowny kontroler laczacy szachy i bijatyke.
/// - Zarzadza turami (zaczynaja Biale).
/// - Spawnuje figury ze skala 0.4f i rozstawia je przed kafelkami szachownicy.
/// - Obsluguje zaznaczanie figur i podswietlanie legalnych ruchow (zielony = ruch, czerwony = bicie).
/// - Zwykly ruch przesuwa figure i zmienia ture.
/// - Ruch na wrogie pole inicjuje bijatyke z podmienionymi sprite'ami wojownikow (z streetFight).
/// - Po walce: wygrana atakujacego = bicie figury; wygrana obroncy = figura zostaje, atakujacy wraca na swoje pole (1A).
/// </summary>
public class ChessGameController : MonoBehaviour
{
    public static ChessGameController Instance;

    [System.Serializable]
    public class PieceSprites
    {
        public ChessPieceType type;
        public Sprite whiteNormal;
        public Sprite whiteSelected;
        public Sprite whiteStreetFight;

        public Sprite blackNormal;
        public Sprite blackSelected;
        public Sprite blackStreetFight;
    }

    [Header("Referencje")]
    public ChessBoard board;
    public BattleManager battleManager;

    [Header("Wojownicy na arenie")]
    public FighterController player1White;
    public FighterController player2Black;

    [Header("Stan Gry")]
    public ChessPieceColor currentTurn = ChessPieceColor.White;
    public ChessPiece selectedPiece;

    [Header("Ustawienia figur na szachownicy")]
    [Tooltip("Wielkosc figur na planszy - zwiekszona 1.5x (domyslnie 1.05)")]
    public float pieceScale = 1.05f;
    public List<PieceSprites> pieceSpritesList = new List<PieceSprites>();

    [System.Serializable]
    public class PieceHealthConfig
    {
        public ChessPieceType type;
        public int maxHealth;
    }

    [Header("Statystyki Zdrowia Figur (latwa zmiana wartosci w Unity)")]
    public List<PieceHealthConfig> pieceHealthConfigs = new List<PieceHealthConfig>()
    {
        new PieceHealthConfig { type = ChessPieceType.Pawn, maxHealth = 80 },
        new PieceHealthConfig { type = ChessPieceType.Knight, maxHealth = 110 },
        new PieceHealthConfig { type = ChessPieceType.Bishop, maxHealth = 110 },
        new PieceHealthConfig { type = ChessPieceType.Rook, maxHealth = 140 },
        new PieceHealthConfig { type = ChessPieceType.Queen, maxHealth = 180 },
        new PieceHealthConfig { type = ChessPieceType.King, maxHealth = 200 }
    };

    public int GetHealthForType(ChessPieceType type)
    {
        if (pieceHealthConfigs != null)
        {
            foreach (var cfg in pieceHealthConfigs)
            {
                if (cfg.type == type) return cfg.maxHealth;
            }
        }
        return 100;
    }

    // Zmienne pamietajace stan podczas bijatyki
    private ChessPiece _pendingAttackerPiece;
    private ChessPiece _pendingDefenderPiece;
    private ChessTile _pendingOriginTile;
    private ChessTile _pendingTargetTile;
    private List<ChessTile> _currentValidMoves = new List<ChessTile>();

    void Awake()
    {
        Instance = this;
        // Zwiekszenie skali figur o 1.5x jesli w scenie zachowala sie stara skala (np. 0.7f -> 1.05f)
        if (pieceScale < 1.0f)
        {
            pieceScale *= 1.5f;
        }
    }

    void Start()
    {
        if (board == null) board = ChessBoard.Instance != null ? ChessBoard.Instance : FindFirstObjectByType<ChessBoard>();
        if (battleManager == null) battleManager = BattleManager.Instance != null ? BattleManager.Instance : FindFirstObjectByType<BattleManager>();

        FindFightersIfNull();

        if (board != null)
        {
            board.InitializeBoard();
            SpawnAndSetupPieces();
        }

        Debug.Log("[Szachy] Gra rozpoczeta! Tura: BIALE (Gracz 1).");
    }

    void FindFightersIfNull()
    {
        if (player1White == null)
        {
            var p1 = GameObject.Find("P1");
            if (p1 != null) player1White = p1.GetComponent<FighterController>();
        }
        if (player2Black == null)
        {
            var p2 = GameObject.Find("P2");
            if (p2 != null) player2Black = p2.GetComponent<FighterController>();
        }
        if (battleManager != null)
        {
            if (player1White == null) player1White = battleManager.player1;
            if (player2Black == null) player2Black = battleManager.player2;
        }
    }

    // =========================================================================
    // SPAWNOWANIE I ROZSTAWIANIE FIGUR
    // =========================================================================

    [ContextMenu("Rozstaw figury na szachownicy")]
    public void SpawnAndSetupPieces()
    {
        if (board == null) board = FindFirstObjectByType<ChessBoard>();
        if (board == null)
        {
            Debug.LogError("[ChessGameController] Brak ChessBoard!");
            return;
        }

        // Rodzic figur: najlepiej umiescic go obok Chessboard (pod CheesGame), aby nie dziedziczyl splaszczonej skali Z
        Transform parentTransform = board.transform.parent != null ? board.transform.parent : board.transform;

        // Znajdz i wyczysc stary PiecesRoot niezaleznie od tego czy byl pod CheesGame czy Chessboard
        Transform existingRoot = parentTransform.Find("PiecesRoot");
        if (existingRoot == null && board.transform != parentTransform)
        {
            existingRoot = board.transform.Find("PiecesRoot");
        }
        if (existingRoot == null)
        {
            var oldGO = GameObject.Find("PiecesRoot");
            if (oldGO != null) existingRoot = oldGO.transform;
        }

        if (existingRoot != null)
        {
            if (Application.isPlaying) Destroy(existingRoot.gameObject);
            else DestroyImmediate(existingRoot.gameObject);
        }

        GameObject rootGO = new GameObject("PiecesRoot");
        rootGO.transform.SetParent(parentTransform, false);
        rootGO.transform.localScale = Vector3.one;

        // Wyczysc referencje na polach
        for (int r = 0; r < 8; r++)
        {
            for (int c = 0; c < 8; c++)
            {
                var t = board.GetTile(r, c);
                if (t != null) t.CurrentPiece = null;
            }
        }

        ChessPieceType[] backRank = new ChessPieceType[]
        {
            ChessPieceType.Rook,
            ChessPieceType.Knight,
            ChessPieceType.Bishop,
            ChessPieceType.Queen,
            ChessPieceType.King,
            ChessPieceType.Bishop,
            ChessPieceType.Knight,
            ChessPieceType.Rook
        };

        // 1. Czarne figury (Row 0 i Row 1)
        for (int c = 0; c < 8; c++)
        {
            SpawnPiece(backRank[c], ChessPieceColor.Black, 0, c, rootGO.transform);
            SpawnPiece(ChessPieceType.Pawn, ChessPieceColor.Black, 1, c, rootGO.transform);
        }

        // 2. Biale figury (Row 6 i Row 7)
        for (int c = 0; c < 8; c++)
        {
            SpawnPiece(ChessPieceType.Pawn, ChessPieceColor.White, 6, c, rootGO.transform);
            SpawnPiece(backRank[c], ChessPieceColor.White, 7, c, rootGO.transform);
        }

        Debug.Log($"[ChessGameController] 32 figury rozstawione w skali {pieceScale} przed plansza!");
    }

    private void SpawnPiece(ChessPieceType type, ChessPieceColor color, int row, int col, Transform parent)
    {
        ChessTile tile = board.GetTile(row, col);
        if (tile == null) return;

        string pieceName = $"{color}_{type}_{tile.coordinateNotation}";
        GameObject go = new GameObject(pieceName);
        go.transform.SetParent(parent, true); // zachowujemy prawidlowa skale swiata
        go.transform.position = tile.GetPieceStandPosition();
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * pieceScale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 15; // Wyzszy order gwarantuje wyswietlanie nad plansza

        var piece = go.AddComponent<ChessPiece>();
        piece.pieceType = type;
        piece.pieceColor = color;
        piece.currentTile = tile;
        piece.hasMoved = false;
        piece.InitializeHealth(GetHealthForType(type));

        // BoxCollider dopasowany do figury, aby klikniecie bezposrednio w sylwetke pionka/figury dzialalo natychmiast
        var boxCol = go.AddComponent<BoxCollider>();
        boxCol.size = new Vector3(1.2f, 1.4f, 0.5f);
        boxCol.center = Vector3.zero;
        boxCol.isTrigger = false;

        PieceSprites sprites = GetSpritesForType(type);
        if (sprites != null)
        {
            piece.normalSprite = (color == ChessPieceColor.White) ? sprites.whiteNormal : sprites.blackNormal;
            piece.selectedSprite = (color == ChessPieceColor.White) ? sprites.whiteSelected : sprites.blackSelected;
            piece.streetFightSprite = (color == ChessPieceColor.White) ? sprites.whiteStreetFight : sprites.blackStreetFight;

            sr.sprite = piece.normalSprite;
        }

        tile.CurrentPiece = piece;
    }

    public PieceSprites GetSpritesForType(ChessPieceType type)
    {
        foreach (var p in pieceSpritesList)
        {
            if (p.type == type) return p;
        }
        return null;
    }

    // =========================================================================
    // OBSLUGA INTERAKCJI Z POLAMI
    // =========================================================================

    public void OnTileClicked(ChessTile tile)
    {
        if (tile == null) return;
        if (battleManager != null && battleManager.IsBattleActive) return;

        Debug.Log($"[Szachy] Kliknieto pole: {tile.coordinateNotation} (Rzad: {tile.row + 1}, Kolumna: {tile.col + 1}) | Figura: {(tile.CurrentPiece != null ? $"{tile.CurrentPiece.pieceColor} {tile.CurrentPiece.pieceType}" : "Brak")} | Tura: {currentTurn}");

        // 1. Gracz klika w swoja figure
        if (tile.CurrentPiece != null && tile.CurrentPiece.pieceColor == currentTurn)
        {
            if (selectedPiece == tile.CurrentPiece)
            {
                Debug.Log($"[Szachy] Odznaczono figure: {tile.CurrentPiece.pieceColor} {tile.CurrentPiece.pieceType}");
                DeselectPiece();
                return;
            }

            SelectPiece(tile.CurrentPiece);
            return;
        }

        // 2. Gracz ma juz zaznaczona figure i klika w pole docelowe
        if (selectedPiece != null)
        {
            if (_currentValidMoves.Contains(tile))
            {
                if (tile.CurrentPiece == null)
                {
                    ExecuteNormalMove(selectedPiece, tile);
                }
                else if (tile.CurrentPiece.pieceColor != currentTurn)
                {
                    StartBattleCapture(selectedPiece, tile);
                }
            }
            else
            {
                Debug.Log($"[Szachy] Pole {tile.coordinateNotation} nie jest dozwolonym ruchem dla {selectedPiece.pieceType}. Odznaczam.");
                DeselectPiece();
            }
        }
        else
        {
            if (tile.CurrentPiece != null && tile.CurrentPiece.pieceColor != currentTurn)
            {
                Debug.LogWarning($"[Szachy] Nie Twoja tura! Teraz ruch ma: {currentTurn}.");
            }
        }
    }

    private void SelectPiece(ChessPiece piece)
    {
        DeselectPiece();

        selectedPiece = piece;
        selectedPiece.SetSelected(true);
        if (selectedPiece.currentTile != null)
        {
            selectedPiece.currentTile.SetHighlight(ChessTile.HighlightState.Selected);
        }

        _currentValidMoves = selectedPiece.GetValidMoves(board);
        Debug.Log($"[Szachy] Zaznaczono: {piece.pieceColor} {piece.pieceType} na {piece.currentTile?.coordinateNotation}. Dozwolonych ruchow: {_currentValidMoves.Count}");

        foreach (var tile in _currentValidMoves)
        {
            if (tile.CurrentPiece != null && tile.CurrentPiece.pieceColor != currentTurn)
            {
                tile.SetHighlight(ChessTile.HighlightState.Attack); // Czerwony = bicie
            }
            else
            {
                tile.SetHighlight(ChessTile.HighlightState.ValidMove); // Zielony = ruch
            }
        }
    }

    private void DeselectPiece()
    {
        if (selectedPiece != null)
        {
            selectedPiece.SetSelected(false);
            selectedPiece = null;
        }

        if (board != null)
        {
            board.ClearAllHighlights();
        }

        _currentValidMoves.Clear();
    }

    // =========================================================================
    // RUCH STANDARDOWY
    // =========================================================================

    private void ExecuteNormalMove(ChessPiece piece, ChessTile targetTile)
    {
        ChessTile originTile = piece.currentTile;
        if (originTile != null) originTile.CurrentPiece = null;

        targetTile.CurrentPiece = piece;
        piece.currentTile = targetTile;
        piece.transform.position = targetTile.GetPieceStandPosition();
        piece.hasMoved = true;

        Debug.Log($"[Szachy] Ruch: {piece.pieceColor} {piece.pieceType} na {targetTile.coordinateNotation}");

        DeselectPiece();
        SwitchTurn();
    }

    // =========================================================================
    // RUCH Z BICIEM -> BIJATYKA
    // =========================================================================

    private void StartBattleCapture(ChessPiece attacker, ChessTile targetTile)
    {
        _pendingAttackerPiece = attacker;
        _pendingDefenderPiece = targetTile.CurrentPiece;
        _pendingOriginTile = attacker.currentTile;
        _pendingTargetTile = targetTile;

        Debug.Log($"[Szachy/Bijatyka] WALKA! Atakujacy: {attacker.pieceColor} {attacker.pieceType} vs Obronca: {_pendingDefenderPiece.pieceColor} {_pendingDefenderPiece.pieceType} na polu {targetTile.coordinateNotation}!");

        DeselectPiece();

        FindFightersIfNull();
        SetupFightersSpritesForBattle();

        if (battleManager == null)
        {
            Debug.LogError("[ChessGameController] Brak BattleManager w scenie!");
            return;
        }

        // NAJPIERW uruchamiamy bitwe (ResetForBattle wyzeruje caly stan walczacych),
        // POTEM ustawiamy HP i archetyp figury - w tej kolejnosci HP nie zostanie nadpisane.
        if (currentTurn == ChessPieceColor.White)
        {
            battleManager.StartBattle(player1White, player2Black, OnBattleFinished);
        }
        else
        {
            battleManager.StartBattle(player2Black, player1White, OnBattleFinished);
        }

        // Przypisanie dokladnego stanu zdrowia i archetypow walki PO RESECIE (Smash feel & 3-attack system)
        ChessPiece whitePiece = (_pendingAttackerPiece.pieceColor == ChessPieceColor.White) ? _pendingAttackerPiece : _pendingDefenderPiece;
        ChessPiece blackPiece = (_pendingAttackerPiece.pieceColor == ChessPieceColor.Black) ? _pendingAttackerPiece : _pendingDefenderPiece;

        if (player1White != null && whitePiece != null)
        {
            player1White.Health.SetHealth(whitePiece.currentHealth, whitePiece.maxHealth);
            player1White.ApplyArchetype(whitePiece.pieceType);
            Debug.Log($"[Szachy/Bijatyka] Ustawiono HP i Archetyp ({whitePiece.pieceType}) dla P1 (Bialy): {whitePiece.currentHealth}/{whitePiece.maxHealth}");
        }

        if (player2Black != null && blackPiece != null)
        {
            player2Black.Health.SetHealth(blackPiece.currentHealth, blackPiece.maxHealth);
            player2Black.ApplyArchetype(blackPiece.pieceType);
            Debug.Log($"[Szachy/Bijatyka] Ustawiono HP i Archetyp ({blackPiece.pieceType}) dla P2 (Czarny): {blackPiece.currentHealth}/{blackPiece.maxHealth}");
        }
    }

    private void SetupFightersSpritesForBattle()
    {
        if (_pendingAttackerPiece == null || _pendingDefenderPiece == null) return;

        ChessPiece whitePiece = (_pendingAttackerPiece.pieceColor == ChessPieceColor.White) ? _pendingAttackerPiece : _pendingDefenderPiece;
        ChessPiece blackPiece = (_pendingAttackerPiece.pieceColor == ChessPieceColor.Black) ? _pendingAttackerPiece : _pendingDefenderPiece;

        if (player1White != null && whitePiece != null && whitePiece.streetFightSprite != null)
        {
            player1White.SetFighterSprite(whitePiece.streetFightSprite);
            Debug.Log($"[Bijatyka] Ustawiono sprite P1 (Bialy): {whitePiece.streetFightSprite.name}");
        }

        if (player2Black != null && blackPiece != null && blackPiece.streetFightSprite != null)
        {
            player2Black.SetFighterSprite(blackPiece.streetFightSprite);
            Debug.Log($"[Bijatyka] Ustawiono sprite P2 (Czarny): {blackPiece.streetFightSprite.name}");
        }
    }

    private void OnBattleFinished(bool attackerWon)
    {
        if (_pendingAttackerPiece == null || _pendingDefenderPiece == null) return;

        ChessPiece winnerPiece = attackerWon ? _pendingAttackerPiece : _pendingDefenderPiece;
        ChessPiece loserPiece = attackerWon ? _pendingDefenderPiece : _pendingAttackerPiece;

        FighterController winnerFighter = (winnerPiece.pieceColor == ChessPieceColor.White) ? player1White : player2Black;
        int remainingWinnerHp = Mathf.Max(1, winnerFighter != null ? winnerFighter.Health.currentHealth : 1);
        winnerPiece.currentHealth = remainingWinnerHp;

        // Leczenie 50% brakujacego zdrowia wygranej figury
        winnerPiece.HealAfterVictory(0.5f);

        if (attackerWon)
        {
            Debug.Log($"[Szachy/Bijatyka] Atakujacy ({_pendingAttackerPiece.pieceColor} {_pendingAttackerPiece.pieceType}) WYGRAL! Figura {_pendingDefenderPiece.pieceColor} {_pendingDefenderPiece.pieceType} zostaje zbita.");

            // SPRAWDZENIE ZWYCIESTWA W GRZE: Czy zbito Krola?
            if (_pendingDefenderPiece.pieceType == ChessPieceType.King)
            {
                Debug.Log($"[Szachy/Bijatyka] KROL {_pendingDefenderPiece.pieceColor} ZOSTAL ZBITY! KONIEC GRY!");

                Destroy(_pendingDefenderPiece.gameObject);
                if (_pendingOriginTile != null) _pendingOriginTile.CurrentPiece = null;
                _pendingTargetTile.CurrentPiece = _pendingAttackerPiece;
                _pendingAttackerPiece.currentTile = _pendingTargetTile;
                _pendingAttackerPiece.transform.position = _pendingTargetTile.GetPieceStandPosition();
                _pendingAttackerPiece.hasMoved = true;

                ChessPieceColor matchWinner = _pendingAttackerPiece.pieceColor;
                _pendingAttackerPiece = null;
                _pendingDefenderPiece = null;
                _pendingOriginTile = null;
                _pendingTargetTile = null;

                WinScreenUI.ShowWin(matchWinner);
                return;
            }

            Destroy(_pendingDefenderPiece.gameObject);

            if (_pendingOriginTile != null) _pendingOriginTile.CurrentPiece = null;
            _pendingTargetTile.CurrentPiece = _pendingAttackerPiece;
            _pendingAttackerPiece.currentTile = _pendingTargetTile;
            _pendingAttackerPiece.transform.position = _pendingTargetTile.GetPieceStandPosition();
            _pendingAttackerPiece.hasMoved = true;
        }
        else
        {
            Debug.Log($"[Szachy/Bijatyka] Obronca ({_pendingDefenderPiece.pieceColor} {_pendingDefenderPiece.pieceType}) WYGRAL! Atakujacy wraca na swoje pole.");

            // Atakujacy wraca na swoje pole z czesciowo zregenerowanym zdrowiem (25% max HP)
            _pendingAttackerPiece.currentHealth = Mathf.Max(1, Mathf.RoundToInt(_pendingAttackerPiece.maxHealth * 0.25f));

            _pendingAttackerPiece.transform.position = _pendingOriginTile.GetPieceStandPosition();
            _pendingAttackerPiece.currentTile = _pendingOriginTile;
            _pendingOriginTile.CurrentPiece = _pendingAttackerPiece;
        }

        _pendingAttackerPiece = null;
        _pendingDefenderPiece = null;
        _pendingOriginTile = null;
        _pendingTargetTile = null;

        SwitchTurn();
    }

    private void SwitchTurn()
    {
        currentTurn = (currentTurn == ChessPieceColor.White) ? ChessPieceColor.Black : ChessPieceColor.White;
        string turnName = (currentTurn == ChessPieceColor.White) ? "BIALE (Gracz 1)" : "CZARNE (Gracz 2)";
        Debug.Log($"[Szachy] Tura: {turnName}");
    }
}
