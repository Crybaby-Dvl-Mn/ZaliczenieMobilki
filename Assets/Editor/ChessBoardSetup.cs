using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

/// <summary>
/// Menu edytora dla Szachownicy i polaczenia z Bijatyka:
/// Tools -> Chess Setup
/// </summary>
public static class ChessBoardSetup
{
    [InitializeOnLoadMethod]
    private static void AutoBuildIfRequested()
    {
        EditorApplication.delayCall += () =>
        {
            if (GameObject.Find("NewChessGame") == null && SceneManager.GetActiveScene().isLoaded)
            {
                BuildCleanChessBoard(silent: true);
            }
        };
    }

    [MenuItem("Tools/Chess Setup/0. Zbuduj Nowa Czysta Szachownice (Rekomendowane)", false, 0)]
    public static void MenuBuildCleanChessBoard()
    {
        BuildCleanChessBoard(silent: false);
    }

    /// <summary>
    /// Buduje od podstaw nowa, estetyczna i w 100% niezawodna szachownice 8x8 obok starej planszy.
    /// Ustawia ortograficzna kamere ChessCamera bez zadnych znieksztalcen ani odwrocen osi Y.
    /// </summary>
    public static void BuildCleanChessBoard(bool silent = false)
    {
        Vector3 boardWorldPos = new Vector3(-800f, 0f, 0f);

        // 1. Deaktywuj stara szachownice, aby nie kolidowala
        GameObject oldBoard = GameObject.Find("Chessboard");
        if (oldBoard != null)
        {
            oldBoard.SetActive(false);
            var oldCB = oldBoard.GetComponent<ChessBoard>();
            if (oldCB != null) oldCB.enabled = false;
            var oldCtrl = oldBoard.GetComponent<ChessGameController>();
            if (oldCtrl != null) oldCtrl.enabled = false;
        }

        // Usun ewentualne stare wolne figury
        var oldPieces = GameObject.Find("PiecesRoot");
        if (oldPieces != null)
        {
            Object.DestroyImmediate(oldPieces);
        }

        // 2. Skonfiguruj lub stworz kamere ChessCamera (Orthographic)
        GameObject camObj = GameObject.Find("ChessCamera");
        if (camObj == null)
        {
            camObj = new GameObject("ChessCamera");
            camObj.AddComponent<Camera>();
        }
        camObj.transform.position = new Vector3(-800f, 0f, -10f);
        camObj.transform.rotation = Quaternion.identity;

        Camera chessCam = camObj.GetComponent<Camera>();
        if (chessCam != null)
        {
            chessCam.orthographic = true;
            chessCam.orthographicSize = 4.8f;
            chessCam.nearClipPlane = 0.3f;
            chessCam.farClipPlane = 50f;
            chessCam.clearFlags = CameraClearFlags.SolidColor;
            chessCam.backgroundColor = new Color(0.12f, 0.14f, 0.18f); // Eleganckie ciemne tlo
        }

        // 3. Stworz glowny obiekt NewChessGame
        GameObject newBoardRoot = GameObject.Find("NewChessGame");
        if (newBoardRoot != null)
        {
            Object.DestroyImmediate(newBoardRoot);
        }
        newBoardRoot = new GameObject("NewChessGame");
        newBoardRoot.transform.position = boardWorldPos;
        newBoardRoot.transform.rotation = Quaternion.identity;
        newBoardRoot.transform.localScale = Vector3.one;

        // 4. Drewniana/turniejowa rama szachownicy (BoardFrame)
        GameObject frameObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frameObj.name = "BoardFrame";
        frameObj.transform.SetParent(newBoardRoot.transform, false);
        frameObj.transform.localPosition = new Vector3(0f, 0f, 0.05f);
        frameObj.transform.localScale = new Vector3(8.7f, 8.7f, 0.1f);
        var frameCol = frameObj.GetComponent<Collider>();
        if (frameCol != null) Object.DestroyImmediate(frameCol);

        Material frameMat = CreateSimpleMaterial(new Color(0.16f, 0.11f, 0.08f), "BoardFrameMat");
        frameObj.GetComponent<Renderer>().sharedMaterial = frameMat;

        // 5. Generowanie siatki 8x8 kafelkow
        GameObject tilesRoot = new GameObject("Tiles");
        tilesRoot.transform.SetParent(newBoardRoot.transform, false);
        tilesRoot.transform.localPosition = Vector3.zero;

        ChessTile[] flatTiles = new ChessTile[64];
        Color lightColor = new Color(0.92f, 0.89f, 0.82f); // Kremowy / jasne drewno
        Color darkColor = new Color(0.42f, 0.55f, 0.40f);  // Turniejowa oliwkowa zielen

        Material lightMat = CreateSimpleMaterial(lightColor, "TileLightMat");
        Material darkMat = CreateSimpleMaterial(darkColor, "TileDarkMat");

        for (int r = 0; r < 8; r++)
        {
            for (int c = 0; c < 8; c++)
            {
                char file = (char)('a' + c);
                int rank = 8 - r;
                string tileName = $"Tile_{file}{rank}";

                GameObject tileObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tileObj.name = tileName;
                tileObj.transform.SetParent(tilesRoot.transform, false);

                // Wspolrzedne wycentrowane:
                // Kolumny: c=0 -> x=-3.5, c=7 -> x=+3.5
                // Rzedy: r=0 (rank 8 gora) -> y=+3.5, r=7 (rank 1 dol) -> y=-3.5
                float posX = c - 3.5f;
                float posY = 3.5f - r;
                tileObj.transform.localPosition = new Vector3(posX, posY, 0f);
                tileObj.transform.localScale = new Vector3(0.98f, 0.98f, 0.05f);

                BoxCollider boxCol = tileObj.GetComponent<BoxCollider>();
                if (boxCol != null)
                {
                    boxCol.size = new Vector3(1f, 1f, 0.2f);
                    boxCol.center = Vector3.zero;
                }

                // Pole a1 (r=7, c=0 -> suma 7) jest ciemne
                bool isDark = (r + c) % 2 == 1;
                Color tileCol = isDark ? darkColor : lightColor;
                Material chosenMat = isDark ? darkMat : lightMat;
                tileObj.GetComponent<Renderer>().material = new Material(chosenMat);

                ChessTile tileComp = tileObj.AddComponent<ChessTile>();
                tileComp.row = r;
                tileComp.col = c;
                tileComp.coordinateNotation = $"{file}{rank}";
                tileComp.hideUntilHighlighted = false;
                tileComp.pieceForwardOffsetZ = 0.3f;
                tileComp.hoverColor = new Color(0.95f, 0.92f, 0.5f);
                tileComp.selectedColor = new Color(1f, 0.82f, 0.15f);
                tileComp.validMoveColor = new Color(0.35f, 0.85f, 0.4f);
                tileComp.attackColor = new Color(0.95f, 0.25f, 0.25f);
                tileComp.SetOriginalColor(tileCol);

                flatTiles[r * 8 + c] = tileComp;
            }
        }

        // 6. Etykiety notacji szachowej na obrzezach (A-H oraz 1-8)
        GameObject labelsRoot = new GameObject("Labels");
        labelsRoot.transform.SetParent(newBoardRoot.transform, false);
        labelsRoot.transform.localPosition = new Vector3(0f, 0f, -0.05f);

        for (int c = 0; c < 8; c++)
        {
            char file = (char)('A' + c);
            CreateLabel(labelsRoot.transform, file.ToString(), new Vector3(c - 3.5f, -4.12f, 0f));
            CreateLabel(labelsRoot.transform, file.ToString(), new Vector3(c - 3.5f, 4.12f, 0f));
        }

        for (int r = 0; r < 8; r++)
        {
            int rank = 8 - r;
            CreateLabel(labelsRoot.transform, rank.ToString(), new Vector3(-4.12f, 3.5f - r, 0f));
            CreateLabel(labelsRoot.transform, rank.ToString(), new Vector3(4.12f, 3.5f - r, 0f));
        }

        // 7. Komponent ChessBoard
        ChessBoard boardComp = newBoardRoot.AddComponent<ChessBoard>();
        boardComp.boardRoot = tilesRoot.transform;
        boardComp.chessCamera = chessCam;
        boardComp.hideTilesUntilHighlighted = false;
        boardComp.autoDetectInvertedY = false;
        boardComp.invertMouseY = false;
        boardComp.SetFlatTiles(flatTiles);

        // 8. Komponent ChessGameController
        ChessGameController gameCtrl = newBoardRoot.AddComponent<ChessGameController>();
        gameCtrl.board = boardComp;
        gameCtrl.battleManager = Object.FindFirstObjectByType<BattleManager>();
        gameCtrl.pieceScale = 1.05f; // Zwiekszone o 1.5x (z 0.7 do 1.05)

        var p1 = GameObject.Find("P1");
        if (p1 != null) gameCtrl.player1White = p1.GetComponent<FighterController>();
        var p2 = GameObject.Find("P2");
        if (p2 != null) gameCtrl.player2Black = p2.GetComponent<FighterController>();

        gameCtrl.pieceSpritesList = LoadAllPieceSprites();
        gameCtrl.SpawnAndSetupPieces();

        // 9. Podlaczenie BattleManager
        var bm = Object.FindFirstObjectByType<BattleManager>();
        if (bm != null)
        {
            bm.chessCamera = chessCam;
            if (bm.mobileUIObject == null)
            {
                var mobCanvas = GameObject.Find("MobileUI_Canvas");
                if (mobCanvas != null) bm.mobileUIObject = mobCanvas;
            }
            if (bm.mobileUIObject != null)
            {
                bm.mobileUIObject.SetActive(false);
            }
            EditorUtility.SetDirty(bm);
        }

        // 10. Upewnij sie, ze szablon ekranu zwyciestwa (WinScreenUI) istnieje w scenie
        var winScreen = Object.FindFirstObjectByType<WinScreenUI>();
        if (winScreen == null)
        {
            WinScreenUI.CreateDefaultWinScreen();
        }

        EditorUtility.SetDirty(newBoardRoot);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log("[ChessSetup] Nowa czysta szachownica 'NewChessGame' zostala pomyslnie utworzona na pozycji (-800, 0, 0)!");

        if (!silent)
        {
            EditorUtility.DisplayDialog("Sukces!",
                "Stworzono nowa, niezalezna szachownice 'NewChessGame'!\n\n" +
                "- Pozycja: (-800, 0, 0) obok starej planszy.\n" +
                "- Kamera: ChessCamera przeniesiona na (-800, 0, -10), tryb Orthographic (brak znieksztalcen i odwrocen osi).\n" +
                "- Widocznosc: Estetyczne pola (kremowe i oliwkowo-zielone) + drewniana rama + etykiety A-H i 1-8.\n" +
                "- Figury: Rozstawione w skali 0.7 z wlasnymi koliderami.\n" +
                "- Stara szachownica: Zostala bezpiecznie wylaczona.\n" +
                "- Bijatyka: W pelni podlaczona do nowej planszy.",
                "Super!");
        }
    }

