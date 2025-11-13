using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI PhaseText;
    [SerializeField] TextMeshProUGUI MoveText;
    [SerializeField] GameObject winPanel;
    [SerializeField] TextMeshProUGUI winText;

    [SerializeField] GameManager gm;

    private bool _gameOver = false;

    private void Start()
    {
        UpdateInstruction("Place a piece, 9 left");
        if (winPanel != null)
            winPanel.SetActive(false);
    }

    public void OnGameEnd(object sender, WinEvent w)
    {
        _gameOver = true;
        if (winPanel != null)
            winPanel.SetActive(true);
        string name = w.winner == 0 ? "Player 1" : "Player 2";
        Color playerColor = w.winner == 0 ? Color.white : Color.red;

        winText.text = $"{name} wins!";
        winText.color = playerColor;
    }

    public void UpdateTurnText(string playerName, Color playerColor)
    {
        PhaseText.text = playerName;
        PhaseText.color = playerColor;
    }

    public void UpdateInstruction(string text)
    {
        MoveText.text = text;
    }

    public void RestartGame()
    {
        if (winPanel != null)
            winPanel.SetActive(false);

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToMainMenu()
    {
        if (winPanel != null)
            winPanel.SetActive(false);

        SceneManager.LoadScene("MainMenuScene");
    }

    public bool IsGameOverFlag() => _gameOver;
}
