using System.Collections.Generic;
using UnityEngine;

public enum ChessPieceType
{
    Pawn,
    Rook,
    Knight,
    Bishop,
    Queen,
    King
}

public enum ChessPieceColor
{
    White,
    Black
}

/// <summary>
/// Reprezentuje pojedyncza figure szachowa na planszy.
/// Przechowuje typ, kolor, aktualne pole, sprite'y (zwykly, zaznaczony oraz do bijatyki)
/// oraz zasady poruszania sie w szachach.
/// </summary>
public class ChessPiece : MonoBehaviour
{
    [Header("Wlasciwosci")]
    public ChessPieceType pieceType;
    public ChessPieceColor pieceColor;
    public ChessTile currentTile;
    public bool hasMoved = false;

    [Header("Grafiki (Szachy)")]
    public Sprite normalSprite;
    public Sprite selectedSprite;

    [Header("Grafika w Bijatyce (Street Fight)")]
    public Sprite streetFightSprite;

    [Header("Zdrowie Figur")]
    [Tooltip("Maksymalne punkty zycia tej figury.")]
    public int maxHealth = 100;
    [Tooltip("Aktualne punkty zycia zapamietywane pomiedzy walkami.")]
    public int currentHealth = 100;

    public void InitializeHealth(int maxHp)
    {
        maxHealth = Mathf.Max(1, maxHp);
        currentHealth = maxHealth;
    }

    /// <summary>
    /// Leczy procent brakujacego zdrowia (domyslnie 50%) po wygranej walce.
    /// </summary>
    public void HealAfterVictory(float healPercent = 0.5f)
    {
        if (currentHealth < maxHealth)
        {
            int missing = maxHealth - currentHealth;
            int healAmount = Mathf.RoundToInt(missing * healPercent);
            currentHealth = Mathf.Min(maxHealth, currentHealth + Mathf.Max(1, healAmount));
            Debug.Log($"[{pieceColor} {pieceType}] Wyleczono +{healAmount} HP po wygranej walce! Stan: {currentHealth}/{maxHealth}");
        }
    }

    private SpriteRenderer _sr;

