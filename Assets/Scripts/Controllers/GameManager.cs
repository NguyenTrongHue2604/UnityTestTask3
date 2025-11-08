using DG.Tweening;
using System;
using System.Collections;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public event Action<eStateGame> StateChangedAction = delegate { };

    public enum eLevelMode
    {
        TAP_MATCH 
    }

    public enum eStateGame
    {
        SETUP,
        MAIN_MENU,
        GAME_STARTED,
        PAUSE,
        GAME_OVER,
        WIN
    }

    private eStateGame m_state;
    public eStateGame State
    {
        get { return m_state; }
        private set
        {
            m_state = value;
            StateChangedAction(m_state);
        }
    }

    private GameSettings m_gameSettings;
    private UIMainManager m_uiMenu;
    private BoardControllerNew m_boardNew;

    private void Awake()
    {
        State = eStateGame.SETUP;

        m_gameSettings = Resources.Load<GameSettings>(Constants.GAME_SETTINGS_PATH);

        m_uiMenu = FindObjectOfType<UIMainManager>();
        if (m_uiMenu != null)
            m_uiMenu.Setup(this);
    }

    void Start()
    {
        State = eStateGame.MAIN_MENU;
    }

    void Update()
    {
        
    }

    internal void SetState(eStateGame state)
    {
        State = state;

        if (State == eStateGame.PAUSE)
            DOTween.PauseAll();
        else
            DOTween.PlayAll();
    }

    public void LoadLevel(eLevelMode mode)
    {
        Debug.Log("🎮 Load TAP-MATCH Level");

      
        var controller = GameObject.FindObjectOfType<BoardControllerNew>();
        if (controller == null)
        {
            Debug.LogError("Không tìm thấy BoardControllerNew trong scene!");
            return;
        }

        
        Transform canvas = GameObject.Find("Canvas")?.transform;
        Transform panelGame = canvas?.Find("PanelGame");
        if (panelGame != null)
            panelGame.gameObject.SetActive(true);
        else
            Debug.LogError("Không tìm thấy PanelGame!");

       
        controller.boardParent = GameObject.Find("Canvas/PanelGame/Board").transform;
        controller.bottomParent = GameObject.Find("Canvas/PanelGame/BottomCells").transform;
        controller.tilePrefab = Resources.Load<GameObject>("prefabs/TileItem");


        //controller.GenerateBoard();
        controller.ResetAndGenerateNewBoard();

        State = eStateGame.GAME_STARTED;
    }





    public void GameOver()
    {
        Debug.Log(" Game Over!");
        State = eStateGame.GAME_OVER;
       
    }

    public void WinGame()
    {
        Debug.Log(" You Win!");
        State = eStateGame.WIN;
      
    }

    internal void ClearLevel()
    {
        if (m_boardNew)
        {
            Destroy(m_boardNew.gameObject);
            m_boardNew = null;
        }
    }
}
