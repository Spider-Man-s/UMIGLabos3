using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{

    [SerializeField] GameObject ESCMenu;
    [SerializeField] UIManager uiManager;
    private bool isPaused = false;

    private void Start()
    {
        ESCMenu.SetActive(false);
    }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !uiManager.IsGameOverFlag())
        {
            isPaused = !isPaused;
            if (isPaused)
            {
                ESCMenu.SetActive(true);
            }
            else
            {
                StartCoroutine(DisableAfterClose());
            }
        }
    }

    IEnumerator DisableAfterClose()
    {
        yield return new WaitForSecondsRealtime(0.3f);
        ESCMenu.SetActive(false);
    }


    public void ContinueGame()
    {
        StartCoroutine(DisableAfterClose());
        isPaused = !isPaused;
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        SceneManager.LoadScene("MainMenuScene");
    }
}
