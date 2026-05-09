using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TableFactory : MonoBehaviour
{
    [Header("Grid")]
    public int rows = 6;
    public int cols = 6;
    public bool allowDiagonal = false;
    public RectTransform gridParent;
    public GameObject letterCellPrefab;

    [Header("Words")]
    public string[] words = { "МАМА", "ТАТО", "СОНЦЕ", "ИГРА", "ВОДА", "ДОМ", "БОЈА" };

    private const string MacedonianLetters = "АБВГДЕЖЗИЈКЛМНОПРСТУФХЦЧШ";

    private readonly Vector2Int[] directions =
    {
        new Vector2Int(-1, 0),
        new Vector2Int(0, -1), new Vector2Int(0, 1),
        new Vector2Int(1, 0)
    };

    private readonly Color backgroundColor = HexColor("64B5F6");
    private readonly Color panelColor = HexColor("FFFFFF");
    private readonly Color cellColor = HexColor("004E89");
    private readonly Color textColor = HexColor("FFFFFF");
    private readonly Color selectedColor = HexColor("FFD23F");
    private readonly Color foundColor = HexColor("4CAF50");
    private readonly Color wrongColor = HexColor("EE4266");
    private readonly Color buttonColor = HexColor("FF6B35");
    private readonly Color darkTextColor = HexColor("333333");

    private char[,] grid;
    private WordSearchCell[,] cells;
    private readonly List<PlacedWord> placedWords = new List<PlacedWord>();
    private readonly List<WordSearchCell> selectedCells = new List<WordSearchCell>();
    private readonly HashSet<string> foundWords = new HashSet<string>();
    private readonly Dictionary<string, TextMeshProUGUI> wordLabels = new Dictionary<string, TextMeshProUGUI>();

    private TextMeshProUGUI scoreLabel;
    private TextMeshProUGUI feedbackLabel;
    private RectTransform wordListParent;
    private WordSearchCell startCell;
    private bool isDragging;

    public void Awake()
    {
        EnsureEventSystem();
    }

    private void Start()
    {
        rows = 6;
        cols = 6;
        allowDiagonal = false;
        EnsureReferences();
        SetupLayout();
        NewGame();
    }

    public void NewGame()
    {
        foundWords.Clear();
        selectedCells.Clear();
        wordLabels.Clear();
        placedWords.Clear();
        startCell = null;
        isDragging = false;

        ClearChildren(gridParent);
        ClearChildren(wordListParent);

        BuildPuzzle();
        BuildGrid();
        BuildWordList();
        UpdateScore();
        SetFeedback(string.Empty, textColor);
    }

    public void BeginSelection(WordSearchCell cell)
    {
        isDragging = true;
        startCell = cell;
        SetSelection(new List<WordSearchCell> { cell });
    }

    public void EnterCell(WordSearchCell cell)
    {
        if (!isDragging || startCell == null)
        {
            return;
        }

        SetSelection(PathTo(cell));
    }

    public void EnterCellUnderPointer(PointerEventData eventData)
    {
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (RaycastResult result in results)
        {
            WordSearchCell cell = result.gameObject.GetComponentInParent<WordSearchCell>();
            if (cell != null)
            {
                EnterCell(cell);
                return;
            }
        }
    }

    public void FinishSelection()
    {
        if (!isDragging)
        {
            return;
        }

        string selectedWord = new string(selectedCells.Select(cell => cell.Letter).ToArray());
        string reversedWord = new string(selectedWord.Reverse().ToArray());
        PlacedWord match = placedWords.FirstOrDefault(placed =>
            !foundWords.Contains(placed.Word) &&
            (placed.Word == selectedWord || placed.Word == reversedWord));

        if (match != null)
        {
            foundWords.Add(match.Word);

            foreach (WordSearchCell cell in selectedCells)
            {
                cell.SetFound(foundColor, textColor);
            }

            if (wordLabels.TryGetValue(match.Word, out TextMeshProUGUI label))
            {
                label.fontStyle |= FontStyles.Strikethrough;
                label.alpha = 0.65f;
            }

            UpdateScore();
            SetFeedback("Браво! Го најде зборот!", foundColor);
        }
        else if (selectedCells.Count > 1)
        {
            SetFeedback("Обиди се повторно", wrongColor);
        }

        ClearSelection();
        startCell = null;
        isDragging = false;
    }

    private void SetupLayout()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            canvas = FindFirstObjectByType<Canvas>();
        }

        if (canvas != null)
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            Image canvasImage = canvas.GetComponent<Image>();
            if (canvasImage == null)
            {
                canvasImage = canvas.gameObject.AddComponent<Image>();
            }

            canvasImage.color = backgroundColor;
            canvasImage.raycastTarget = false;
        }

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            mainCamera.backgroundColor = backgroundColor;
        }

        if (gridParent == null)
        {
            gridParent = CreateGridParent(canvas != null ? canvas.transform : transform);
        }

        RectTransform tableRoot = gridParent.parent as RectTransform;
        if (tableRoot == null)
        {
            tableRoot = gridParent;
        }

        tableRoot.anchorMin = new Vector2(0.5f, 0.5f);
        tableRoot.anchorMax = new Vector2(0.5f, 0.5f);
        tableRoot.pivot = new Vector2(0.5f, 0.5f);
        tableRoot.anchoredPosition = Vector2.zero;
        tableRoot.sizeDelta = new Vector2(720f, 900f);

        gridParent.anchorMin = new Vector2(0.5f, 0.5f);
        gridParent.anchorMax = new Vector2(0.5f, 0.5f);
        gridParent.pivot = new Vector2(0.5f, 0.5f);
        gridParent.anchoredPosition = new Vector2(0f, 105f);
        gridParent.sizeDelta = new Vector2(575f, 575f);

        GridLayoutGroup gridLayout = gridParent.GetComponent<GridLayoutGroup>();
        if (gridLayout == null)
        {
            gridLayout = gridParent.gameObject.AddComponent<GridLayoutGroup>();
        }

        gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gridLayout.constraintCount = cols;
        gridLayout.cellSize = new Vector2(86f, 86f);
        gridLayout.spacing = new Vector2(8f, 8f);
        gridLayout.childAlignment = TextAnchor.MiddleCenter;

        EnsureTopBar(tableRoot);
        EnsureFeedback(tableRoot);
        EnsureWordList(tableRoot);
        EnsureNewGameButton(tableRoot);
    }

    private void EnsureTopBar(RectTransform root)
    {
        TextMeshProUGUI title = CreateText("Title", root, "Најди збор", 56, FontStyles.Bold);
        title.color = selectedColor;
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(0f, 1f);
        titleRect.pivot = new Vector2(0f, 1f);
        titleRect.anchoredPosition = new Vector2(70f, -12f);
        titleRect.sizeDelta = new Vector2(430f, 74f);

        GameObject scorePanel = new GameObject("ScorePanel", typeof(RectTransform), typeof(Image));
        scorePanel.transform.SetParent(root, false);
        Image scorePanelImage = scorePanel.GetComponent<Image>();
        scorePanelImage.color = panelColor;
        scorePanelImage.raycastTarget = false;

        RectTransform scoreRect = scorePanel.GetComponent<RectTransform>();
        scoreRect.anchorMin = new Vector2(1f, 1f);
        scoreRect.anchorMax = new Vector2(1f, 1f);
        scoreRect.pivot = new Vector2(1f, 1f);
        scoreRect.anchoredPosition = new Vector2(-70f, -20f);
        scoreRect.sizeDelta = new Vector2(130f, 56f);

        scoreLabel = CreateText("Score", scoreRect, "0 / 7", 32, FontStyles.Bold);
        RectTransform scoreTextRect = scoreLabel.rectTransform;
        scoreTextRect.anchorMin = Vector2.zero;
        scoreTextRect.anchorMax = Vector2.one;
        scoreTextRect.offsetMin = Vector2.zero;
        scoreTextRect.offsetMax = Vector2.zero;
        scoreLabel.color = cellColor;
    }

    private void EnsureFeedback(RectTransform root)
    {
        feedbackLabel = CreateText("Feedback", root, string.Empty, 30, FontStyles.Bold);
        RectTransform rect = feedbackLabel.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -220f);
        rect.sizeDelta = new Vector2(520f, 54f);
    }

    private void EnsureWordList(RectTransform root)
    {
        GameObject listObject = new GameObject("WordList", typeof(RectTransform));
        listObject.transform.SetParent(root, false);
        wordListParent = listObject.GetComponent<RectTransform>();
        wordListParent.anchorMin = new Vector2(0.5f, 0.5f);
        wordListParent.anchorMax = new Vector2(0.5f, 0.5f);
        wordListParent.pivot = new Vector2(0.5f, 0.5f);
        wordListParent.anchoredPosition = new Vector2(0f, -300f);
        wordListParent.sizeDelta = new Vector2(640f, 120f);

        GridLayoutGroup layout = listObject.AddComponent<GridLayoutGroup>();
        layout.cellSize = new Vector2(140f, 42f);
        layout.spacing = new Vector2(10f, 10f);
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = 4;
    }

    private void EnsureNewGameButton(RectTransform root)
    {
        GameObject buttonObject = new GameObject("NewGameButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(root, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 20f);
        rect.sizeDelta = new Vector2(210f, 58f);

        Image image = buttonObject.GetComponent<Image>();
        image.color = buttonColor;

        Button button = buttonObject.GetComponent<Button>();
        button.onClick.AddListener(NewGame);

        TextMeshProUGUI text = CreateText("Text", rect, "Нова игра", 28, FontStyles.Bold);
        text.color = darkTextColor;
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = Vector2.zero;
        text.rectTransform.offsetMax = Vector2.zero;
    }

    private void BuildPuzzle()
    {
        grid = new char[rows, cols];

        foreach (string word in words.OrderByDescending(word => word.Length))
        {
            TryPlaceWord(word);
        }

        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                if (grid[row, col] == '\0')
                {
                    grid[row, col] = MacedonianLetters[Random.Range(0, MacedonianLetters.Length)];
                }
            }
        }
    }

    private void BuildGrid()
    {
        if (letterCellPrefab == null)
        {
            letterCellPrefab = CreateRuntimeCellPrefab();
        }

        cells = new WordSearchCell[rows, cols];

        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                GameObject cellObject = Instantiate(letterCellPrefab, gridParent);
                cellObject.name = $"Cell {row},{col}";
                cellObject.SetActive(true);

                WordSearchCell cell = cellObject.GetComponent<WordSearchCell>();
                if (cell == null)
                {
                    cell = cellObject.AddComponent<WordSearchCell>();
                }

                cell.Initialize(this, row, col, grid[row, col], cellColor, textColor, selectedColor, darkTextColor);
                cellObject.transform.SetAsLastSibling();
                cells[row, col] = cell;
            }
        }
    }

    private void BuildWordList()
    {
        foreach (PlacedWord placed in placedWords)
        {
            GameObject pill = new GameObject(placed.Word, typeof(RectTransform), typeof(Image));
            pill.transform.SetParent(wordListParent, false);
            Image pillImage = pill.GetComponent<Image>();
            pillImage.color = PillColor(wordLabels.Count);

            TextMeshProUGUI label = CreateText("Text", pill.GetComponent<RectTransform>(), placed.Word, 24, FontStyles.Bold);
            label.color = PillUsesLightText(wordLabels.Count) ? textColor : darkTextColor;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            pillImage.raycastTarget = false;

            wordLabels[placed.Word] = label;
        }
    }

    private bool TryPlaceWord(string word)
    {
        for (int attempt = 0; attempt < 400; attempt++)
        {
            Vector2Int direction = directions[Random.Range(0, directions.Length)];
            if (!allowDiagonal && direction.x != 0 && direction.y != 0)
            {
                continue;
            }

            int row = Random.Range(0, rows);
            int col = Random.Range(0, cols);

            if (!CanPlace(word, row, col, direction))
            {
                continue;
            }

            List<Vector2Int> positions = new List<Vector2Int>();
            for (int i = 0; i < word.Length; i++)
            {
                int nextRow = row + direction.x * i;
                int nextCol = col + direction.y * i;
                grid[nextRow, nextCol] = word[i];
                positions.Add(new Vector2Int(nextRow, nextCol));
            }

            placedWords.Add(new PlacedWord(word, positions));
            return true;
        }

        return false;
    }

    private bool CanPlace(string word, int row, int col, Vector2Int direction)
    {
        for (int i = 0; i < word.Length; i++)
        {
            int nextRow = row + direction.x * i;
            int nextCol = col + direction.y * i;

            if (nextRow < 0 || nextRow >= rows || nextCol < 0 || nextCol >= cols)
            {
                return false;
            }

            char existing = grid[nextRow, nextCol];
            if (existing != '\0' && existing != word[i])
            {
                return false;
            }
        }

        return true;
    }

    private List<WordSearchCell> PathTo(WordSearchCell endCell)
    {
        int rowDiff = endCell.Row - startCell.Row;
        int colDiff = endCell.Col - startCell.Col;
        int absRow = Mathf.Abs(rowDiff);
        int absCol = Mathf.Abs(colDiff);
        bool straight = rowDiff == 0 || colDiff == 0;

        if (!straight)
        {
            return new List<WordSearchCell>(selectedCells);
        }

        int steps = Mathf.Max(absRow, absCol);
        int rowStep = Sign(rowDiff);
        int colStep = Sign(colDiff);
        List<WordSearchCell> path = new List<WordSearchCell>();

        for (int i = 0; i <= steps; i++)
        {
            path.Add(cells[startCell.Row + rowStep * i, startCell.Col + colStep * i]);
        }

        return path;
    }

    private void SetSelection(List<WordSearchCell> path)
    {
        ClearSelection();
        selectedCells.AddRange(path);

        foreach (WordSearchCell cell in selectedCells)
        {
            cell.SetSelected();
        }
    }

    private void ClearSelection()
    {
        foreach (WordSearchCell cell in selectedCells)
        {
            cell.SetNormal();
        }

        selectedCells.Clear();
    }

    private void UpdateScore()
    {
        scoreLabel.text = $"{foundWords.Count} / {placedWords.Count}";
    }

    private void SetFeedback(string message, Color color)
    {
        feedbackLabel.text = message;
        feedbackLabel.color = color;
    }

    private TextMeshProUGUI CreateText(string objectName, RectTransform parent, string value, float size, FontStyles style)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = textColor;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private void AddPanel(GameObject target, Color color)
    {
        if (target == null)
        {
            return;
        }

        Image image = target.GetComponent<Image>();
        if (image == null)
        {
            if (target.GetComponent<Graphic>() != null)
            {
                return;
            }

            image = target.AddComponent<Image>();
        }

        if (image == null)
        {
            return;
        }

        image.color = color;
        image.raycastTarget = false;
    }

    private void EnsureReferences()
    {
        if (gridParent == null)
        {
            GameObject gridObject = GameObject.Find("GridLayout");
            if (gridObject != null)
            {
                gridParent = gridObject.GetComponent<RectTransform>();
            }
        }

        if (letterCellPrefab == null)
        {
            letterCellPrefab = Resources.Load<GameObject>("LetterButton");
        }
    }

    private RectTransform CreateGridParent(Transform parent)
    {
        GameObject gridObject = new GameObject("GridLayout", typeof(RectTransform), typeof(GridLayoutGroup));
        gridObject.transform.SetParent(parent, false);
        return gridObject.GetComponent<RectTransform>();
    }

    private GameObject CreateRuntimeCellPrefab()
    {
        GameObject cellObject = new GameObject("RuntimeLetterButton", typeof(RectTransform), typeof(Image), typeof(Button));
        cellObject.SetActive(false);

        RectTransform rect = cellObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(86f, 86f);

        GameObject textObject = new GameObject("Text (TMP)", typeof(RectTransform));
        textObject.transform.SetParent(cellObject.transform, false);

        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = 48f;
        text.fontStyle = FontStyles.Bold;
        text.raycastTarget = false;

        return cellObject;
    }

    private void EnsureEventSystem()
    {
        if (EventSystem.current != null)
        {
            return;
        }

        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    private static int Sign(int value)
    {
        return value == 0 ? 0 : value > 0 ? 1 : -1;
    }

    private Color PillColor(int index)
    {
        Color[] colors =
        {
            selectedColor,
            wrongColor,
            backgroundColor,
            foundColor,
            buttonColor,
            cellColor,
            selectedColor
        };

        return colors[index % colors.Length];
    }

    private bool PillUsesLightText(int index)
    {
        return index == 1 || index == 3 || index == 4 || index == 5;
    }

    private static Color HexColor(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }

    private static void ClearChildren(Transform parent)
    {
        if (parent == null)
        {
            return;
        }

        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Destroy(parent.GetChild(i).gameObject);
        }
    }

    private sealed class PlacedWord
    {
        public readonly string Word;
        public readonly List<Vector2Int> Positions;

        public PlacedWord(string word, List<Vector2Int> positions)
        {
            Word = word;
            Positions = positions;
        }
    }
}

