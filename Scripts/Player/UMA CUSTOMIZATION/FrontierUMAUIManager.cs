using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UMA;
using System.Text;
using System.Linq;
using UMA.CharacterSystem;
using System.Security.Cryptography;
//using UnityEditor.Animations;

public class FrontierUMAUIManager : MonoBehaviour
{
    #region VARIABLES

    [Header("MAIN SETTIGS")]
    [SerializeField] private DynamicCharacterAvatar _Avatar;
    [SerializeField] private UMA.UMAGlobalContext uMAGlobalContext;
    public string UMAData;
    [SerializeField] private float UMABuildDelay = 0.2f;
    [SerializeField] private int UMALayerIndex = 0;

    [Header("CUSTOM AVATAR SETTIGS")]
    [SerializeField] private bool UseSeparateModelForPreview = false;
    [SerializeField] private bool RemoveRigidbodyAndColliderOnLoad = false;
    //[SerializeField] private AnimatorController OverriderAnimatorController;
    [SerializeField] private DynamicCharacterAvatar CustomAvatar;
    [SerializeField] private SkinnedMeshRenderer customAvatarRenderer;
    [SerializeField] private UMACharacterZoom CharacterZoom;

    [Header("CUSTOMIZATION")]
    [SerializeField] private CustomizationClass CustomizationUI = new CustomizationClass();

    [Header("CAMBOT")]
    [SerializeField] private Animation CambotAnimator;

    private int defalutCustomPlayerLayer;
    private int defalutPlayerLayer;
    private Vector3 previousPlayerLocalPos;
    #endregion

    #region PROPERTIES

    private SkinnedMeshRenderer CustomAvatarRenderer
    {
        get
        {
            if (!customAvatarRenderer)
            {
                if (CustomAvatar)
                {
                    customAvatarRenderer = CustomAvatar.GetComponentInChildren<SkinnedMeshRenderer>();
                }
            }

            return customAvatarRenderer;
        }
    }

    public List<KeyValuePair<string, List<UMATextRecipe>>> AllRecipeKeys
    {
        get
        {
            if (UseSeparateModelForPreview)
            {
                if (CustomAvatar)
                {
                    Dictionary<string, List<UMATextRecipe>> Recipes = CustomAvatar.AvailableRecipes;
                    List<KeyValuePair<string, List<UMATextRecipe>>> AllKeys = Recipes.ToList();
                    AllKeys.Sort((x, y) => x.Key.CompareTo(y.Key));

                    return AllKeys;
                } 
            }
            else
            if (Avatar)
            {
                Dictionary<string, List<UMATextRecipe>> Recipes = Avatar.AvailableRecipes;
                List<KeyValuePair<string, List<UMATextRecipe>>> AllKeys = Recipes.ToList();
                AllKeys.Sort((x, y) => x.Key.CompareTo(y.Key));

                return AllKeys;
            }

            return null;
        }
    }

    public Dictionary<string, List<UMATextRecipe>> AllAvailableRecipes
    {
        get
        {
            if (UseSeparateModelForPreview)
            {
                if (CustomAvatar)
                {
                    return CustomAvatar.AvailableRecipes;
                } 
            }
            else
            if (Avatar)
            {
                return Avatar.AvailableRecipes;
            }

            return null;
        }
    }

    public List<UMATextRecipe> AllSlotRecipes
    {
        get
        {
            if (CustomizationUI.CurrenMainElement)
            {
                if (UseSeparateModelForPreview)
                {
                    if (CustomAvatar)
                    {
                        var recipes = CustomAvatar.AvailableRecipes[CustomizationUI.CurrenMainElement.Key];
                        if (recipes != null)
                        {
                            return recipes;
                        } 
                    }
                }
                else
                if (Avatar)
                {
                    var recipes = Avatar.AvailableRecipes[CustomizationUI.CurrenMainElement.Key];
                    if (recipes != null)
                    {
                        return recipes;
                    }
                }
            }

            return null;
        }
    }

    public List<OverlayColorData> AllSharedColors
    {
        get
        {
            if (CustomizationUI.CurrenSubElement)
            {
                var SharedColors = CustomizationUI.CurrenSubElement.Recipe.SharedColors;
                var keys = new List<OverlayColorData>(SharedColors);
                keys.Sort((x, y) => x.name.CompareTo(y.name));
                
                return keys;
            }

            return null;
        }
    }

