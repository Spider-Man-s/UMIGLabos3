using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
public class RestartManager : MonoBehaviour
{
    [SerializeField] GameObject RestartMenu;


    public void RestartGame()
    {
        StartCoroutine(RestartAfterDelay(1f));
    }

    IEnumerator RestartAfterDelay(float delay)
    {
        RestartMenu.SetActive(true);
        yield return new WaitForSecondsRealtime(delay);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        RestartMenu.SetActive(false);
    }
}
