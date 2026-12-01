using UnityEngine;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

/// <summary>
/// Glowny menedzer szachownicy.
/// Automatycznie odnajduje rzedy i kafelki, konfiguruje siatke 8x8
/// oraz zarzadza podswietleniami i klikaniem pol.
/// </summary>
public class ChessBoard : MonoBehaviour
{
    public static ChessBoard Instance;

    [Header("Referencje")]
    public Transform boardRoot;
    public Camera chessCamera;

    [Header("Wyglad Szachownicy")]
    [Tooltip("Ukrywa domyslne niebieskie bryly kafelkow - plansza staje sie czytelna, a podswietlenia pokazuja sie dynamicznie w trakcie gry")]
    public bool hideTilesUntilHighlighted = true;

    [Header("Siatka kafelkow (8x8)")]
    [SerializeField] private ChessTile[] flatTiles = new ChessTile[64];
    private ChessTile[,] _grid = new ChessTile[8, 8];

    [Header("Aktualny stan")]
    public ChessTile selectedTile;
    public ChessTile hoveredTile;

    public event Action<ChessTile> OnTileSelectedEvent;
    public event Action<ChessTile, ChessTile> OnTileMoveRequestedEvent;

    void Awake()
    {
        Instance = this;
        InitializeBoard();
    }

    void Start()
    {
        if (chessCamera == null)
        {
            var camObj = GameObject.Find("ChessCamera");
            if (camObj != null) chessCamera = camObj.GetComponent<Camera>();
            if (chessCamera == null) chessCamera = Camera.main;
        }
    }

    [Header("Obsluga kursora i osi Y")]
    [Tooltip("Automatycznie wykrywa i koryguje odwrocona os Y w edytorze / Input System")]
    public bool autoDetectInvertedY = true;
    public bool invertMouseY = false;

    void Update()
    {
        HandleMouseRaycast();
    }

    private ChessTile RaycastTileAtScreenPosition(Camera cam, Vector3 screenPos)
    {
        Ray ray = cam.ScreenPointToRay(screenPos);
        RaycastHit[] hits = Physics.RaycastAll(ray, 300f);
        if (hits == null || hits.Length == 0) return null;

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var h in hits)
        {
            // 1. Sprawdz czy kliknieto bezposrednio w figure
            var piece = h.collider.GetComponent<ChessPiece>();
            if (piece == null) piece = h.collider.GetComponentInParent<ChessPiece>();

            if (piece != null && piece.currentTile != null)
            {
                return piece.currentTile;
            }

            // 2. Sprawdz czy kliknieto w pole szachownicy
            var tile = h.collider.GetComponent<ChessTile>();
            if (tile != null)
            {
                return tile;
            }
        }