    public List<OverlayColorData> AllSharedSubColors
    {
        get
        {
            if (CustomizationUI.CurrenMainColorElement)
            {
                List<OverlayColorData> colors = new List<OverlayColorData>(CustomizationUI.CurrenMainColorElement.OverlayColor.colors);
                colors.Sort((x, y) => x.name.CompareTo(y.name));

                return colors;
            }

            return null;
        }
    }

    public DynamicCharacterAvatar Avatar
    {
        get
        {
            return _Avatar;
        }
    }

    private SkinnedMeshRenderer _AvatarRenderer;
    public SkinnedMeshRenderer AvatarRenderer
    {
        get
        {
            if (!_AvatarRenderer)
            {
                if (Avatar)
                {
                    _AvatarRenderer = Avatar.GetComponentInChildren<SkinnedMeshRenderer>(); 
                }
            }

            return _AvatarRenderer;
        }
    }

    private static FrontierUMAUIManager instance;

    public static FrontierUMAUIManager Instance
    {
        get
        {
            if (!instance)
            {
                instance = FindFirstObjectByType<FrontierUMAUIManager>();
            }

            return instance;
        }
    }

    #endregion

    #region INITIALIZATION

    private void Awake()
    {
        //UMAData = PlayerPrefs.GetString("PlayerUMAData", "");
    }

    private void Start()
    {
        //LoadUMAData();
    }

    #endregion

    #region CUSTOMIZATION METHODS

    [ContextMenu("LOAD AVATAR")]
    public void LoadUMAData()
    {
        UMAData = PlayerPrefs.GetString("PlayerUMAData", "");
        if (!string.IsNullOrEmpty(UMAData))
        {
            AvatarDefinition adf = AvatarDefinition.FromCompressedString(UMAData, '|');

            if (Avatar)
            {
                Avatar.LoadAvatarDefinition(adf);
            }
           

            BuildCharacter(true);
        }
        else
        {
            SaveUMAData();
        }
    }

    public void SaveUMAData()
    {
        var compressedString = "";

      
        {
            compressedString = Avatar.GetAvatarDefinition(true).ToCompressedString("|");
        }

        UMAData = compressedString;

        PlayerPrefs.SetString("PlayerUMAData", UMAData);
    }

    [ContextMenu("LOAD AND UPDATE DATA")]
    public void UpdateCustomizationMainUI()
    {
        if (CustomizationUI.MainElementsPrefab && CustomizationUI.MainElementsContent)
        {
            CleanCustomizationMainItems();

            if (AllRecipeKeys != null)
            {
                foreach (var TextRecipe in AllRecipeKeys)
                {
                    if (!MainElementsFilterExists(TextRecipe.Key))
                    {
                        var SlotRecipes = AllAvailableRecipes[TextRecipe.Key];

                        // CHECK IF NO RECIPES
                        if (SlotRecipes.Count > 0)
                        {
                            var go = Instantiate(CustomizationUI.MainElementsPrefab, CustomizationUI.MainElementsContent);

                            go.name = "slot_" + TextRecipe.Key;

                            var Controller = go.GetComponent<FrontierUMACharacterMainElement>();
                            if (Controller)
                            {
                                Controller.Setup(TextRecipe.Key);

                                CustomizationUI.MainElements.Add(Controller);
                            }
                        } 
                    }
                }
            }

            SetUMALayerOnPlayer();
        }
        
        ResetCameraZoom();
    }

    public void UpdateCustomizationSubUI()
    {
        if (CustomizationUI.SubElementsPrefab && CustomizationUI.SubElementsContent)
        {
            CleanCustomizationSubItems();

            if (AllSlotRecipes != null)
            {
                foreach (var utr in AllSlotRecipes)
                {
                    if (utr != null)
                    {
                        string Name;
                        if (string.IsNullOrEmpty(utr.DisplayValue))
                            Name = utr.name;
                        else
                            Name = utr.DisplayValue;

                        var go = Instantiate(CustomizationUI.SubElementsPrefab, CustomizationUI.SubElementsContent);

                        go.name = "slot_" + Name;

                        var Controller = go.GetComponent<FrontierUMACharacterSubElement>();
                        if (Controller)
                        {
                            var avatar = UseSeparateModelForPreview ? CustomAvatar : Avatar;

                            Controller.Setup(Name, avatar.activeRace.name, utr);

                            CustomizationUI.SubElements.Add(Controller); 
                        }
                    }
                }
            }

            SetUMALayerOnPlayer(); 
        }
    }

