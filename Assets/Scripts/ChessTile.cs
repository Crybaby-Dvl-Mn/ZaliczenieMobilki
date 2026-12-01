using UnityEngine;
using System;

/// <summary>
/// Reprezentuje pojedyncze pole na szachownicy (np. a1, e4, h8).
/// Obsluguje wspolrzedne, podswietlanie (hover, zaznaczenie, dozwolony ruch, atak)
/// oraz pozycjonowanie figur przed polem.
/// </summary>
[RequireComponent(typeof(Collider))]
public class ChessTile : MonoBehaviour
{
    public enum HighlightState
    {
        None,
        Hover,
        Selected,
        ValidMove,
        Attack
    }

    [Header("Wspolrzedne pola")]
    [Tooltip("Indeks rzedu (0 = Top / Row1 / Rank 8, 7 = Bottom / Row8 / Rank 1)")]
    public int row;
    [Tooltip("Indeks kolumny (0 = Kolumna 1 / a, 7 = Kolumna 8 / h)")]
    public int col;

    [Header("Notacja szachowa")]
    public string coordinateNotation;

    [Header("Stan")]
    public bool isLightSquare;
    public ChessPiece currentPiece;
    public ChessPiece CurrentPiece
    {
        get => currentPiece;
        set => currentPiece = value;
    }
    public bool IsOccupied => currentPiece != null;

    [Header("Tryb wyswietlania")]
    [Tooltip("Jesli true, domyslna bryla kafelka jest ukryta, a pojawia sie tylko jako kolorowe podswietlenie")]
    public bool hideUntilHighlighted = true;

    [Header("Kolory podswietlenia")]
    public Color hoverColor = new Color(0.4f, 0.8f, 1f, 0.85f);      // blekitny
    public Color selectedColor = new Color(1f, 0.9f, 0.1f, 0.9f);    // zolty
    public Color validMoveColor = new Color(0.2f, 0.95f, 0.3f, 0.85f); // zielony
    public Color attackColor = new Color(1f, 0.2f, 0.2f, 0.9f);       // czerwony

    [Header("Przesuniecie pozycji figury")]
    [Tooltip("Dystans przed kafelkiem w osi Z (w strone kamery), aby figura nigdy nie byla zaslonieta")]
    public float pieceForwardOffsetZ = 0.15f;

    private Renderer _renderer;
    private Color _originalColor;
    private HighlightState _currentState = HighlightState.None;
    private bool _hasOriginalColor = false;

    public HighlightState CurrentState => _currentState;

    void Awake()
    {
        InitializeRenderer();
    }

    public void Initialize(int r, int c, bool hideMeshByDefault = true)
    {
        row = r;
        col = c;
        char fileChar = (char)('a' + col);
        int rankNum = 8 - row;
        coordinateNotation = $"{fileChar}{rankNum}";
        isLightSquare = ((row + col) % 2 == 0);
        hideUntilHighlighted = hideMeshByDefault;

        InitializeRenderer();
        SetHighlight(HighlightState.None);
    }

    public void SetOriginalColor(Color color)
    {
        InitializeRenderer();
        _originalColor = color;
        _hasOriginalColor = true;
        if (_renderer != null)
        {
            _renderer.material.color = color;
        }
    }

    void InitializeRenderer()
    {
        if (_renderer == null)
        {
            _renderer = GetComponent<Renderer>();
            if (_renderer != null && !_hasOriginalColor)
            {
                _originalColor = _renderer.material.color;
                _hasOriginalColor = true;
            }
        }
    }

    /// <summary>
    /// Zwraca pozycje w swiecie, na ktorej powinna stac figura.
    /// Zawsze oblicza punkt przed kafelkiem w osi Z (w strone ChessCamera),
    /// dzieki czemu figura nigdy nie jest zaslonieta przez bryle pola.
    /// </summary>
    public Vector3 GetPieceStandPosition()
    {
        Collider colComp = GetComponent<Collider>();
        if (colComp != null)
        {
            Vector3 center = colComp.bounds.center;
            // Kamera szachowa patrzy w strone +Z, wiec mniejsze Z = blizej kamery
            float targetZ = colComp.bounds.min.z - pieceForwardOffsetZ;
            return new Vector3(center.x, center.y, targetZ);
        }
        return transform.position + new Vector3(0f, 0f, -pieceForwardOffsetZ);
    }

    public void SetHighlight(HighlightState state)
    {
        _currentState = state;
        InitializeRenderer();

        if (_renderer == null) return;

        // Jesli wlaczony jest tryb ukrywania bryl, pokazujemy renderer tylko przy podswietleniach
        bool shouldBeVisible = !hideUntilHighlighted || state != HighlightState.None;
        _renderer.enabled = shouldBeVisible;

        if (!shouldBeVisible || !_hasOriginalColor) return;

        switch (state)
        {
            case HighlightState.None:
                _renderer.material.color = _originalColor;
                break;
            case HighlightState.Hover:
                _renderer.material.color = Color.Lerp(_originalColor, hoverColor, 0.7f);
                break;
            case HighlightState.Selected:
                _renderer.material.color = selectedColor;
                break;
            case HighlightState.ValidMove:
                _renderer.material.color = validMoveColor;
                break;
            case HighlightState.Attack:
                _renderer.material.color = attackColor;
                break;
        }
    }

    public void HandleClick()
    {
        if (ChessBoard.Instance != null)
        {
            ChessBoard.Instance.OnTileClicked(this);
        }
    }

    void OnDestroy()
    {
        if (_renderer != null && _hasOriginalColor)
        {
            _renderer.material.color = _originalColor;
            _renderer.enabled = true;
        }
    }
}
