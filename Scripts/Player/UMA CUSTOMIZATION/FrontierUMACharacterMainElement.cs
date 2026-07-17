using UnityEngine;
using UnityEngine.UI;

public class FrontierUMACharacterMainElement : MonoBehaviour
{
    #region VARIABLES

    [SerializeField] private Text KeyUI;
    [SerializeField] private Button ButtonUI;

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

    public void Setup(string key)
    {
        if (KeyUI)
        {
            KeyUI.text = key;
        }
    }

    public void Select()
    {
        if (UMAUIManager)
        {
            UMAUIManager.SelectMainElement(this);
        }
    }

    #endregion
}
