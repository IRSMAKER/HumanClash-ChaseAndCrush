using PixelForgeStudiosSMCPVTLTDPK;
using PlayFab;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UMA;
using UMA.CharacterSystem;
using UnityEngine;
using UnityEngine.UI;

public class CharacterCustomizationManager : MonoBehaviour
{

    public static CharacterCustomizationManager Instance;

    public DynamicCharacterAvatar avatar;
    public NewUMAGUI newUMAGUI;
    public GameObject itemObject;
    public Transform content;
    public Camera viewCamera;
    public Button[] CatagoriesButton;
    
    private bool lerping;
    private Vector3 lerpTo;
    private float lerpPos = 0.0f;
    private Vector3 LerpStart;
    [Header("MAIN SETTIGS")]
    [SerializeField] string[] SkipWardrobes = new string[] 
    { 
        "MaleEye1", 
        "MaleEye3", 
        "MaleEye5", 
        "MaleShirt1",
        "MaleShirt3",
        "MaleShorts1",
        "MaleShorts2"
    };

    public string UMAData;

    public string AvatarRace
    {
        get
        {
            var raceName = avatar.activeRace.name;

            if (raceName == "HumanBoy")
            {
                raceName = "HumanMale";
            }
            else
            if (raceName == "HumanGirl")
            {
                raceName = "HumanFemale";
            }

            return raceName;
        }
    }


    private void Awake()
    {
        UMAData = PlayerPrefs.GetString("PlayerUMAData", "");
        if (Instance == null)
        {
            Instance = this;
        }
    }
    private void Start()
    {
        for (int i = 0; i < CatagoriesButton.Length; i++)
        {
            int index = i; 
            CatagoriesButton[i].onClick.AddListener(() => OnCatagoryClicked(index));
        }

        //LoadUMAData();
    }
    private void Update()
    {
        if (lerping)
        {
            lerpPos += newUMAGUI.lerpSpeed * Time.deltaTime;
            if (lerpPos > 1.0f)
            {
                lerpPos = 1.0f;
                lerping = false;
            }
            viewCamera.transform.position = Vector3.Lerp(LerpStart, lerpTo, newUMAGUI.lerpCurve.Evaluate(lerpPos));
        }
    }
    private void OnEnable()
    {
        //if (DatabaseManager.Instance)
        //{
        //    SetMaleGender(DatabaseManager.Instance.IsGenderMale);
        //}

        OpenCatagories(2);
        if(2 < CatagoriesButton.Length)
        {
            CatagoriesButton[2].targetGraphic.color = Color.green;
        }
    }

    public void SetMaleGender(bool isMale)
    {
        if (avatar)
        {
            // Define the race to be used based on the gender
            string raceName = isMale ? "HumanBoy" : "HumanGirl";

            // Get the UMARaceData for the specified race
            avatar.activeRace.SetRaceData();

            // Change the race of the UMA avatar
            avatar.ChangeRace(raceName); 
            avatar.LoadDefaultWardrobe();
            avatar.BuildCharacter(true);
        }
    }

    public void DeselectButtons()
    {
        foreach (var button in CatagoriesButton)
        {
            if (button)
            {
                button.targetGraphic.color = Color.white;
            }
        }
    }

    public void OnCatagoryClicked(int val)
    {
        for (int i = 0; i < CatagoriesButton.Length; i++)
        {
            if(val == i)
            {
                CatagoriesButton[i].GetComponent<Image>().color = Color.green;
            }
            else
            {
                CatagoriesButton[i].GetComponent<Image>().color = Color.white;
            }
        }
        OpenCatagories(val);
    }
    public void OpenCatagories(int val)
    {
        switch (val)
        {
            case 0: // Eyes
                OnEyeSelected();
                break;
            case 1: // Hair
                OnHairSelected();
                break;
            case 2: // Chest
                OnChestSelected();
                break;
            case 3: // Legs
                OnLegsSelected();
                break;
            case 4: // Feet
                OnFeetSelected();
                break;
            default:
                Debug.LogError("Invalid category index");
                break;
        }
        }

