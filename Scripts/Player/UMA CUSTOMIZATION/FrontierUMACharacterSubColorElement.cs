using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FrontierUMACharacterSubColorElement : MonoBehaviour
{
    #region VARIABLES

    [SerializeField] private Text KeyUI;
    [SerializeField] private Image ImageUI;
    [SerializeField] private Button ButtonUI;

    public UMA.OverlayColorData OverlayColorData;
    #endregion

    #region PROPERTIES

    public string Key
    {
        get
        {
            if (KeyUI)
            {
                return KeyUI.text;
            }

            return "";
        }
    }

    protected FrontierUMAUIManager UMAUIManager
    {
        get
        {
            return FrontierUMAUIManager.Instance;
        }
    }

    #endregion

    #region INITIALIZATION

    private void Start()
    {
        if (!ButtonUI)
        {
            ButtonUI = GetComponent<Button>();
        }

        if (ButtonUI)
        {
            ButtonUI.onClick.AddListener(Select);
        }
    }

    public void Setup(string key, UMA.OverlayColorData recipe)
    {
        if (KeyUI)
        {
            KeyUI.text = key;
        }

        if (ImageUI)
        {
            ImageUI.color = recipe.color;
        }

        OverlayColorData = recipe;
    }

    public void Select()
    {
        if (UMAUIManager)
        {
            UMAUIManager.SelectSubColorElement(this);
        }
    }

    #endregion
}
