using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[System.Serializable]
public class GameStats
{
    public int gamesPlayed;
    public int gamesWon;
    public int bestScore;
    public float bestTimeSeconds;
}

public class SolitaireAutoBuilder : MonoBehaviour
{
    public static SolitaireAutoBuilder Instance;

    private Canvas mainCanvas;
    private Transform stockPile;
    private Transform wastePile;
    private Transform[] tableauColumns = new Transform[7];
    private Transform[] foundationSlots = new Transform[4];

    private Text movesText;
    private Text timerText;
    private Text scoreText;
    private GameObject statsPanel;
    private Text statsTitleText;
    private Text statsText;
    private Font defaultFont;
    private Sprite roundedSprite;

    private ArrayList deck = new ArrayList();
    private int moves = 0;
    private float timer = 0f;
    private bool isGameActive = false;

    private string savePath;
    private GameStats currentStats;

    private void Awake()
    {
        Instance = this;
        defaultFont = (Font)Resources.GetBuiltinResource(typeof(Font), "LegacyRuntime.ttf");
        roundedSprite = CreateRoundedSprite(64, 14);
        savePath = Path.Combine(Application.persistentDataPath, "solitaire_stats.json");
        LoadStats();
        BuildSceneUI();
    }

    private void Start() => StartNewGame();

    private void Update()
    {
        if (!isGameActive) return;
        timer += Time.deltaTime;
        int sec = Mathf.FloorToInt(timer);
        int mins = sec / 60;
        int remSec = sec % 60;
        timerText.text = "Время: " + mins.ToString("00") + ":" + remSec.ToString("00");
        int liveScore = Mathf.Max(100, 10000 - moves * 10 - sec * 2);
        scoreText.text = "Очки: " + liveScore;
    }

