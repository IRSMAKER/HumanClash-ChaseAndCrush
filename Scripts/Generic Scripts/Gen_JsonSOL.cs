using System.IO;
using UnityEngine;

[System.Serializable]
public class Gen_JsonSOL : MonoBehaviour
{
    #region VARIABLES

    [SerializeField] protected string FILE_PATH = "";
    [SerializeField] protected string FILE_NAME = "Unknown.json";

    #endregion

    #region SAVING AND LOADING

    private void CheckCreateDirectory()
    {
        if (!Directory.Exists(FILE_PATH))
        {
            Directory.CreateDirectory(FILE_PATH);
        }
    }

    protected void Save<T>(T Data)
    {
        CheckCreateDirectory();

        // CHECK IF FILE ALREADY EXISTS THEN DELETE OLD ONE AND SAVE THE NEW FILE

        var path = FILE_PATH + FILE_NAME;

        if (File.Exists(path))
        {
            File.Delete(path);

            var text = JsonUtility.ToJson(Data, true);

            File.WriteAllText(path, text);
        }
        else
        // ELSE JUST CREATE NEW FILE
        {
            var text = JsonUtility.ToJson(Data, true);

            File.WriteAllText(path, text);
        }
    }

    protected T Load<T>(T Data)
    {
        CheckCreateDirectory();

        // CHECK IF FILE ALREADY EXISTS THEN LOAD THE FILE
        var path = FILE_PATH + FILE_NAME;

        if (File.Exists(path))
        {
            Data = JsonUtility.FromJson<T>(File.ReadAllText(path));
        }
        else
        {
            Save(Data);
        }

        return Data;
    }

    public virtual void SaveData(){}
    public virtual void LoadData(){}

    #endregion
}
