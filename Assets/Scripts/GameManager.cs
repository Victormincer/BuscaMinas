using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameManager : MonoBehaviour
{
    [Header("Board Settings")]
    public int width = 9;
    public int height = 9;
    public int mineCount = 10;

    [Header("References")]
    public RectTransform boardParent;      // el Panel "Board"
    public GridLayoutGroup grid;           // GridLayoutGroup del Board
    public CellView cellPrefab;            // Prefab de celda

    [Header("UI")]
    public TMP_Text minesCounterText;
    public TMP_Text timerText;
    public TMP_Text titleText;             // opcional
    public Button resetButton;
    public TMP_Dropdown difficultyDropdown; // opcional
    public TMP_Text statusText;            // opcional (Win/Lose)

    [System.Serializable]
    public class ColorConfig
    {
        public Color unrevealedColor = new Color(0.69f, 0.69f, 0.69f);
        public Color revealedColor = new Color(0.88f, 0.88f, 0.88f);
        public Color flaggedColor = new Color(1.0f, 0.92f, 0.5f);
        public Color mineTextColor = Color.black;
        public Color flagTextColor = new Color(0.2f, 0.2f, 0.2f);
        public Color wrongFlagTextColor = new Color(0.6f, 0f, 0f);
    }
    public ColorConfig colors = new ColorConfig();

    private CellView[,] cells;
    private bool minesPlaced;
    private bool gameOver;
    private int flagsPlaced;
    private int revealedSafeCells;
    private float timeElapsed;
    private bool timerRunning;

    public bool IsInputLocked => gameOver;

    // Mapa de colores para números (1-8)
    private static readonly Color[] numberColors = new Color[]
    {
        Color.clear,              // 0
        new Color(0.0f, 0.3f, 1f),// 1
        new Color(0.0f, 0.5f, 0.1f),// 2
        new Color(1f, 0.1f, 0.1f),// 3
        new Color(0.0f, 0.0f, 0.5f),// 4
        new Color(0.5f, 0.0f, 0.0f),// 5
        new Color(0.0f, 0.5f, 0.5f),// 6
        new Color(0.0f, 0.0f, 0.0f),// 7
        new Color(0.5f, 0.5f, 0.5f) // 8
    };

    public Color GetNumberColor(int n)
    {
        n = Mathf.Clamp(n, 0, 8);
        return numberColors[n];
    }

    private void Awake()
    {
        if (resetButton) resetButton.onClick.AddListener(Restart);
        if (difficultyDropdown) difficultyDropdown.onValueChanged.AddListener(OnDifficultyChanged);
    }

    private void Start()
    {
        BuildBoard();
        UpdateUI();
    }

    private void Update()
    {
        if (timerRunning)
        {
            timeElapsed += Time.deltaTime;
            if (timerText) timerText.text = Mathf.FloorToInt(timeElapsed).ToString("000");
        }
    }

    public void BuildBoard()
    {
        ClearBoard();

        cells = new CellView[width, height];
        if (grid)
        {
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = width;
        }

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var cell = Instantiate(cellPrefab, boardParent);
                cell.Init(this, x, y);
                cells[x, y] = cell;
            }
        }

        minesPlaced = false;
        gameOver = false;
        flagsPlaced = 0;
        revealedSafeCells = 0;
        timeElapsed = 0f;
        timerRunning = false;
        if (statusText) statusText.text = "";
    }

    private void ClearBoard()
    {
        if (boardParent == null) return;
        for (int i = boardParent.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(boardParent.GetChild(i).gameObject);
        }
    }

    private void PlaceMines(int excludeX, int excludeY)
    {
        var positions = new List<Vector2Int>(width * height);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if (!(x == excludeX && y == excludeY))
                    positions.Add(new Vector2Int(x, y));

        // Mezclar y tomar mineCount
        for (int i = 0; i < positions.Count; i++)
        {
            int j = Random.Range(i, positions.Count);
            (positions[i], positions[j]) = (positions[j], positions[i]);
        }

        int placed = 0;
        foreach (var p in positions)
        {
            if (placed >= mineCount) break;
            cells[p.x, p.y].isMine = true;
            placed++;
        }

        // Calcular vecinos
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                cells[x, y].neighborMines = CountMinesAround(x, y);

        minesPlaced = true;
        timerRunning = true;
    }

    private int CountMinesAround(int cx, int cy)
    {
        int count = 0;
        ForEachNeighbor(cx, cy, (nx, ny) =>
        {
            if (cells[nx, ny].isMine) count++;
        });
        return count;
    }

    private void ForEachNeighbor(int x, int y, System.Action<int,int> action)
    {
        for (int ny = y - 1; ny <= y + 1; ny++)
        {
            for (int nx = x - 1; nx <= x + 1; nx++)
            {
                if (nx == x && ny == y) continue;
                if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                action(nx, ny);
            }
        }
    }

    public void Reveal(CellView cell)
    {
        if (cell.isRevealed || cell.isFlagged) return;

        // Colocamos minas al primer clic para garantizar casilla segura
        if (!minesPlaced)
        {
            PlaceMines(cell.x, cell.y);
        }

        if (cell.isMine)
        {
            // BOOM
            cell.isRevealed = true;
            cell.SetRevealedVisual();
            GameOver(false);
            return;
        }

        // Abrir celda
        FloodReveal(cell.x, cell.y);
        CheckWin();
        UpdateUI();
    }

    private void FloodReveal(int startX, int startY)
    {
        var stack = new Stack<Vector2Int>();
        stack.Push(new Vector2Int(startX, startY));

        while (stack.Count > 0)
        {
            var p = stack.Pop();
            var c = cells[p.x, p.y];
            if (c.isRevealed || c.isFlagged) continue;

            c.isRevealed = true;
            c.SetRevealedVisual();
            if (!c.isMine) revealedSafeCells++;

            if (c.neighborMines == 0)
            {
                // Expandir
                ForEachNeighbor(p.x, p.y, (nx, ny) =>
                {
                    var n = cells[nx, ny];
                    if (!n.isRevealed && !n.isMine)
                        stack.Push(new Vector2Int(nx, ny));
                });
            }
        }
    }

    public void ToggleFlag(CellView cell)
    {
        if (cell.isRevealed) return;

        bool newState = !cell.isFlagged;
        cell.SetFlaggedVisual(newState);
        flagsPlaced += newState ? 1 : -1;

        UpdateUI();
        CheckWin();
    }

    private void RevealAll(bool showWrongFlags)
    {
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            var c = cells[x, y];
            if (c.isMine)
            {
                if (!c.isRevealed)
                {
                    c.isRevealed = true;
                    c.SetRevealedVisual();
                }
            }
            else
            {
                // marcar bandera incorrecta
                if (showWrongFlags && c.isFlagged)
                {
                    c.SetFlaggedVisual(true, wrong: true);
                }
            }
            c.button.interactable = false;
        }
    }

    private void GameOver(bool win)
    {
        gameOver = true;
        timerRunning = false;

        if (!win)
        {
            RevealAll(showWrongFlags: true);
            if (statusText) statusText.text = "💥 ¡Perdiste!";
        }
        else
        {
            if (statusText) statusText.text = "🏆 ¡Ganaste!";
            // Opcional: mostrar todas las minas como banderas correctas
            RevealAll(showWrongFlags: false);
        }
    }

    private void CheckWin()
    {
        int safeCells = (width * height) - mineCount;
        if (revealedSafeCells >= safeCells && !gameOver)
        {
            GameOver(true);
        }
    }

    public void Restart()
    {
        BuildBoard();
        UpdateUI();
    }

    private void UpdateUI()
    {
        int minesLeft = Mathf.Max(0, mineCount - flagsPlaced);
        if (minesCounterText) minesCounterText.text = minesLeft.ToString("000");
        if (!timerRunning && timerText) timerText.text = "000";
    }

    private void OnDifficultyChanged(int index)
    {
        // 0: Principiante (9x9, 10), 1: Intermedio (16x16, 40), 2: Experto (30x16, 99)
        switch (index)
        {
            case 0: width = 9;  height = 9;  mineCount = 10; break;
            case 1: width = 16; height = 16; mineCount = 40; break;
            case 2: width = 30; height = 16; mineCount = 99; break;
            default: width = 9; height = 9; mineCount = 10; break;
        }
        Restart();
    }
}
