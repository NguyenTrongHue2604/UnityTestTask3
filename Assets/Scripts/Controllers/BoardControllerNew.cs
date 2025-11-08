using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BoardControllerNew : MonoBehaviour
{
    [Header("Board Settings")]
    public Transform boardParent;
    public Transform bottomParent;

    private bool isAutoPlaying = false;
    private bool autoLoseMode = false;

    [SerializeField] private GameObject panelWin;
    [SerializeField] private GameObject panelLose;
    public GameObject tilePrefab;
    public Sprite[] itemSprites;
    public int rows = 6, cols = 6;
    public int maxBottom = 5;

    private bool isTimeAttackMode = false;
    public float timeLimit = 60f;
    private float currentTime = 0f;
    [SerializeField] private Text timerText;

    private List<TileItem> bottomTiles = new List<TileItem>();
    private bool isGameOver = false;

    // Prevent immediate win right after board generation
    private bool isInitializingBoard = false;
    private float initDelayTimer = 0.5f;

    private Coroutine autoPlayCoroutine;
    private Coroutine timeAttackCoroutine;

    private void Start()
    {
        Debug.Log("GenerateBoard() called from Start()");
        GenerateBoard();
        var cg = bottomParent.GetComponent<CanvasGroup>();
        if (cg == null) cg = bottomParent.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = true;
        cg.interactable = true;
    }

    void Awake()
    {
        Debug.Log("BoardControllerNew Awake() from: " + gameObject.name);
    }

    #region Board generation
    public void GenerateBoard()
    {
        // Set init flags
        isInitializingBoard = true;
        initDelayTimer = 0.5f;

        if (tilePrefab == null || boardParent == null || itemSprites == null || itemSprites.Length == 0)
            return;

        Debug.Log("GenerateBoard called!");

        // Clear old children
        for (int i = boardParent.childCount - 1; i >= 0; i--)
            DestroyImmediate(boardParent.GetChild(i).gameObject);

        GridLayoutGroup grid = boardParent.GetComponent<GridLayoutGroup>();
        if (grid == null)
            grid = boardParent.gameObject.AddComponent<GridLayoutGroup>();

        RectTransform boardRect = boardParent.GetComponent<RectTransform>();
        float boardW = boardRect.rect.width;
        float boardH = boardRect.rect.height;

        float fillRatio = 0.3f;
        float availW = boardW * fillRatio;
        float availH = boardH * fillRatio;
        float cellSize = Mathf.Floor(Mathf.Min(availW / cols, availH / rows));

        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = cols;
        grid.cellSize = new Vector2(cellSize, cellSize);
        grid.spacing = Vector2.zero;
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.padding = new RectOffset(0, 0, 0, 0);
        LayoutRebuilder.ForceRebuildLayoutImmediate(boardRect);

        int totalTiles = rows * cols;
        int totalTypes = itemSprites.Length;

        List<int> pool = new List<int>();
        int countPerType = Mathf.FloorToInt(totalTiles / (float)totalTypes);
        countPerType = Mathf.FloorToInt(countPerType / 3f) * 3;

        // Ensure every type appears at least once
        for (int i = 0; i < totalTypes; i++)
        {
            pool.Add(i); // guarantee at least one of each
            for (int j = 0; j < Mathf.Max(0, countPerType - 1); j++)
                pool.Add(i);
        }

        while (pool.Count > totalTiles || pool.Count % 3 != 0)
            pool.RemoveAt(pool.Count - 1);

        while (pool.Count + 3 <= totalTiles)
        {
            int r = Random.Range(0, totalTypes);
            pool.Add(r);
            pool.Add(r);
            pool.Add(r);
        }

        while (pool.Count < totalTiles)
            pool.Add(pool[pool.Count % 3]);

        // shuffle pool
        for (int i = 0; i < pool.Count; i++)
        {
            int rand = Random.Range(0, pool.Count);
            (pool[i], pool[rand]) = (pool[rand], pool[i]);
        }

        // Instantiate tiles
        for (int i = 0; i < totalTiles; i++)
        {
            GameObject go = Instantiate(tilePrefab, boardParent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.localScale = Vector3.one;
            rt.sizeDelta = grid.cellSize;

            int index = pool[i];
            Image img = go.GetComponent<Image>();
            if (img != null) img.sprite = itemSprites[index];

            TileItem tile = go.GetComponent<TileItem>();
            if (tile != null)
                tile.itemType = itemSprites[index].name;

            Button btn = go.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                TileItem captured = tile;
                btn.onClick.AddListener(() => OnTileSelected(captured));
            }
        }

        // small delay to avoid immediate win checks
        StartCoroutine(EndInitDelay());
    }

    private IEnumerator EndInitDelay()
    {
        yield return new WaitForSeconds(initDelayTimer);
        isInitializingBoard = false;
    }
    #endregion

    #region Tile selection + animations
    public void OnTileSelected(TileItem tile)
    {
        if (!isTimeAttackMode && bottomTiles.Count >= maxBottom)
        {
            LoseGame();
            return;
        }
        if (isGameOver || tile == null) return;



        // Create bottom clone
        GameObject clone = Instantiate(tilePrefab, bottomParent);
        clone.transform.localScale = Vector3.one;

        Image img = clone.GetComponent<Image>();
        TileItem cloneTile = clone.GetComponent<TileItem>();
        cloneTile.itemType = tile.itemType;
        cloneTile.isBottomTile = true;

        if (img != null)
            img.sprite = tile.GetComponent<Image>().sprite;

        RectTransform cloneRect = clone.GetComponent<RectTransform>();
        RectTransform tileRect = tile.GetComponent<RectTransform>();
        cloneRect.sizeDelta = tileRect.sizeDelta;
        cloneRect.localScale = Vector3.one;

        // ✅ Đảm bảo tile bottom có thể click trong TimeAttack
        Button btn = clone.GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.RemoveAllListeners();

            if (isTimeAttackMode)
            {
                btn.enabled = true;
                btn.interactable = true;
                TileItem captured = cloneTile;
                btn.onClick.AddListener(() =>
                {
                    Debug.Log($" Clicked bottom fish {captured.itemType}");
                    ReturnTileToBoard(captured);
                });
            }
            else
            {
                btn.interactable = false;
            }
        }




        bottomTiles.Add(cloneTile);
        cloneTile.isBottomTile = true;

        // animate tile being removed (scale down) then destroy safely
        StartCoroutine(ScaleAndDestroy(tile.gameObject));

        // scale up cloned bottom tile
        StartCoroutine(ScaleUp(clone.transform));

        // check matches after a frame so destruction completes
        StartCoroutine(DelayedCheckForMatchesNextFrame());
        Debug.Log("OnTileSelected called for: " + tile.name);
    }

    private IEnumerator ScaleUp(Transform obj)
    {
        if (obj == null) yield break;
        float t = 0f;
        Vector3 start = Vector3.zero;
        Vector3 end = Vector3.one;
        while (t < 1f)
        {
            if (obj == null) yield break;
            t += Time.deltaTime * 6f;
            obj.localScale = Vector3.Lerp(start, end, t);
            yield return null;
        }
        if (obj != null) obj.localScale = end;
    }

    private IEnumerator ScaleAndDestroy(GameObject obj)
    {
        if (obj == null) yield break;
        Transform tr = obj.transform;
        if (tr == null) yield break;

        float t = 0f;
        Vector3 startScale = tr.localScale;
        while (t < 1f)
        {
            if (tr == null) yield break;
            t += Time.deltaTime * 6f;
            tr.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
            yield return null;
        }

        if (obj != null)
            Destroy(obj);
    }
    #endregion

    #region Matches + win/lose checks
    // Helper to ensure matches are checked after Unity destroyed objects
    private IEnumerator DelayedCheckForMatchesNextFrame()
    {
        yield return null;
        CheckForMatches();
    }

    void CheckForMatches()
    {
        var dict = new Dictionary<string, List<TileItem>>();
        foreach (var t in bottomTiles)
        {
            if (!dict.ContainsKey(t.itemType))
                dict[t.itemType] = new List<TileItem>();
            dict[t.itemType].Add(t);
        }

        List<TileItem> matched = new List<TileItem>();

        foreach (var kv in dict)
        {
            if (kv.Value.Count >= 3)
            {
                // animate each matched bottom tile and mark for removal
                foreach (var t in kv.Value)
                {
                    // play scale to zero then destroy visually
                    if (t != null && t.gameObject != null)
                        StartCoroutine(ScaleAndDestroy(t.gameObject));
                }
                matched.AddRange(kv.Value);
            }
        }

        // remove references (they will be destroyed visually by coroutine)
        bottomTiles.RemoveAll(t => matched.Contains(t));

        // wait a frame to let Unity finalize destroy then check win/lose
        StartCoroutine(CheckForWinDelayed());
    }

    private IEnumerator CheckForWinDelayed()
    {
        // Chờ 1 frame Unity cập nhật child count
        yield return null;

        
        if (isGameOver || isInitializingBoard)
            yield break;

        bool noTilesOnBoard = (boardParent == null || boardParent.childCount == 0);
        bool noTilesAtBottom = (bottomParent == null || bottomParent.childCount == 0);

        
        if (isTimeAttackMode)
        {
            if (noTilesOnBoard && noTilesAtBottom)
            {
                WinGame();
            }
            yield break;
        }

        // ✅ Normal mode
        if (noTilesOnBoard && noTilesAtBottom)
        {
            WinGame();
        }
        else if (bottomTiles.Count >= maxBottom)
        {
            LoseGame();
        }
    }


    #endregion

    #region Reset / New board
    public void ResetAndGenerateNewBoard()
    {
        Debug.Log(" Reset and Generate New Board!");

        // stop coroutines/autoplay/timeattack
        StopAutoPlay();
        StopTimeAttack();

        if (boardParent != null)
            boardParent.gameObject.SetActive(true);

        if (bottomParent != null)
            bottomParent.gameObject.SetActive(true);

        for (int i = boardParent.childCount - 1; i >= 0; i--)
            DestroyImmediate(boardParent.GetChild(i).gameObject);

        for (int i = bottomParent.childCount - 1; i >= 0; i--)
            DestroyImmediate(bottomParent.GetChild(i).gameObject);

        bottomTiles.Clear();
        isGameOver = false;
        isTimeAttackMode = false;

        if (panelWin != null) panelWin.SetActive(false);
        if (panelLose != null) panelLose.SetActive(false);
        if (timerText != null) timerText.text = "";

        // Recreate board next frame
        StartCoroutine(GenerateNewBoardNextFrame());
    }

    private IEnumerator GenerateNewBoardNextFrame()
    {
        yield return null; // chờ 1 frame
        GenerateBoard();
        Debug.Log("✅ New board generated!");
    }
    #endregion

    #region Win / Lose
    private void WinGame()
    {
        if (isGameOver) return;
        isGameOver = true;

        Debug.Log("YOU WIN!");
        if (panelWin != null)
            panelWin.SetActive(true);
        else
            Debug.LogWarning("panelWin not assigned in inspector!");
    }

    private void LoseGame()
    {
        if (isGameOver || isTimeAttackMode) return;
        isGameOver = true;

        Debug.Log("YOU LOSE!");
        if (panelLose != null)
            panelLose.SetActive(true);
        else
            Debug.LogWarning("panelLose not assigned in inspector!");

        // optionally hide board when lose (same as before)
        if (boardParent != null)
            boardParent.gameObject.SetActive(false);
    }
    #endregion

    #region AutoPlay
    public void StartAutoPlay(bool loseMode = false)
    {
        if (isAutoPlaying || isGameOver) return;

        isAutoPlaying = true;
        autoLoseMode = loseMode;

        Debug.Log(loseMode ? " Auto Lose Mode Started" : " Auto Win Mode Started");
        autoPlayCoroutine = StartCoroutine(AutoPlayRoutine());
    }

    public void StopAutoPlay()
    {
        isAutoPlaying = false;
        if (autoPlayCoroutine != null) StopCoroutine(autoPlayCoroutine);
        autoPlayCoroutine = null;
    }

    private IEnumerator AutoPlayRoutine()
    {
        while (!isGameOver && isAutoPlaying)
        {
            if (boardParent == null || boardParent.childCount == 0)
            {
                // no tiles -> win
                WinGame();
                break;
            }

            List<TileItem> allTiles = new List<TileItem>();
            foreach (Transform t in boardParent)
            {
                TileItem tile = t.GetComponent<TileItem>();
                if (tile != null)
                    allTiles.Add(tile);
            }

            if (allTiles.Count == 0)
            {
                WinGame();
                break;
            }

            TileItem chosenTile = null;

            if (autoLoseMode)
            {
                chosenTile = allTiles[Random.Range(0, allTiles.Count)];
            }
            else
            {
                chosenTile = FindBestTileForMatch(allTiles);
                if (chosenTile == null)
                    chosenTile = allTiles[Random.Range(0, allTiles.Count)];
            }

            if (chosenTile != null)
                OnTileSelected(chosenTile);

            yield return new WaitForSeconds(0.5f);
        }

        isAutoPlaying = false;
        autoPlayCoroutine = null;
        Debug.Log(" Auto Play Stopped");
    }

    private TileItem FindBestTileForMatch(List<TileItem> tiles)
    {
        var bottomCount = new Dictionary<string, int>();

        foreach (var t in bottomTiles)
        {
            if (!bottomCount.ContainsKey(t.itemType))
                bottomCount[t.itemType] = 0;
            bottomCount[t.itemType]++;
        }

        foreach (var tile in tiles)
        {
            if (bottomCount.ContainsKey(tile.itemType) && bottomCount[tile.itemType] == 2)
                return tile;
        }

        foreach (var tile in tiles)
        {
            if (bottomCount.ContainsKey(tile.itemType) && bottomCount[tile.itemType] == 1)
                return tile;
        }

        return null;
    }
    #endregion

    #region Time Attack
    public void StartTimeAttackMode()
    {
        if (isGameOver) return;

        Debug.Log("Time Attack Mode Started!");
        isTimeAttackMode = true;
        currentTime = timeLimit;
        isGameOver = false;

        if (panelWin != null) panelWin.SetActive(false);
        if (panelLose != null) panelLose.SetActive(false);

        if (boardParent != null)
            boardParent.gameObject.SetActive(true);

        ResetAndGenerateNewBoard();
        StartCoroutine(StartTimeAttackAfterInit());
    }

    private IEnumerator StartTimeAttackAfterInit()
    {
        yield return new WaitForSeconds(0.5f);
        currentTime = timeLimit;

        if (timeAttackCoroutine != null)
            StopCoroutine(timeAttackCoroutine);

        timeAttackCoroutine = StartCoroutine(TimeAttackRoutine());
    }


    private IEnumerator TimeAttackRoutine()
    {
        while (currentTime > 0 && !isGameOver)
        {
            currentTime -= Time.deltaTime;

            if (timerText != null)
                timerText.text = "Time: " + Mathf.CeilToInt(currentTime);

            if (boardParent.childCount == 0)
            {
                WinGame();
                yield break;
            }

            yield return null;
        }

        if (!isGameOver)
            LoseGame();

        timeAttackCoroutine = null;
    }

    public void StopTimeAttack()
    {
        if (timeAttackCoroutine != null)
        {
            StopCoroutine(timeAttackCoroutine);
            timeAttackCoroutine = null;
        }
        isTimeAttackMode = false;
        currentTime = 0f;
        if (timerText != null) timerText.text = "";
    }

    // return bottom tile back to board (only allowed in Time Attack)
    public void ReturnTileToBoard(TileItem tile)
    {
        if (!isTimeAttackMode || tile == null || isGameOver)
            return;

        Debug.Log("Returning fish: " + tile.itemType);

        // Tạo lại object trên board
        GameObject go = Instantiate(tilePrefab, boardParent);
        Image img = go.GetComponent<Image>();
        if (img != null && tile.GetComponent<Image>() != null)
            img.sprite = tile.GetComponent<Image>().sprite;

        TileItem newTile = go.GetComponent<TileItem>();
        newTile.itemType = tile.itemType;

        // Gán lại sự kiện click để chơi tiếp
        Button btn = go.GetComponent<Button>();
        if (btn != null)
        {
            TileItem captured = newTile;
            btn.onClick.RemoveAllListeners();
            btn.interactable = true;
            btn.onClick.AddListener(() => OnTileSelected(captured));
        }

        // Xóa cá khỏi bottom
        bottomTiles.Remove(tile);
        Destroy(tile.gameObject);
    }



    #endregion
}
