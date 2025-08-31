using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class CellView : MonoBehaviour, IPointerClickHandler
{
    [Header("Refs")]
    public Button button;
    public Image background;
    public TMP_Text label;

    [HideInInspector] public int x;
    [HideInInspector] public int y;

    [HideInInspector] public bool isMine;
    [HideInInspector] public bool isRevealed;
    [HideInInspector] public bool isFlagged;
    [HideInInspector] public int neighborMines;

    private GameManager game;

    public void Init(GameManager game, int x, int y)
    {
        this.game = game;
        this.x = x;
        this.y = y;
        isMine = false;
        isRevealed = false;
        isFlagged = false;
        neighborMines = 0;

        label.text = "";
        label.enabled = true;
        button.interactable = true;
        background.color = game.colors.unrevealedColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (game.IsInputLocked) return;

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            game.Reveal(this);
        }
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            game.ToggleFlag(this);
        }
    }

    public void SetRevealedVisual()
    {
        button.interactable = false;
        background.color = game.colors.revealedColor;

        if (isMine)
        {
            label.text = "💣";
            label.color = game.colors.mineTextColor;
        }
        else
        {
            if (neighborMines > 0)
            {
                label.text = neighborMines.ToString();
                label.color = game.GetNumberColor(neighborMines);
            }
            else
            {
                label.text = "";
            }
        }
    }

    public void SetFlaggedVisual(bool flagged, bool wrong = false)
    {
        isFlagged = flagged;
        if (flagged)
        {
            label.text = "⚑";
            label.color = wrong ? game.colors.wrongFlagTextColor : game.colors.flagTextColor;
            background.color = game.colors.flaggedColor;
        }
        else
        {
            label.text = "";
            background.color = game.colors.unrevealedColor;
        }
    }
}
