using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class PauseMenuController : MonoBehaviour
{
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private GameObject pauseRoot;
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button firstSettingButton;
    [SerializeField] private KeyConfig[] keySettings;
    [SerializeField, Tooltip("ポーズを開閉するキー。ゲーム操作の無効化とは別に受け付けます。")]
    private string pauseBinding = "<Keyboard>/escape";

    private readonly List<InputAction> disabledActions = new List<InputAction>();
    private InputAction pauseAction;
    private GameTimeController gameTime;
    private bool ownsPause;
    public bool IsOpen => ownsPause;
    public bool IsSettingsOpen => ownsPause && settingsPanel.activeSelf;

    private void Awake()
    {
        gameTime = GameTimeController.GetOrCreate();
        pauseRoot.SetActive(false);
        pauseAction = new InputAction("Pause", InputActionType.Button, pauseBinding);
        pauseAction.AddBinding("<Gamepad>/start");
        pauseAction.performed += OnPausePerformed;
        if (EventSystem.current == null)
        {
            GameObject events = new GameObject("EventSystem", typeof(EventSystem));
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
    }

    private void OnEnable() { pauseAction?.Enable(); }
    private void OnPausePerformed(InputAction.CallbackContext context)
    {
        if (!KeyConfig.ConsumesMenuInput)
            HandlePauseInput();
    }

    public void HandlePauseInput()
    {
        if (KeyConfig.ConsumesMenuInput) return;
        if (IsSettingsOpen) CloseSettings();
        else if (ownsPause) ResumeGame();
        else OpenPause();
    }

    public void OpenPause()
    {
        if (ownsPause || KeyConfig.ConsumesMenuInput) return;
        ownsPause = true;
        ClearPlayerInput();
        disabledActions.Clear();
        HashSet<InputAction> captured = new HashSet<InputAction>();
        CaptureActions(inputActions, captured);
        foreach (PlayerInput player in PlayerInput.all)
            CaptureActions(player.actions, captured);
        gameTime.SetPaused(true);
        pauseRoot.SetActive(true);
        settingsPanel.SetActive(false);
        mainPanel.SetActive(true);
        Select(resumeButton);
    }

    private void CaptureActions(InputActionAsset asset, HashSet<InputAction> captured)
    {
        InputActionMap map = asset != null ? asset.FindActionMap("KeyControl") : null;
        if (map == null) return;
        foreach (InputAction action in map.actions)
        {
            if (action.enabled && captured.Add(action))
            {
                disabledActions.Add(action);
                action.Disable();
            }
        }
    }

    public void ResumeGame()
    {
        if (!ownsPause || KeyConfig.ConsumesMenuInput) return;
        CloseMenu();
        gameTime.SetPaused(false);
    }

    private void CloseMenu()
    {
        pauseRoot.SetActive(false);
        ownsPause = false;
        ClearPlayerInput();
        foreach (InputAction action in disabledActions) action.Enable();
        disabledActions.Clear();
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void OpenSettings()
    {
        if (!ownsPause) return;
        mainPanel.SetActive(false);
        settingsPanel.SetActive(true);
        foreach (KeyConfig setting in keySettings) setting.RefreshDisplay();
        Select(firstSettingButton);
    }

    public void CloseSettings()
    {
        if (KeyConfig.ConsumesMenuInput) return;
        settingsPanel.SetActive(false);
        mainPanel.SetActive(true);
        Select(resumeButton);
    }

    public void ResetKeySettings()
    {
        foreach (KeyConfig setting in keySettings) setting.ResetOverrides();
    }

    public void ReturnToTitle()
    {
        if (KeyConfig.ConsumesMenuInput) return;
        CloseMenu();
        gameTime.ResetForSceneChange();
        GameFlowManager.ReturnToTitle();
    }

    private static void ClearPlayerInput()
    {
        foreach (PlayerController player in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            player.ClearPendingInput();
    }

    private static void Select(Button button)
    {
        if (EventSystem.current != null && button != null)
            EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    private void OnDisable()
    {
        pauseAction?.Disable();
        if (!ownsPause) return;
        CloseMenu();
        if (gameTime != null) gameTime.SetPaused(false);
    }

    private void OnDestroy()
    {
        if (pauseAction == null) return;
        pauseAction.performed -= OnPausePerformed;
        pauseAction.Dispose();
    }
}