    public void UpdateCustomizationMainColorsUI()
    {
        if (CustomizationUI.MainColorsPrefab && CustomizationUI.MainColorsContent)
        {
            CleanCustomizationMainColorItems();

            if (AllSharedColors != null)
            {
                foreach (var OverlayColor in AllSharedColors)
                {
                    if (OverlayColor != null)
                    {
                        var go = Instantiate(CustomizationUI.MainColorsPrefab, CustomizationUI.MainColorsContent);

                        go.name = OverlayColor.name;

                        var Controller = go.GetComponent<FrontierUMACharacterMainColorElement>();
                        if (Controller)
                        {
                            var currColors = CustomizationUI.ClothingColor;
                            if (OverlayColor.name.ToLower() == "skin")
                                currColors = CustomizationUI.SkinColor;
                            else if (OverlayColor.name.ToLower() == "hair")
                                currColors = CustomizationUI.HairColor;
                            else if (OverlayColor.name.ToLower() == "eyes")
                                currColors = CustomizationUI.EyesColor;

                            Controller.Setup(OverlayColor.name, currColors);

                            CustomizationUI.MainColorElements.Add(Controller); 
                        }
                    }
                }
            }

            SetUMALayerOnPlayer(); 
        }
    }

    public void UpdateCustomizationColorsSubUI()
    {
        if (CustomizationUI.SubColorsPrefab && CustomizationUI.SubColorsContent)
        {
            CleanCustomizationColorSubItems();

            if (AllSharedSubColors != null)
            {
                foreach (var OverlayColor in AllSharedSubColors)
                {
                    if (OverlayColor != null)
                    {
                        var go = Instantiate(CustomizationUI.SubColorsPrefab, CustomizationUI.SubColorsContent);

                        go.name = OverlayColor.name;

                        var Controller = go.GetComponent<FrontierUMACharacterSubColorElement>();
                        if (Controller)
                        {
                            Controller.Setup(OverlayColor.name, OverlayColor);

                            CustomizationUI.ColorSubElements.Add(Controller); 
                        }
                    }
                }
            }

            SetUMALayerOnPlayer(); 
        }
    }

    #region FILTERS

    private bool MainElementsFilterExists(string Name)
    {
        foreach (var item in CustomizationUI.MainElementsFilter)
        {
            if (item.Equals(Name))
            {
                return true;
            }
        }

        return false;
    }

    #endregion

    #region SELECTION

    public void SelectMainElement(FrontierUMACharacterMainElement Element)
    {
        if (Element)
        {
            CustomizationUI.CurrenMainElement = Element;

            CameraZoomOnItem(CustomizationUI.CurrenMainElement.Key);

            UpdateCustomizationSubUI();
        }
    }

    public void SelectSubElement(FrontierUMACharacterSubElement Element)
    {
        if (Element)
        {
            if (CustomizationUI.CurrenSubElement)
            {
                if (Avatar)
                {
                    Avatar.ClearSlot(CustomizationUI.CurrenSubElement.Key); 
                }

                if (UseSeparateModelForPreview)
                {
                    CustomAvatar.ClearSlot(CustomizationUI.CurrenSubElement.Key);
                }
            }

            CustomizationUI.CurrenSubElement = Element;

            if (Avatar)
            {
                Avatar.SetSlot(CustomizationUI.CurrenSubElement.Recipe); 
            }

            if (UseSeparateModelForPreview)
            {
                CustomAvatar.SetSlot(CustomizationUI.CurrenSubElement.Recipe);
            }

            BuildCharacter(false);
        }

        UpdateCustomizationMainColorsUI();
    }

    public void SelectMainColorElement(FrontierUMACharacterMainColorElement Element)
    {
        if (Element)
        {
            CustomizationUI.CurrenMainColorElement = Element;

            UpdateCustomizationColorsSubUI();
        }

        UpdateCustomizationColorsSubUI();
    }

