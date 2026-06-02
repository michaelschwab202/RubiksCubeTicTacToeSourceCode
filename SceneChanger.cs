using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneChanger : MonoBehaviour
{
 
    public static void GoToScene(int sceneId)
    {
        SceneManager.LoadScene(sceneId);
    }
    public static void MainMenu()
    {
        SceneManager.LoadScene(0);
    }

    public static void QuitGame()
    {
        // Closes the standalone built game
        Application.Quit();

        // Stops play mode if running inside the Unity Editor
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
