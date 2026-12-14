using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class PauseManager : MonoBehaviour
{
    [SerializeField] GameObject PauseMenuUI;
    public bool isPaused;

    void Update()
    {
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isPaused)
            {
                ReStartGame();
            }
            else
            {
                PauseGame();
            }
        }
    }

    private void ReStartGame()
    {
        Time.timeScale = 1f;
        isPaused = false;

        PauseMenuUI.SetActive(false);
    }

    private void PauseGame()
    {
        Time.timeScale = 0f;
        isPaused = true;

        PauseMenuUI.SetActive(true);
    }
}