    void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        if (_sr == null)
        {
            _sr = gameObject.AddComponent<SpriteRenderer>();
        }
        if (_sr.sortingOrder < 15)
        {
            _sr.sortingOrder = 15;
        }
        EnsureCollider();
    }

    public void EnsureCollider()
    {
        if (GetComponent<Collider>() == null)
        {
            var boxCol = gameObject.AddComponent<BoxCollider>();
            boxCol.size = new Vector3(1.2f, 1.4f, 0.5f);
            boxCol.center = Vector3.zero;
            boxCol.isTrigger = false;
        }
    }

    public void SetSelected(bool isSelected)
    {
        if (_sr == null) _sr = GetComponent<SpriteRenderer>();
        if (_sr == null) return;

        if (isSelected && selectedSprite != null)
        {
            _sr.sprite = selectedSprite;
        }
        else if (normalSprite != null)
        {
            _sr.sprite = normalSprite;
        }
    }

    /// <summary>
    /// Sprawdza czy dany ruch na pole docelowe jest zgodny z zasadami szachowymi.
    /// </summary>
    public bool CanMoveTo(ChessTile target, ChessBoard board)
    {
        if (target == null || currentTile == null) return false;
        if (target == currentTile) return false;

        // Nie mozna bic wlasnych figur
        if (target.CurrentPiece != null && target.CurrentPiece.pieceColor == this.pieceColor)
            return false;

        int fromRow = currentTile.row;
        int fromCol = currentTile.col;
        int toRow = target.row;
        int toCol = target.col;

        int dRow = toRow - fromRow;
        int dCol = toCol - fromCol;

        switch (pieceType)
        {
            case ChessPieceType.Pawn:
                return ValidatePawnMove(fromRow, fromCol, toRow, toCol, target, board);

            case ChessPieceType.Rook:
                return ValidateStraightMove(fromRow, fromCol, toRow, toCol, board);

            case ChessPieceType.Knight:
                return (Mathf.Abs(dRow) == 2 && Mathf.Abs(dCol) == 1) || (Mathf.Abs(dRow) == 1 && Mathf.Abs(dCol) == 2);

            case ChessPieceType.Bishop:
                return ValidateDiagonalMove(fromRow, fromCol, toRow, toCol, board);

            case ChessPieceType.Queen:
                return ValidateStraightMove(fromRow, fromCol, toRow, toCol, board) ||
                       ValidateDiagonalMove(fromRow, fromCol, toRow, toCol, board);

            case ChessPieceType.King:
                return Mathf.Abs(dRow) <= 1 && Mathf.Abs(dCol) <= 1;

            default:
                return false;
        }
    }

    private bool ValidatePawnMove(int fromRow, int fromCol, int toRow, int toCol, ChessTile target, ChessBoard board)
    {
        // Biale (dol / row 6..7) ida w gore (-1). Czarne (gora / row 0..1) ida w dol (+1).
        int forwardDir = (pieceColor == ChessPieceColor.White) ? -1 : 1;
        int startRow = (pieceColor == ChessPieceColor.White) ? 6 : 1;
        int dRow = toRow - fromRow;
        int dCol = toCol - fromCol;

        // Ruch w przod (ta sama kolumna)
        if (dCol == 0)
        {
            // O 1 pole w przod (cel musi byc pusty)
            if (dRow == forwardDir)
            {
                return target.CurrentPiece == null;
            }
            // O 2 pola ze startu (cel i pole posrednie musza byc puste)
            if (fromRow == startRow && dRow == 2 * forwardDir)
            {
                var passTile = board.GetTile(fromRow + forwardDir, fromCol);
                return passTile != null && passTile.CurrentPiece == null && target.CurrentPiece == null;
            }
        }
        // Bicie po skosie (cel musi miec wroga figure)
        else if (Mathf.Abs(dCol) == 1 && dRow == forwardDir)
        {
            return target.CurrentPiece != null && target.CurrentPiece.pieceColor != this.pieceColor;
        }

        return false;
    }

    private bool ValidateStraightMove(int fromRow, int fromCol, int toRow, int toCol, ChessBoard board)
    {
        if (fromRow != toRow && fromCol != toCol) return false;

        int stepRow = (toRow == fromRow) ? 0 : (toRow > fromRow ? 1 : -1);
        int stepCol = (toCol == fromCol) ? 0 : (toCol > fromCol ? 1 : -1);

        int currRow = fromRow + stepRow;
        int currCol = fromCol + stepCol;

        while (currRow != toRow || currCol != toCol)
        {
            var intermediate = board.GetTile(currRow, currCol);
            if (intermediate == null || intermediate.CurrentPiece != null)
                return false;

            currRow += stepRow;
            currCol += stepCol;
        }

        return true;
    }

    private bool ValidateDiagonalMove(int fromRow, int fromCol, int toRow, int toCol, ChessBoard board)
    {
        if (Mathf.Abs(toRow - fromRow) != Mathf.Abs(toCol - fromCol)) return false;

        int stepRow = (toRow > fromRow) ? 1 : -1;
        int stepCol = (toCol > fromCol) ? 1 : -1;

        int currRow = fromRow + stepRow;
        int currCol = fromCol + stepCol;

        while (currRow != toRow || currCol != toCol)
        {
            var intermediate = board.GetTile(currRow, currCol);
            if (intermediate == null || intermediate.CurrentPiece != null)
                return false;

            currRow += stepRow;
            currCol += stepCol;
        }

        return true;
    }

    /// <summary>
    /// Zwraca liste wszystkich pol, na ktore ta figura moze sie ruszyc.
    /// </summary>
    public List<ChessTile> GetValidMoves(ChessBoard board)
    {
        List<ChessTile> valid = new List<ChessTile>();
        if (board == null) return valid;

        for (int r = 0; r < 8; r++)
        {
            for (int c = 0; c < 8; c++)
            {
                var t = board.GetTile(r, c);
                if (t != null && CanMoveTo(t, board))
                {
                    valid.Add(t);
                }
            }
        }
        return valid;
    }
}