    public void SelectSubColorElement(FrontierUMACharacterSubColorElement Element)
    {
        if (Element)
        {
            if (CustomizationUI.CurrenColorSubElement)
            {
                if (Avatar)
                {
                    Avatar.ClearColor(CustomizationUI.CurrenColorSubElement.Key); 
                }

                if (UseSeparateModelForPreview)
                {
                    CustomAvatar.ClearColor(CustomizationUI.CurrenColorSubElement.Key);
                }
            }

            CustomizationUI.CurrenColorSubElement = Element;

            if (Avatar)
            {
                Avatar.SetColor(CustomizationUI.CurrenColorSubElement.Key, CustomizationUI.CurrenColorSubElement.OverlayColorData); 
            }

            if (UseSeparateModelForPreview)
            {
                CustomAvatar.SetColor(CustomizationUI.CurrenColorSubElement.Key, CustomizationUI.CurrenColorSubElement.OverlayColorData);
            }
        }

        SetUMALayerOnPlayer();
    }

    #endregion

    #region CLEANUP

    private void CleanCustomizationMainItems()
    {
        if (CustomizationUI.MainElements != null)
        {
            foreach (var item in CustomizationUI.MainElements)
            {
                if (item != null)
                {
                    Destroy(item.gameObject); 
                }
            }

            CustomizationUI.MainElements.Clear();

            CleanCustomizationSubItems(); 
        }
    }

    private void CleanCustomizationSubItems()
    {
        if (CustomizationUI.SubElements != null)
        {
            foreach (var item in CustomizationUI.SubElements)
            {
                if (item != null)
                {
                    Destroy(item.gameObject); 
                }
            }

            CustomizationUI.SubElements.Clear();

            CleanCustomizationMainColorItems(); 
        }
    }

    private void CleanCustomizationMainColorItems()
    {
        if (CustomizationUI.MainColorElements != null)
        {
            foreach (var item in CustomizationUI.MainColorElements)
            {
                if (item != null)
                {
                    Destroy(item.gameObject);
                }
            }

            CustomizationUI.MainColorElements.Clear();

            CleanCustomizationColorSubItems(); 
        }
    }

    private void CleanCustomizationColorSubItems()
    {
        if (CustomizationUI.ColorSubElements != null)
        {
            foreach (var item in CustomizationUI.ColorSubElements)
            {
                if (item != null)
                {
                    Destroy(item.gameObject);
                }
            }

            CustomizationUI.ColorSubElements.Clear(); 
        }
    }

    #endregion

    #endregion

    #region OTHER METHODS

    public void SetMaleGender(bool isMale)
    {
        if (_Avatar)
        {
            // Define the race to be used based on the gender
            string raceName = isMale ? "HumanBoy" : "HumanGirl";

            // Get the UMARaceData for the specified race
            _Avatar.activeRace.SetRaceData();

            // Change the race of the UMA avatar
            _Avatar.ChangeRace(raceName);
        }
    }

    private void ResetCameraZoom()
    {
        if (UseSeparateModelForPreview)
        {
            if (CharacterZoom)
            {
                CharacterZoom.ResetZoom();
            }
        }
    }
    private void CameraZoomOnItem(string Name)
    {
        if (!UseSeparateModelForPreview)
        {
            if (CharacterZoom)
            {
                CharacterZoom.SetZoomOnPos(Name, false);
            }
        }
        else
        {
            if (CustomAvatar)
            {
                var characterZoom = CustomAvatar.GetComponentInChildren<UMACharacterZoom>();

                if (characterZoom)
                {
                    characterZoom.SetZoomOnPos(Name, false); 
                }
            }
        }
    }

    private void BuildCharacter(bool build = true)
    {
        StartCoroutine(BuildCharacterCoroutine(build));
    }

    [ContextMenu("FORCE BUILD CHARACTER")]
    private void ForceBuildCharacter()
    {
        StartCoroutine(BuildCharacterCoroutine(true));
    }

    private IEnumerator BuildCharacterCoroutine(bool build)
    {
        yield return new WaitForSecondsRealtime(UMABuildDelay);

        if (UseSeparateModelForPreview)
        {
            if (CustomAvatar)
            {
                CustomAvatar.BuildCharacter();
            }

            if (RemoveRigidbodyAndColliderOnLoad)
            {
                StartCoroutine(RigidbodyAndColliderCheck(Avatar));
            }
        }

        if (Avatar)
        {
            Avatar.BuildCharacter();
        }
    }