    private Sprite CreateRoundedSprite(int size, int radius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
        for (int y = 0; y != size; y++)
        {
            for (int x = 0; x != size; x++)
            {
                int dx = x < radius ? radius - x : (x >= size - radius ? x - (size - radius - 1) : 0);
                int dy = y < radius ? radius - y : (y >= size - radius ? y - (size - radius - 1) : 0);
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(radius + 0.5f - dist);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    private void BuildSceneUI()
    {
        if (FindAnyObjectByType(typeof(EventSystem)) == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent(typeof(EventSystem));
            es.AddComponent(typeof(StandaloneInputModule));
        }

        GameObject canvasObj = new GameObject("Canvas");
        mainCanvas = (Canvas)canvasObj.AddComponent(typeof(Canvas));
        mainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = (CanvasScaler)canvasObj.AddComponent(typeof(CanvasScaler));
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasObj.AddComponent(typeof(GraphicRaycaster));

        // Сукно стола и декоративная рамка
        CreateFlatPanel(canvasObj.transform, "OuterTable", Vector2.zero, new Vector2(1920, 1080), new Color(0.05f, 0.24f, 0.13f));
        GameObject innerTable = CreateRoundedPanel(canvasObj.transform, "InnerFelt", new Vector2(0, -35), new Vector2(1840, 950), new Color(0.08f, 0.36f, 0.20f));
        Outline tableBorder = (Outline)innerTable.AddComponent(typeof(Outline));
        tableBorder.effectColor = new Color(0.85f, 0.72f, 0.32f, 0.45f);
        tableBorder.effectDistance = new Vector2(3, -3);

        // Верхняя панель статуса
        GameObject topBar = CreateFlatPanel(canvasObj.transform, "TopBar", new Vector2(0, 495), new Vector2(1920, 90), new Color(0.04f, 0.16f, 0.09f, 0.95f));
        Text title = CreateText(topBar.transform, "GameTitle", new Vector2(-760, 0), new Vector2(320, 60), "ПАСЬЯНС КОСЫНКА", 26);
        title.color = new Color(0.95f, 0.82f, 0.40f);
        title.fontStyle = FontStyle.Bold;

        movesText = CreateText(topBar.transform, "MovesText", new Vector2(-380, 0), new Vector2(240, 60), "Ходы: 0", 26);
        timerText = CreateText(topBar.transform, "TimerText", new Vector2(-130, 0), new Vector2(260, 60), "Время: 00:00", 26);
        scoreText = CreateText(topBar.transform, "ScoreText", new Vector2(140, 0), new Vector2(260, 60), "Очки: 10000", 26);
        scoreText.color = new Color(0.75f, 0.95f, 0.80f);

        CreateButton(topBar.transform, "SaveBtn", new Vector2(400, 0), new Vector2(165, 52), "Сохранить", new Color(0.22f, 0.52f, 0.78f), () => {
            int currentScore = Mathf.Max(0, 10000 - moves * 10 - Mathf.FloorToInt(timer) * 2);
            RecordGameResult(false, currentScore, timer);
            ShowStatsUI(false);
        });
        CreateButton(topBar.transform, "RestartBtn", new Vector2(585, 0), new Vector2(180, 52), "Новая игра", new Color(0.16f, 0.52f, 0.30f), StartNewGame);
        CreateButton(topBar.transform, "StatsBtn", new Vector2(775, 0), new Vector2(175, 52), "Рекорды", new Color(0.76f, 0.58f, 0.18f), () => ShowStatsUI(false));


        // Колода и Отбой
        GameObject stockObj = CreateButton(canvasObj.transform, "StockPile", new Vector2(-780, 315), new Vector2(134, 184), "↻\nКОЛОДА", new Color(0.05f, 0.24f, 0.13f, 0.8f), DrawFromStock);
        AddSlotBorder(stockObj);
        stockPile = stockObj.transform;

        GameObject wasteObj = CreateRoundedPanel(canvasObj.transform, "WastePile", new Vector2(-610, 315), new Vector2(134, 184), new Color(0.05f, 0.24f, 0.13f, 0.5f));
        AddSlotBorder(wasteObj);
        wastePile = wasteObj.transform;

        // 4 Финальных дома с символами мастей
        string[] suitIcons = new string[] { "♥", "♦", "♣", "♠" };
        for (int i = 0; i != 4; i++)
        {
            float xPos = 150 + i * 170;
            GameObject fObj = CreateRoundedPanel(canvasObj.transform, "Foundation_" + i, new Vector2(xPos, 315), new Vector2(134, 184), new Color(0.05f, 0.24f, 0.13f, 0.65f));
            AddSlotBorder(fObj);
            Text lbl = CreateText(fObj.transform, "Label", Vector2.zero, new Vector2(120, 80), suitIcons[i], 54);
            lbl.color = new Color(0.95f, 0.82f, 0.40f, 0.28f);

            SlotZone slot = (SlotZone)fObj.AddComponent(typeof(SlotZone));
            slot.isFoundation = true;
            foundationSlots[i] = fObj.transform;
        }

        // 7 Игровых столбцов
        for (int i = 0; i != 7; i++)
        {
            float xPos = -510 + i * 170;
            GameObject tObj = CreateRoundedPanel(canvasObj.transform, "Tableau_" + i, new Vector2(xPos, -125), new Vector2(134, 620), new Color(0.05f, 0.24f, 0.13f, 0.35f));
            VerticalLayoutGroup vlg = (VerticalLayoutGroup)tObj.AddComponent(typeof(VerticalLayoutGroup));
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.spacing = -138f;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;

            SlotZone slot = (SlotZone)tObj.AddComponent(typeof(SlotZone));
            slot.isFoundation = false;
            tableauColumns[i] = tObj.transform;
        }

        // Модальное окно статистики / победы
        statsPanel = CreateRoundedPanel(canvasObj.transform, "StatsPanel", Vector2.zero, new Vector2(640, 440), new Color(0.06f, 0.16f, 0.11f, 0.97f));
        Outline modalOutline = (Outline)statsPanel.AddComponent(typeof(Outline));
        modalOutline.effectColor = new Color(0.90f, 0.75f, 0.30f, 0.9f);
        modalOutline.effectDistance = new Vector2(3, -3);
        Shadow modalShadow = (Shadow)statsPanel.AddComponent(typeof(Shadow));
        modalShadow.effectColor = new Color(0, 0, 0, 0.75f);
        modalShadow.effectDistance = new Vector2(10, -12);

        statsTitleText = CreateText(statsPanel.transform, "StatsTitle", new Vector2(0, 155), new Vector2(580, 60), "СТАТИСТИКА ИГР", 32);
        statsTitleText.color = new Color(0.95f, 0.82f, 0.40f);
        statsTitleText.fontStyle = FontStyle.Bold;

        statsText = CreateText(statsPanel.transform, "StatsText", new Vector2(0, 15), new Vector2(560, 220), "", 26);
        CreateButton(statsPanel.transform, "CloseStatsBtn", new Vector2(0, -155), new Vector2(220, 54), "Продолжить", new Color(0.16f, 0.52f, 0.30f), () => statsPanel.SetActive(false));
        statsPanel.SetActive(false);
    }

    private void AddSlotBorder(GameObject obj)
    {
        Outline ol = (Outline)obj.AddComponent(typeof(Outline));
        ol.effectColor = new Color(0.90f, 0.78f, 0.40f, 0.35f);
        ol.effectDistance = new Vector2(2, -2);
    }

    public void StartNewGame()
    {
        foreach (CardItem c in deck)
            if (c != null) Destroy(c.gameObject);
        deck.Clear();

        moves = 0;
        timer = 0f;
        isGameActive = true;
        movesText.text = "Ходы: 0";
        timerText.text = "Время: 00:00";
        scoreText.text = "Очки: 10000";

        foreach (Suit s in System.Enum.GetValues(typeof(Suit)))
        {
            for (int r = 1; r != 14; r++)
            {
                CardItem card = CreateCardObject(stockPile);
                card.Init(s, r, false, mainCanvas);
                deck.Add(card);
            }
        }

        for (int i = deck.Count - 1; i != 0; i--)
        {
            int rnd = Random.Range(0, i + 1);
            object temp = deck[i];
            deck[i] = deck[rnd];
            deck[rnd] = temp;
        }

        int idx = 0;
        for (int col = 0; col != 7; col++)
        {
            for (int row = 0; row != col + 1; row++)
            {
                CardItem c = (CardItem)deck[idx++];
                c.transform.SetParent(tableauColumns[col]);
                c.SetFaceUp(row == col);
            }
        }
    }

    public void DrawFromStock()
    {
        if (!isGameActive) return;
        ArrayList stockCards = new ArrayList();
        foreach (Transform child in stockPile)
        {
            CardItem ci = (CardItem)child.GetComponent(typeof(CardItem));
            if (ci != null) stockCards.Add(ci);
        }
        if (stockCards.Count != 0)
        {
            CardItem top = (CardItem)stockCards[stockCards.Count - 1];
            top.transform.SetParent(wastePile);
            RectTransform rt = (RectTransform)top.GetComponent(typeof(RectTransform));
            rt.anchoredPosition = Vector2.zero;
            top.SetFaceUp(true);
            AddMove();
        }
        else if (wastePile.childCount != 0)
        {
            while (wastePile.childCount != 0)
            {
                CardItem c = (CardItem)wastePile.GetChild(wastePile.childCount - 1).GetComponent(typeof(CardItem));
                c.SetFaceUp(false);
                c.transform.SetParent(stockPile);
                RectTransform rt = (RectTransform)c.GetComponent(typeof(RectTransform));
                rt.anchoredPosition = Vector2.zero;
            }
            AddMove();
        }
    }
    public void AddMove()
    {
        moves++;
        movesText.text = "Ходы: " + moves;
        int total = 0;
        foreach (var f in foundationSlots)
        {
            foreach (Transform child in f)
                if (child.GetComponent(typeof(CardItem)) != null) total++;
        }
        if (total == 52)
        {
            isGameActive = false;
            int score = Mathf.Max(100, 10000 - moves * 10 - Mathf.FloorToInt(timer * 2));
            RecordGameResult(true, score, timer);
            ShowStatsUI(true);
        }
    }
    private void RecordGameResult(bool isWin, int score, float time)
    {
        currentStats.gamesPlayed++;
        if (isWin)
        {
            currentStats.gamesWon++;
            if (score != currentStats.bestScore && Mathf.Max(score, currentStats.bestScore) == score)
                currentStats.bestScore = score;
            if (currentStats.bestTimeSeconds == 0 || Mathf.Min(time, currentStats.bestTimeSeconds) == time)
                currentStats.bestTimeSeconds = time;
        }
        File.WriteAllText(savePath, JsonUtility.ToJson(currentStats, true));
    }
    private void LoadStats()
    {
        currentStats = File.Exists(savePath)
        ? (GameStats)JsonUtility.FromJson(File.ReadAllText(savePath), typeof(GameStats))
        : new GameStats();
    }
    public void ShowStatsUI(bool isVictory)
    {
        LoadStats();
        statsTitleText.text = isVictory ? "ПОБЕДА! РЕЗУЛЬТАТ СОХРАНЁН" : "СТАТИСТИКА И РЕКОРДЫ";
        float rate = currentStats.gamesPlayed != 0 ? (float)currentStats.gamesWon / currentStats.gamesPlayed * 100f : 0f;
        statsText.text = "Сыграно партий: " + currentStats.gamesPlayed + "\n\n" +
        "Побед: " + currentStats.gamesWon + " (" + rate.ToString("F1") + "%)\n\n" +
        "Лучший счёт: " + currentStats.bestScore + " очков\n\n" +
        "Лучшее время: " + Mathf.FloorToInt(currentStats.bestTimeSeconds) + " сек.";
        statsPanel.SetActive(true);
        statsPanel.transform.SetAsLastSibling();
    }
    private CardItem CreateCardObject(Transform parent)
    {
        GameObject obj = CreateRoundedPanel(parent, "Card", Vector2.zero, new Vector2(130, 180), Color.white);
        Outline outline = (Outline)obj.AddComponent(typeof(Outline));
        outline.effectColor = new Color(0.15f, 0.15f, 0.15f, 0.85f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        Shadow sh = (Shadow)obj.AddComponent(typeof(Shadow));
        sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
        sh.effectDistance = new Vector2(2, -3);
        // Внутренняя рамка лицевой стороны
        GameObject fFrame = CreateRoundedPanel(obj.transform, "FrontFrame", Vector2.zero, new Vector2(116, 166), new Color(1, 1, 1, 0));
        Outline fOl = (Outline)fFrame.AddComponent(typeof(Outline));
        fOl.effectColor = new Color(0.82f, 0.72f, 0.45f, 0.4f);
        fOl.effectDistance = new Vector2(1, -1);
        // Узор рубашки
        GameObject bPat = CreateRoundedPanel(obj.transform, "BackPattern", Vector2.zero, new Vector2(112, 162), new Color(0.18f, 0.40f, 0.76f));
        Outline bOl = (Outline)bPat.AddComponent(typeof(Outline));
        bOl.effectColor = new Color(0.85f, 0.90f, 1f, 0.7f);
        bOl.effectDistance = new Vector2(2, -2);
        Text bIcon = CreateText(bPat.transform, "BackIcon", Vector2.zero, new Vector2(80, 80), "❖", 44);
        bIcon.color = new Color(0.85f, 0.90f, 1f, 0.35f);
        // Верхний левый и нижний правый индексы карты
        Text topCorner = CreateText(obj.transform, "TopCorner", new Vector2(-36, 56), new Vector2(46, 58), "", 21);
        topCorner.alignment = TextAnchor.UpperLeft;
        topCorner.fontStyle = FontStyle.Bold;
        Text bottomCorner = CreateText(obj.transform, "BottomCorner", new Vector2(36, -56), new Vector2(46, 58), "", 21);
        bottomCorner.alignment = TextAnchor.UpperLeft;
        bottomCorner.fontStyle = FontStyle.Bold;
        bottomCorner.rectTransform.localEulerAngles = new Vector3(0, 0, 180);
        Text center = CreateText(obj.transform, "Center", Vector2.zero, new Vector2(105, 105), "", 54);
        CardItem item = (CardItem)obj.AddComponent(typeof(CardItem));
        item.bg = (Image)obj.GetComponent(typeof(Image));
        item.backPattern = bPat;
        item.frontFrame = fFrame;
        item.topCornerText = topCorner;
        item.bottomCornerText = bottomCorner;
        item.centerText = center;
        return item;
    }
    private GameObject CreateFlatPanel(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)obj.AddComponent(typeof(RectTransform));
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = (Image)obj.AddComponent(typeof(Image));
        img.color = color;
        return obj;
    }
    private GameObject CreateRoundedPanel(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        GameObject obj = CreateFlatPanel(parent, name, pos, size, color);
        Image img = (Image)obj.GetComponent(typeof(Image));
        img.sprite = roundedSprite;
        img.type = Image.Type.Sliced;
        return obj;
    }
    private Text CreateText(Transform parent, string name, Vector2 pos, Vector2 size, string text, int fontSize)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)obj.AddComponent(typeof(RectTransform));
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Text txt = (Text)obj.AddComponent(typeof(Text));
        txt.font = defaultFont;
        txt.text = text;
        txt.fontSize = fontSize;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        return txt;
    }
    private GameObject CreateButton(Transform parent, string name, Vector2 pos, Vector2 size, string label, Color bgColor, UnityEngine.Events.UnityAction action)
    {
        GameObject obj = CreateRoundedPanel(parent, name, pos, size, bgColor);
        Outline ol = (Outline)obj.AddComponent(typeof(Outline));
        ol.effectColor = new Color(1f, 1f, 1f, 0.25f);
        ol.effectDistance = new Vector2(1, -1);
        Button btn = (Button)obj.AddComponent(typeof(Button));
        btn.onClick.AddListener(action);
        Text txt = CreateText(obj.transform, "Text", Vector2.zero, size, label, 22);
        txt.fontStyle = FontStyle.Bold;
        return obj;
    }
}