        return null;
    }

    void HandleMouseRaycast()
    {
        if (BattleManager.Instance != null && BattleManager.Instance.IsBattleActive) return;

        Camera cam = (chessCamera != null && chessCamera.enabled) ? chessCamera : Camera.main;
        if (cam == null) return;

        Vector3 rawMousePos = Input.mousePosition;
        Vector3 effectiveMousePos = rawMousePos;
        ChessTile hitTile = null;

        if (cam.orthographic)
        {
            effectiveMousePos = rawMousePos;
            hitTile = RaycastTileAtScreenPosition(cam, effectiveMousePos);
        }
        else
        {
            if (invertMouseY)
            {
                effectiveMousePos.y = Screen.height - rawMousePos.y;
            }

            hitTile = RaycastTileAtScreenPosition(cam, effectiveMousePos);

            // Automatyczna autokorekta odwroconej osi Y dla kamery perspektywicznej
            if (autoDetectInvertedY && hitTile != null)
            {
                Vector3 tileScreenPoint = cam.WorldToScreenPoint(hitTile.transform.position);
                float normalDiff = Mathf.Abs(tileScreenPoint.y - rawMousePos.y);
                float invertedDiff = Mathf.Abs(tileScreenPoint.y - (Screen.height - rawMousePos.y));

                // Jesli kafelek jest wyraznie blizej przy odwroconej osi Y niz przy obecnej
                if (invertMouseY ? (normalDiff < invertedDiff - 50f) : (invertedDiff < normalDiff - 50f))
                {
                    invertMouseY = !invertMouseY;
                    effectiveMousePos.y = invertMouseY ? (Screen.height - rawMousePos.y) : rawMousePos.y;
                    hitTile = RaycastTileAtScreenPosition(cam, effectiveMousePos);
                }
            }
        }

        if (hitTile != null)
        {
            if (hoveredTile != hitTile)
            {
                if (hoveredTile != null) OnTileHoverExit(hoveredTile);
                OnTileHoverEnter(hitTile);
            }

            if (Input.GetMouseButtonDown(0))
            {
                OnTileClicked(hitTile);
            }
            return;
        }

        if (hoveredTile != null)
        {
            OnTileHoverExit(hoveredTile);
        }
    }

    public void SetFlatTiles(ChessTile[] tiles)
    {
        flatTiles = tiles;
        InitializeBoard();
    }

    [ContextMenu("Zainicjalizuj szachownice")]
    public void InitializeBoard()
    {
        // Jesli flatTiles zostaly juz przypisane (np. przez generator czystej szachownicy), uzywamy ich bezposrednio
        if (flatTiles != null && flatTiles.Length == 64 && flatTiles[0] != null)
        {
            _grid = new ChessTile[8, 8];
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var tile = flatTiles[r * 8 + c];
                    if (tile != null)
                    {
                        tile.Initialize(r, c, hideTilesUntilHighlighted);
                        _grid[r, c] = tile;
                    }
                }
            }
            Debug.Log("[ChessBoard] Szachownica zostala zainicjalizowana bezposrednio z flatTiles (64 pola)!");
            return;
        }

        if (boardRoot == null)
        {
            var cbObj = GameObject.Find("Chessboard");
            boardRoot = (cbObj != null) ? cbObj.transform : transform;
        }

        // Wylaczamy ewentualny BoxCollider na glownym obiekcie Chessboard, aby nie przeszkadzal kafelkom
        if (boardRoot != null)
        {
            var rootCollider = boardRoot.GetComponent<Collider>();
            if (rootCollider != null && boardRoot.GetComponent<ChessTile>() == null)
            {
                rootCollider.enabled = false;
            }
        }

        _grid = new ChessTile[8, 8];

        List<Transform> rows = GetRowsFromRoot(boardRoot);

        if (rows.Count == 0)
        {
            Debug.LogWarning("[ChessBoard] Nie znaleziono rzedow w " + boardRoot.name);
            return;
        }

        for (int r = 0; r < rows.Count && r < 8; r++)
        {
            Transform rowTransform = rows[r];
            List<Transform> tileTransforms = GetTilesFromRow(rowTransform);

            foreach (var tileTr in tileTransforms)
            {
                int colIndex = ParseColumnIndex(tileTr.name);

                if (colIndex >= 0 && colIndex < 8)
                {
                    var tile = tileTr.GetComponent<ChessTile>();
                    if (tile == null)
                    {
                        tile = tileTr.gameObject.AddComponent<ChessTile>();
                    }

                    if (tileTr.GetComponent<Collider>() == null)
                    {
                        tileTr.gameObject.AddComponent<BoxCollider>();
                    }

                    tile.Initialize(r, colIndex, hideTilesUntilHighlighted);
                    _grid[r, colIndex] = tile;
                    flatTiles[r * 8 + colIndex] = tile;
                }
            }
        }

        Debug.Log("[ChessBoard] Szachownica zostala pomyslnie uporzadkowana i zainicjalizowana!");
    }

    private List<Transform> GetRowsFromRoot(Transform root)
    {
        List<Transform> list = new List<Transform>();
        Transform topRow = null;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            string n = child.name;

            if (n.StartsWith("Row", StringComparison.OrdinalIgnoreCase))
            {
                if (n.Contains("TopUpRow") || n == "Row1")
                {
                    topRow = child;
                }
                else
                {
                    list.Add(child);
                }
            }
        }

        list.Sort((a, b) =>
        {
            int numA = ExtractFirstNumber(a.name);
            int numB = ExtractFirstNumber(b.name);
            if (numA != numB) return numA.CompareTo(numB);
            return b.position.y.CompareTo(a.position.y);
        });

        if (topRow != null)
        {
            list.Insert(0, topRow);
        }

        return list;
    }

    private List<Transform> GetTilesFromRow(Transform rowTransform)
    {
        List<Transform> tiles = new List<Transform>();
        for (int i = 0; i < rowTransform.childCount; i++)
        {
            Transform child = rowTransform.GetChild(i);
            tiles.Add(child);
        }

        tiles.Sort((a, b) =>
        {
            int colA = ParseColumnIndex(a.name);
            int colB = ParseColumnIndex(b.name);
            if (colA != colB) return colA.CompareTo(colB);
            return a.position.x.CompareTo(b.position.x);
        });

        return tiles;
    }

    public static int ParseColumnIndex(string name)
    {
        Match match = Regex.Match(name, @"\((\d+)\)");
        if (match.Success)
        {
            int num = int.Parse(match.Groups[1].Value);
            return Mathf.Clamp(num - 1, 0, 7);
        }
        return 0;
    }

    private static int ExtractFirstNumber(string str)
    {
        Match match = Regex.Match(str, @"\d+");
        if (match.Success)
        {
            return int.Parse(match.Value);
        }
        return 999;
    }

    public void OnTileHoverEnter(ChessTile tile)
    {
        if (tile == null) return;
        hoveredTile = tile;

        if (tile != selectedTile && tile.CurrentState == ChessTile.HighlightState.None)
        {
            tile.SetHighlight(ChessTile.HighlightState.Hover);
        }
    }

    public void OnTileHoverExit(ChessTile tile)
    {
        if (tile == null) return;
        if (hoveredTile == tile) hoveredTile = null;

        if (tile != selectedTile && tile.CurrentState == ChessTile.HighlightState.Hover)
        {
            tile.SetHighlight(ChessTile.HighlightState.None);
        }
    }

    public void OnTileClicked(ChessTile tile)
    {
        if (tile == null) return;
        if (BattleManager.Instance != null && BattleManager.Instance.IsBattleActive) return;

        if (ChessGameController.Instance != null)
        {
            ChessGameController.Instance.OnTileClicked(tile);
            return;
        }

        Debug.Log($"[Szachy] Wybrano pole: {tile.coordinateNotation} (Rzad: {tile.row + 1}, Kolumna: {tile.col + 1}) | Zajete: {tile.IsOccupied}");

        if (selectedTile == tile)
        {
            DeselectCurrentTile();
            return;
        }

        if (selectedTile != null)
        {
            OnTileMoveRequestedEvent?.Invoke(selectedTile, tile);
            DeselectCurrentTile();
            SelectTile(tile);
            return;
        }

        SelectTile(tile);
    }

    public void SelectTile(ChessTile tile)
    {
        DeselectCurrentTile();
        selectedTile = tile;
        if (selectedTile != null)
        {
            selectedTile.SetHighlight(ChessTile.HighlightState.Selected);
            OnTileSelectedEvent?.Invoke(selectedTile);
        }
    }

    public void DeselectCurrentTile()
    {
        if (selectedTile != null)
        {
            selectedTile.SetHighlight(ChessTile.HighlightState.None);
            selectedTile = null;
        }
    }

    public ChessTile GetTile(int row, int col)
    {
        if (row < 0 || row >= 8 || col < 0 || col >= 8) return null;
        return _grid[row, col];
    }

    public ChessTile GetTile(string notation)
    {
        if (string.IsNullOrEmpty(notation) || notation.Length < 2) return null;

        char file = char.ToLower(notation[0]);
        int col = file - 'a';

        if (int.TryParse(notation.Substring(1), out int rank))
        {
            int row = 8 - rank;
            return GetTile(row, col);
        }
        return null;
    }

    public void ClearAllHighlights()
    {
        for (int r = 0; r < 8; r++)
        {
            for (int c = 0; c < 8; c++)
            {
                if (_grid[r, c] != null)
                    _grid[r, c].SetHighlight(ChessTile.HighlightState.None);
            }
        }
        selectedTile = null;
    }

    [ContextMenu("Uzupelnij brakujace rzedy do 8x8")]
    public void CompleteMissingRows()
    {
        if (boardRoot == null)
        {
            var cbObj = GameObject.Find("Chessboard");
            boardRoot = (cbObj != null) ? cbObj.transform : transform;
        }

        List<Transform> rows = GetRowsFromRoot(boardRoot);
        if (rows.Count < 2)
        {
            Debug.LogWarning("[ChessBoard] Potrzeba co najmniej 2 rzedow, aby wyliczyc odstep.");
            return;
        }

        Vector3 delta = rows[1].position - rows[0].position;

        for (int i = rows.Count; i < 8; i++)
        {
            int rowNum = i + 1;
            GameObject newRow = Instantiate(rows[1].gameObject, boardRoot);
            newRow.name = $"Row{rowNum}";
            newRow.transform.position = rows[0].position + delta * i;
            newRow.transform.rotation = rows[1].rotation;
            newRow.transform.localScale = rows[1].localScale;
        }

        InitializeBoard();
    }
}
