//using FrontierUtility;
using UnityEngine;
using UnityEngine.UI;

public class FrontierUMACharacterSubElement : MonoBehaviour
{
    #region VARIABLES

    [SerializeField] private Image PreviewUI;
    [SerializeField] private Text KeyUI;
    [SerializeField] private Button ButtonUI;

    public UMA.UMATextRecipe Recipe;

    private string _key;

    #endregion

    #region PROPERTIES

    public string Key
    {
        get
        {
            return _key;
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

    public void Setup(string key, string raceName, UMA.UMATextRecipe recipe)
    {
        _key = key;
        if (KeyUI)
        {
            KeyUI.text = key;
        }

        if (PreviewUI)
        {
            var preview = recipe.GetWardrobeRecipeThumbFor(raceName);
            if (preview)
            {
                PreviewUI.sprite = preview;
            }
        }

        Recipe = recipe;
    }

    public void Select()
    {
        if (UMAUIManager)
        {
            UMAUIManager.SelectSubElement(this);
        }
    }

    #endregion
}
