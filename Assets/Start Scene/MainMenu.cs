using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    public GameObject image;
    public GameObject get_instruction_menu;

    public void Start()
    {
        if (PlayerPrefs.HasKey("readmeon")) Destroy(image);
    }

    public void FixedUpdate()
    {
        Cursor.visible = true;
        //Cursor.lockState = CursorLockMode.Confined;
    }
    public void ContinueGame()
    {
        if (PlayerPrefs.HasKey("loadLevel"))
        {
            PlayerPrefs.SetInt("loadLevel", 1);
            PlayerPrefs.Save();
            SceneManager.LoadScene("Menu");
        }
        else get_instruction_menu.SetActive(true);
    }

    public void StartGame()
    {
        PlayerPrefs.SetInt("loadLevel", 2);
        PlayerPrefs.Save();
        get_instruction_menu.SetActive(true);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
    public void Readme()
    {
        PlayerPrefs.SetInt("readmeon", 1);
        PlayerPrefs.Save();
        Destroy(image);
    }

    public void instructionYesButton()
    {
        SceneManager.LoadScene("Menu");
    }

    public void instructionNoButton()
    {
        SceneManager.LoadScene("Menu");
    }
}