    public void OnEyeSelected()
    {
        if (newUMAGUI.FacePos != null)
        {
           StartLerp(newUMAGUI.FacePos, newUMAGUI.FaceBoneName, newUMAGUI.FaceBoneOffset);
        }
        content.Clear();
        spawnItems(newUMAGUI.FaceItems);

    }
    public void OnHairSelected()
    {
        if (newUMAGUI.FacePos != null)
        {
            StartLerp(newUMAGUI.FacePos, newUMAGUI.FaceBoneName, newUMAGUI.FaceBoneOffset);
        }
        content.Clear();
        spawnItems(newUMAGUI.HairItems);

    }
    public void OnChestSelected()
    {
        if (newUMAGUI.BodyPos != null)
        {
            StartLerp(newUMAGUI.BodyPos, "", 0.0f);
        }
        content.Clear();
        spawnItems(newUMAGUI.BodyItems);

    }
    public void OnLegsSelected()
    {
        if (newUMAGUI.LegsPos != null)
        {
            StartLerp(newUMAGUI.LegsPos, newUMAGUI.LegsBoneName, newUMAGUI.LegsBoneOffset);
        }
        content.Clear();
        spawnItems(newUMAGUI.LegsItems);
    }
    public void OnFeetSelected()
    {
        if (newUMAGUI.FeetPos != null)
        {
            StartLerp(newUMAGUI.FeetPos, newUMAGUI.LegsBoneName, newUMAGUI.LegsBoneOffset);
        }
        content.Clear();
        spawnItems(newUMAGUI.FeetItems);

    }
    public void spawnItems(List<UMAWardrobeRecipe> items)
    {
        Dictionary<string, List<UMAWardrobeRecipe>> SortedItems = new Dictionary<string, List<UMAWardrobeRecipe>>();

        if (content != null)
        {
            //GameObject gridContainer = Instantiate(itemObject, content);

            foreach (UMAWardrobeRecipe item in items)
            {
                if (!SkipWardrobes.Contains(item.name) && item.compatibleRaces.Contains(AvatarRace))
                {
                    GameObject itemObj = Instantiate(itemObject, content.transform);

                    PlayerItem effector = itemObj.GetComponent<PlayerItem>();
                    effector.Setup(newUMAGUI, item);
                }
            }
        }
    }
   

    private void StartLerp(Transform pos, string bone, float offset)
    {
        LerpStart = viewCamera.transform.position;
        lerpTo = GetLerpPosition(pos, bone, offset);
        lerping = true;
        lerpPos = 0.0f;
    }
    private Vector3 GetLerpPosition(Transform pos, string bone, float offset)
    {
        float boneY = pos.position.y;
        Transform boneXform = avatar.umaData.skeleton.GetBoneTransform(bone);
        if (boneXform != null)
        {
            boneY = boneXform.position.y;
        }
        Vector3 newPos = new Vector3(pos.position.x, boneY + offset, pos.position.z);
        return newPos;
    }

    #region Save and Load
    [ContextMenu("LOAD AVATAR")]
    private void LoadUMAData()
    {
        if (PlayFabClientAPI.IsClientLoggedIn() && PlayFabLogin.Instance)
        {
            UMAData = PlayFabLogin.Instance.PlayerAvatarUrl;
        }

        if (!string.IsNullOrEmpty(UMAData))
        {
            AvatarDefinition adf = AvatarDefinition.FromCompressedString(UMAData, '|');

            if (avatar)
            {
                avatar.LoadAvatarDefinition(adf);
                avatar.BuildCharacter();
            }
        }
    }

    public void SaveUMAData()
    {
        // SAVE THE DATA TO PLAYFAB IF LOGGED IN
        if (Manager.Instance && Manager.Instance.MainPlayer)
        {
            var playerInitializer = Manager.Instance.MainPlayer.GetComponent<FrontierPlayerUMAInitializer>();
            if (playerInitializer)
            {
                playerInitializer.SaveAvatarData(false);
            }
        }
        else
        {
            var compressedString = avatar.GetAvatarDefinition(true).ToCompressedString("|");

            UMAData = compressedString;

            // SAVE THE DATA LOCALLY
            PlayerPrefs.SetString("PlayerUMAData", UMAData);
        }
    }
    #endregion
}

