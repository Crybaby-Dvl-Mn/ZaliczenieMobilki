using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Prosty szablon ekranu zwyciestwa (Win Screen).
/// Pokazuje sie po zbiciu Krola w walce na arenie.
/// </summary>
public class WinScreenUI : MonoBehaviour
{
    public static WinScreenUI Instance;

    [Header("Komponenty UI")]
    public GameObject rootPanel;
    public Text titleText;
    public Text winnerText;
    public Text subtitleText;
    public Button restartButton;

    void Awake()
    {
        Instance = this;
        if (rootPanel != null)
        {
            rootPanel.SetActive(false);
        }
    }

    public static void ShowWin(ChessPieceColor winnerColor)
    {
        if (Instance == null)
        {
            CreateDefaultWinScreen();
        }

        if (Instance != null)
        {
            Instance.Display(winnerColor);
        }
        else
        {
            Debug.LogWarning($"[WinScreenUI] Nie udalo sie wyswietlic ekranu zwyciestwa! Zwyciezca: {winnerColor}");
        }
    }

    public void Display(ChessPieceColor winnerColor)
    {
        if (rootPanel != null)
        {
            rootPanel.SetActive(true);
        }

        string winnerName = (winnerColor == ChessPieceColor.White) ? "BIALYCH (Gracz 1)" : "CZARNYCH (Gracz 2)";
        Color nameColor = (winnerColor == ChessPieceColor.White) ? new Color(1f, 0.95f, 0.7f) : new Color(0.9f, 0.3f, 0.3f);

        if (titleText != null) titleText.text = "SZACH-MAT!";
        if (winnerText != null)
        {
            winnerText.text = $"ZWYCIESTWO {winnerName}!";
            winnerText.color = nameColor;
        }
        if (subtitleText != null) subtitleText.text = "Krol przeciwnika polegl w starciu na arenie walki.";

        Debug.Log($"[WinScreenUI] Pokazano ekran zwyciestwa! Zwyciezca: {winnerName}");
    }

    public void OnRestartClicked()
    {
        Debug.Log("[WinScreenUI] Restart gry...");
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public static WinScreenUI CreateDefaultWinScreen()
    {
        var existing = FindFirstObjectByType<WinScreenUI>();
        if (existing != null)
        {
            Instance = existing;
            return existing;
        }

        // Tworzymy Canvas dla WinScreen
        GameObject canvasGO = new GameObject("WinScreen_Canvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        // Tlo (Ciemny overlay)
        GameObject panelGO = new GameObject("WinPanel");
        panelGO.transform.SetParent(canvasGO.transform, false);
        Image bgImg = panelGO.AddComponent<Image>();
        bgImg.color = new Color(0.04f, 0.05f, 0.08f, 0.92f);
        RectTransform panelRT = panelGO.GetComponent<RectTransform>();
        panelRT.anchorMin = Vector2.zero;
        panelRT.anchorMax = Vector2.one;
        panelRT.offsetMin = Vector2.zero;
        panelRT.offsetMax = Vector2.zero;

        // Kontener srodkowy
        GameObject boxGO = new GameObject("ContentBox");
        boxGO.transform.SetParent(panelGO.transform, false);
        RectTransform boxRT = boxGO.AddComponent<RectTransform>();
        boxRT.sizeDelta = new Vector2(600, 380);
        boxRT.anchoredPosition = Vector2.zero;

        Font defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (defaultFont == null) defaultFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

        // Tytul
        GameObject titleGO = new GameObject("TitleText");
        titleGO.transform.SetParent(boxGO.transform, false);
        Text titleTxt = titleGO.AddComponent<Text>();
        titleTxt.text = "SZACH-MAT!";
        titleTxt.font = defaultFont;
        titleTxt.fontSize = 48;
        titleTxt.fontStyle = FontStyle.Bold;
        titleTxt.alignment = TextAnchor.MiddleCenter;
        titleTxt.color = new Color(1f, 0.84f, 0f);
        RectTransform titleRT = titleGO.GetComponent<RectTransform>();
        titleRT.anchoredPosition = new Vector2(0, 110);
        titleRT.sizeDelta = new Vector2(550, 70);

        // Zwyciezca
        GameObject winnerGO = new GameObject("WinnerText");
        winnerGO.transform.SetParent(boxGO.transform, false);
        Text winnerTxt = winnerGO.AddComponent<Text>();
        winnerTxt.text = "ZWYCIESTWO!";
        winnerTxt.font = defaultFont;
        winnerTxt.fontSize = 34;
        winnerTxt.fontStyle = FontStyle.Bold;
        winnerTxt.alignment = TextAnchor.MiddleCenter;
        winnerTxt.color = Color.white;
        RectTransform winnerRT = winnerGO.GetComponent<RectTransform>();
        winnerRT.anchoredPosition = new Vector2(0, 40);
        winnerRT.sizeDelta = new Vector2(550, 50);

        // Podtytul
        GameObject subGO = new GameObject("SubtitleText");
        subGO.transform.SetParent(boxGO.transform, false);
        Text subTxt = subGO.AddComponent<Text>();
        subTxt.text = "Krol przeciwnika polegl w walce.";
        subTxt.font = defaultFont;
        subTxt.fontSize = 20;
        subTxt.alignment = TextAnchor.MiddleCenter;
        subTxt.color = new Color(0.8f, 0.8f, 0.8f);
        RectTransform subRT = subGO.GetComponent<RectTransform>();
        subRT.anchoredPosition = new Vector2(0, -10);
        subRT.sizeDelta = new Vector2(550, 40);

        // Przycisk Restart
        GameObject btnGO = new GameObject("RestartButton");
        btnGO.transform.SetParent(boxGO.transform, false);
        Image btnImg = btnGO.AddComponent<Image>();
        btnImg.color = new Color(0.2f, 0.6f, 0.25f);
        Button btn = btnGO.AddComponent<Button>();
        RectTransform btnRT = btnGO.GetComponent<RectTransform>();
        btnRT.anchoredPosition = new Vector2(0, -90);
        btnRT.sizeDelta = new Vector2(240, 55);

        GameObject btnTextGO = new GameObject("Text");
        btnTextGO.transform.SetParent(btnGO.transform, false);
        Text btnTxt = btnTextGO.AddComponent<Text>();
        btnTxt.text = "ZAGRAJ PONOWNIE";
        btnTxt.font = defaultFont;
        btnTxt.fontSize = 20;
        btnTxt.fontStyle = FontStyle.Bold;
        btnTxt.alignment = TextAnchor.MiddleCenter;
        btnTxt.color = Color.white;
        RectTransform btnTxtRT = btnTextGO.GetComponent<RectTransform>();
        btnTxtRT.anchorMin = Vector2.zero;
        btnTxtRT.anchorMax = Vector2.one;
        btnTxtRT.offsetMin = Vector2.zero;
        btnTxtRT.offsetMax = Vector2.zero;

        WinScreenUI winUI = canvasGO.AddComponent<WinScreenUI>();
        winUI.rootPanel = panelGO;
        winUI.titleText = titleTxt;
        winUI.winnerText = winnerTxt;
        winUI.subtitleText = subTxt;
        winUI.restartButton = btn;

        btn.onClick.AddListener(winUI.OnRestartClicked);

        panelGO.SetActive(false);
        Instance = winUI;
        return winUI;
    }
}