public class WordSearchCell : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerUpHandler, IDragHandler, IEndDragHandler
{
    public int Row { get; private set; }
    public int Col { get; private set; }
    public char Letter { get; private set; }

    private TableFactory table;
    private Image image;
    private TextMeshProUGUI label;
    private Color normalColor;
    private Color normalTextColor;
    private Color selectedColor;
    private Color selectedTextColor;
    private bool found;

    public void Initialize(TableFactory owner, int row, int col, char letter, Color cellColor, Color textColor, Color dragColor, Color dragTextColor)
    {
        table = owner;
        Row = row;
        Col = col;
        Letter = letter;
        normalColor = cellColor;
        normalTextColor = textColor;
        selectedColor = dragColor;
        selectedTextColor = dragTextColor;
        found = false;

        image = GetComponent<Image>();
        label = GetComponentInChildren<TextMeshProUGUI>();

        Button button = GetComponent<Button>();
        if (button != null)
        {
            button.transition = Selectable.Transition.None;
        }

        if (label != null)
        {
            label.text = letter.ToString();
            label.fontSize = 48;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
        }

        SetNormal();
    }

    public void SetNormal()
    {
        if (found)
        {
            return;
        }

        if (image != null)
        {
            image.color = normalColor;
        }

        if (label != null)
        {
            label.color = normalTextColor;
        }
    }

    public void SetSelected()
    {
        if (found)
        {
            return;
        }

        if (image != null)
        {
            image.color = selectedColor;
        }

        if (label != null)
        {
            label.color = selectedTextColor;
        }
    }

    public void SetFound(Color color, Color textColor)
    {
        found = true;

        if (image != null)
        {
            image.color = color;
        }

        if (label != null)
        {
            label.color = textColor;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        table.BeginSelection(this);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        table.EnterCell(this);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        table.FinishSelection();
    }

    public void OnDrag(PointerEventData eventData)
    {
        table.EnterCellUnderPointer(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        table.FinishSelection();
    }
}