    private IEnumerator RigidbodyAndColliderCheck(DynamicCharacterAvatar UMAController)
    {
        if (UMAController)
        {
            yield return new WaitForSecondsRealtime(UMABuildDelay);

            Destroy(UMAController.GetComponent<Rigidbody>());
            Destroy(UMAController.GetComponent<CapsuleCollider>());

            UMAController.transform.localPosition = Vector3.zero;
            UMAController.transform.localRotation = Quaternion.identity;

            //if (UMAController)
            //{
            //    var UMAAnimator = Avatar.GetComponent<Animator>();
            //    if (UMAAnimator)
            //    {
            //        if (OverriderAnimatorController)
            //        {
            //            UMAAnimator.runtimeAnimatorController = OverriderAnimatorController;
            //        }
            //    } 
            //}
        }
    }

    private void SetUMALayerOnPlayer()
    {
        StartCoroutine(UMAPlayerLayerSetCoroutine());
    }

    private IEnumerator UMAPlayerLayerSetCoroutine()
    {
        yield return 0;

        if (AvatarRenderer)
        {
            if (AvatarRenderer.gameObject.layer != UMALayerIndex)
            {
                defalutPlayerLayer = AvatarRenderer.gameObject.layer;
                AvatarRenderer.gameObject.layer = UMALayerIndex; 
            }
        }

        if (Avatar)
        {
            previousPlayerLocalPos = Avatar.transform.localPosition;
        }

        if (UseSeparateModelForPreview)
        {
            if (CustomAvatarRenderer)
            {
                if (CustomAvatarRenderer.gameObject.layer != UMALayerIndex)
                {
                    defalutCustomPlayerLayer = CustomAvatarRenderer.gameObject.layer;
                    CustomAvatarRenderer.gameObject.layer = UMALayerIndex;
                }
            } 
        }
    }

    public void ResetUMAPlayerSettings()
    {
        if (AvatarRenderer)
        {
            AvatarRenderer.gameObject.layer = defalutPlayerLayer;
        }

        if (Avatar)
        {
            Avatar.transform.localPosition = previousPlayerLocalPos;
        }

        if (UseSeparateModelForPreview)
        {
            if (CustomAvatarRenderer)
            {
                CustomAvatarRenderer.gameObject.layer = defalutCustomPlayerLayer;
            } 
        }

        BuildCharacter();
    }

    #endregion

    #region SUB CLASSES

    [System.Serializable]
    public class CustomizationClass
    {
        [Header("CUSTOMIZATION MAIN MEMBERS")]
        public GameObject MainElementsPrefab;
        public Transform MainElementsContent;
        public string[] MainElementsFilter;

        [Header("CUSTOMIZATION SUB MEMBERS")]
        public GameObject SubElementsPrefab;
        public Transform SubElementsContent;
        public string[] SubElementsFilter;

        [Header("CUSTOMIZATION COLOR MAIN MEMBERS")]
        public GameObject MainColorsPrefab;
        public Transform MainColorsContent;
        public string[] MainColorsElementsFilter;

        [Header("CUSTOMIZATION SUB COLOR MEMBERS")]
        public GameObject SubColorsPrefab;
        public Transform SubColorsContent;
        public string[] SubColorsElementsFilter;

        [Header("COLORS")]
        public SharedColorTable HairColor;
        public SharedColorTable SkinColor;
        public SharedColorTable EyesColor;
        public SharedColorTable ClothingColor;

        public List<FrontierUMACharacterMainElement> MainElements = new List<FrontierUMACharacterMainElement>();
        public FrontierUMACharacterMainElement CurrenMainElement;
        public List<FrontierUMACharacterSubElement> SubElements = new List<FrontierUMACharacterSubElement>();
        public FrontierUMACharacterSubElement CurrenSubElement;
        public List<FrontierUMACharacterMainColorElement> MainColorElements = new List<FrontierUMACharacterMainColorElement>();
        public FrontierUMACharacterMainColorElement CurrenMainColorElement;
        public List<FrontierUMACharacterSubColorElement> ColorSubElements = new List<FrontierUMACharacterSubColorElement>();
        public FrontierUMACharacterSubColorElement CurrenColorSubElement;


    }

    #endregion
}