    private static void CreateLabel(Transform parent, string text, Vector3 localPos)
    {
        GameObject labelGO = new GameObject($"Label_{text}");
        labelGO.transform.SetParent(parent, false);
        labelGO.transform.localPosition = localPos;
        TextMesh tm = labelGO.AddComponent<TextMesh>();
        tm.text = text;
        tm.fontSize = 32;
        tm.characterSize = 0.12f;
        tm.alignment = TextAlignment.Center;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = new Color(0.85f, 0.85f, 0.85f);
    }

    private static Material CreateSimpleMaterial(Color color, string name)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        mat.name = name;
        mat.color = color;
        if (mat.HasProperty("_BaseColor"))
        {
            mat.SetColor("_BaseColor", color);
        }
        return mat;
    }

    [MenuItem("Tools/Chess Setup/1. Zainicjalizuj Szachownice (Stara plansza)")]
    public static void SetupChessboard()
    {
        GameObject boardObj = GameObject.Find("Chessboard");
        if (boardObj == null) boardObj = GameObject.Find("CheesGame");
        if (boardObj == null) boardObj = GameObject.Find("ChessGame");

        if (boardObj == null)
        {
            EditorUtility.DisplayDialog("Blad", "Nie znaleziono obiektu 'Chessboard' ani 'CheesGame' w scenie!", "OK");
            return;
        }

        ChessBoard boardComp = boardObj.GetComponent<ChessBoard>();
        if (boardComp == null)
        {
            boardComp = boardObj.AddComponent<ChessBoard>();
        }

        var cbRoot = GameObject.Find("Chessboard");
        if (cbRoot != null)
        {
            boardComp.boardRoot = cbRoot.transform;

            // Usun blokujacy BoxCollider z glownego obiektu Chessboard
            var blockingCol = cbRoot.GetComponent<BoxCollider>();
            if (blockingCol != null && cbRoot.GetComponent<ChessTile>() == null)
            {
                Object.DestroyImmediate(blockingCol);
            }
        }

        var camObj = GameObject.Find("ChessCamera");
        if (camObj != null) boardComp.chessCamera = camObj.GetComponent<Camera>();

        boardComp.hideTilesUntilHighlighted = true;
        boardComp.InitializeBoard();

        EditorUtility.SetDirty(boardObj);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    [MenuItem("Tools/Chess Setup/2. Uzupelnij rzedy do 8x8 (Stara plansza)")]
    public static void CompleteRows()
    {
        GameObject boardObj = GameObject.Find("Chessboard");
        if (boardObj == null) boardObj = GameObject.Find("CheesGame");

        if (boardObj == null)
        {
            EditorUtility.DisplayDialog("Blad", "Nie znaleziono obiektu 'Chessboard'!", "OK");
            return;
        }

        ChessBoard boardComp = boardObj.GetComponent<ChessBoard>();
        if (boardComp == null) boardComp = boardObj.AddComponent<ChessBoard>();

        boardComp.CompleteMissingRows();

        EditorUtility.SetDirty(boardObj);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    [MenuItem("Tools/Chess Setup/3. Polacz Szachy z Bijatyka (Stara plansza)")]
    public static void SetupFullChessGame()
    {
        SetupChessboard();

        GameObject boardObj = GameObject.Find("Chessboard");
        if (boardObj == null) boardObj = GameObject.Find("CheesGame");
        if (boardObj == null) return;

        ChessBoard boardComp = boardObj.GetComponent<ChessBoard>();
        boardComp.hideTilesUntilHighlighted = true;

        ChessGameController gameCtrl = boardObj.GetComponent<ChessGameController>();
        if (gameCtrl == null) gameCtrl = boardObj.AddComponent<ChessGameController>();

        gameCtrl.board = boardComp;
        gameCtrl.battleManager = Object.FindFirstObjectByType<BattleManager>();
        gameCtrl.pieceScale = 0.6f; // Zwiekszone o 1.5x (z 0.4 na 0.6)

        var p1 = GameObject.Find("P1");
        if (p1 != null) gameCtrl.player1White = p1.GetComponent<FighterController>();
        var p2 = GameObject.Find("P2");
        if (p2 != null) gameCtrl.player2Black = p2.GetComponent<FighterController>();

        gameCtrl.pieceSpritesList = LoadAllPieceSprites();
        gameCtrl.SpawnAndSetupPieces();

        EditorUtility.SetDirty(boardObj);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    public static List<ChessGameController.PieceSprites> LoadAllPieceSprites()
    {
        List<ChessGameController.PieceSprites> list = new List<ChessGameController.PieceSprites>();

        list.Add(CreatePieceSprites(ChessPieceType.Pawn,
            "pion_b_bzaz", "pion_b_zaz", "Pionek_sprite_base_white",
            "pion_c_bzaz", "pion_c_zaz", "Pionek_sprite_base_black"));

        list.Add(CreatePieceSprites(ChessPieceType.Rook,
            "wiez_b_bzaz", "wiez_b_zaz", "Wieza_sprite_base_white",
            "wiez_c_bzaz", "wiez_c_zaz", "Wieza_sprite_base_black"));

        list.Add(CreatePieceSprites(ChessPieceType.Knight,
            "kon_b_bzaz", "kon_b_zaz", "Kon_sprite_base_white",
            "kon_c_bzaz", "kon_c_zaz", "Kon_sprite_base_black"));

        list.Add(CreatePieceSprites(ChessPieceType.Bishop,
            "gon_b_bzaz", "gon_b_zaz", "goniec_sprite_base_white",
            "gon_c_bzaz", "gon_c_zaz", "Goniec_sprite_base_black"));

        list.Add(CreatePieceSprites(ChessPieceType.Queen,
            "krolowa_b_bzaz", "krolowa_b_zaz", "Krolowa_sprite_base_white",
            "krolowa_c_bzaz", "krolowa_c_zaz", "Krolowa_sprite_base_black"));

        list.Add(CreatePieceSprites(ChessPieceType.King,
            "krol_b_bzaz", "krol_b_zaz", "Krol_sprite_base_white",
            "krol_c_bzaz", "krol_c_zaz", "Krol_sprite_base_black"));

        return list;
    }

    private static ChessGameController.PieceSprites CreatePieceSprites(ChessPieceType type,
        string wNormal, string wSelected, string wStreet,
        string bNormal, string bSelected, string bStreet)
    {
        var ps = new ChessGameController.PieceSprites();
        ps.type = type;

        ps.whiteNormal = FindSprite("Assets/postaci_grafika/szachy", wNormal);
        ps.whiteSelected = FindSprite("Assets/postaci_grafika/szachy", wSelected);
        ps.whiteStreetFight = FindSprite("Assets/postaci_grafika/streetFight", wStreet);

        ps.blackNormal = FindSprite("Assets/postaci_grafika/szachy", bNormal);
        ps.blackSelected = FindSprite("Assets/postaci_grafika/szachy", bSelected);
        ps.blackStreetFight = FindSprite("Assets/postaci_grafika/streetFight", bStreet);

        return ps;
    }

    private static Sprite FindSprite(string folder, string namePattern)
    {
        string directPath = $"{folder}/{namePattern}.png";
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(directPath);
        if (s != null) return s;

        string[] guids = AssetDatabase.FindAssets("t:Sprite", new string[] { folder });
        string cleanPattern = RemoveDiacritics(namePattern).ToLower();

        foreach (var guid in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            string fileClean = RemoveDiacritics(System.IO.Path.GetFileNameWithoutExtension(p)).ToLower();
            if (fileClean == cleanPattern || fileClean.Contains(cleanPattern))
            {
                var found = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                if (found != null) return found;
            }
        }

        Debug.LogWarning($"[ChessSetup] Nie znaleziono sprite'a dla wzorca '{namePattern}' w folderze '{folder}'");
        return null;
    }

    private static string RemoveDiacritics(string text)
    {
        return text.Replace("ę", "e").Replace("ó", "o").Replace("ą", "a")
                   .Replace("ś", "s").Replace("ł", "l").Replace("ż", "z")
                   .Replace("ź", "z").Replace("ć", "c").Replace("ń", "n")
                   .Replace("Ę", "E").Replace("Ó", "O").Replace("Ą", "A")
                   .Replace("Ś", "S").Replace("Ł", "L").Replace("Ż", "Z")
                   .Replace("Ź", "Z").Replace("Ć", "C").Replace("Ń", "N");
    }
}
