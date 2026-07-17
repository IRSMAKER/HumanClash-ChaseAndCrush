using PixelForgeStudiosSMCPVTLTDPK;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneManagement : MonoBehaviour
{
    #region VARIABLES

    private static SceneManagement instance;

    #endregion

    #region PROPERTIES

    public static SceneManagement Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<SceneManagement>();
                if (instance == null)
                {
                    GameObject obj = new GameObject("SceneManagement");
                    instance = obj.AddComponent<SceneManagement>();
                }
            }
            return instance;
        }
    }

    #endregion

    #region SCENE METHODS

    /// <summary>
    /// Restarts the current scene
    /// </summary>
    public void RestartCurrentScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Continue()
    {
        StartCoroutine(ContinueCoroutine());
    }

    private IEnumerator ContinueCoroutine()
    {
        yield return new WaitForSeconds(2f);

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

    public void PauseGame()
    {
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        Time.timeScale = 1f;
    }

    public void ExitGame()
    {
        Application.Quit();
    }

    #endregion
}
