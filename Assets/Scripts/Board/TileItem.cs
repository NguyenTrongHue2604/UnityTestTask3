using UnityEngine;
using UnityEngine.UI;

public class TileItem : MonoBehaviour
{
    public string itemType;
    private Button button;
    [HideInInspector] public bool isMoved = false;
    public bool isBottomTile = false;


    private void Start()
    {
        Button btn = GetComponent<Button>();
        if (btn != null)
            btn.onClick.AddListener(OnClicked);
    }
    //private void OnMouseDown()
    //{
    //    FindObjectOfType<BoardControllerNew>().OnTileSelected(this);
    //}

    void OnClicked()
    {
        var board = FindObjectOfType<BoardControllerNew>();
        if (board != null && isBottomTile)
        {
            board.ReturnTileToBoard(this);
        }
    }
}
