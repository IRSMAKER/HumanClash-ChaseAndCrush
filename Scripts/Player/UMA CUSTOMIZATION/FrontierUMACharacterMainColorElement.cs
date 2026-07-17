using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FrontierUMACharacterMainColorElement : MonoBehaviour
{
    #region VARIABLES

    [SerializeField] private Text KeyUI;
    [SerializeField] private Button ButtonUI;

    public UMA.SharedColorTable OverlayColor;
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

    public void Setup(string key, UMA.SharedColorTable recipe)
    {
        if (KeyUI)
        {
            KeyUI.text = key;
        }

        OverlayColor = recipe;
    }

    public void Select()
    {
        if (UMAUIManager)
        {
            UMAUIManager.SelectMainColorElement(this);
        }
    }

    #endregion
}
