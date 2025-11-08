using System;
using UnityEngine;
using UnityEngine.UI;

public class UIPanelMain : MonoBehaviour, IMenu
{
    [SerializeField] private Button btnPlay;
    [SerializeField] private Button btnQuit;

    [Header("Auto Buttons")]
    [SerializeField] private Button btnAutoPlay;
    [SerializeField] private Button btnAutoLose;
    [SerializeField] private Button btnTimeAttack;

    private UIMainManager m_mngr;
    private BoardControllerNew boardController;

    private void Awake()
    {
        if (btnPlay != null)
            btnPlay.onClick.AddListener(OnClickPlay);

        if (btnQuit != null)
            btnQuit.onClick.AddListener(OnClickQuit);

        if (btnAutoPlay != null)
            btnAutoPlay.onClick.AddListener(OnClickAutoPlay);

        if (btnAutoLose != null)
            btnAutoLose.onClick.AddListener(OnClickAutoLose);
        if (btnTimeAttack != null)
            btnTimeAttack.onClick.AddListener(OnClickTimeAttack);

        // ✅ Ẩn hai nút khi mới khởi động
        SetAutoButtonsVisible(false);
    }

    private void Start()
    {
        boardController = FindObjectOfType<BoardControllerNew>();
    }

    private void OnDestroy()
    {
        if (btnPlay != null)
            btnPlay.onClick.RemoveAllListeners();

        if (btnQuit != null)
            btnQuit.onClick.RemoveAllListeners();

        if (btnAutoPlay != null)
            btnAutoPlay.onClick.RemoveAllListeners();

        if (btnAutoLose != null)
            btnAutoLose.onClick.RemoveAllListeners();

        if (btnTimeAttack != null)
            btnTimeAttack.onClick.RemoveAllListeners();
    }

    public void Setup(UIMainManager mngr)
    {
        m_mngr = mngr;
    }

    private void OnClickPlay()
    {
        m_mngr.LoadTapMatchLevel();

        // ✅ Khi vào game -> hiển thị 2 nút Auto
        SetAutoButtonsVisible(true);
    }

    private void OnClickQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnClickAutoPlay()
    {
        var board = FindObjectOfType<BoardControllerNew>();
        if (board != null)
        {
            m_mngr.LoadTapMatchLevel();
            board.StartCoroutine(StartAutoPlayAfterDelay(board, false));
        }
    }

    private void OnClickAutoLose()
    {
        var board = FindObjectOfType<BoardControllerNew>();
        if (board != null)
        {
            m_mngr.LoadTapMatchLevel();
            board.StartCoroutine(StartAutoPlayAfterDelay(board, true));
        }
    }

    private void OnClickTimeAttack()
    {
        m_mngr.LoadTapMatchLevel();
        var board = FindObjectOfType<BoardControllerNew>();
        if (board != null)
            board.StartTimeAttackMode();
    }
    private System.Collections.IEnumerator StartAutoPlayAfterDelay(BoardControllerNew board, bool loseMode)
    {
        yield return new WaitForSeconds(0.2f);
        board.StartAutoPlay(loseMode);
    }


    // ✅ Hàm tiện ích để bật/tắt hai nút
    private void SetAutoButtonsVisible(bool visible)
    {
        if (btnAutoPlay != null)
            btnAutoPlay.gameObject.SetActive(visible);

        if (btnAutoLose != null)
            btnAutoLose.gameObject.SetActive(visible);
    }

    public void Show()
    {
        gameObject.SetActive(true);

        // Khi hiển thị Home, ẩn lại Auto buttons
        SetAutoButtonsVisible(false);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
