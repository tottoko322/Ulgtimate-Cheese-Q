using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;

public class KeyConfig : MonoBehaviour
{
    [SerializeField] private InputActionReference _actionRef;
    [SerializeField] private InputActionAsset _inputAsset;
    [SerializeField] private string _actionName;
    [SerializeField] private string _scheme = "Keyboard";
    [SerializeField] private TMP_Text _pathText;
    [SerializeField] private GameObject _mask;
    private InputAction _action;
    private InputActionRebindingExtensions.RebindingOperation _rebindOperation;
    private bool wasEnabled;
    private static KeyConfig activeRebind;
    private static int lastRebindFrame = -1;
    public static bool ConsumesMenuInput => activeRebind != null || lastRebindFrame == Time.frameCount;
    private const string SaveKey = "KeyConfig";

    private void Awake()
    {
        _action = _actionRef != null ? _actionRef.action : _inputAsset?.FindAction(_actionName);
        //RefreshDisplay();
        LoadKeyConfig();
    }

    private void Start()
    {
        RefreshDisplay();
    }

    public void SaveKeyConfig()
    {
        string json = _inputAsset.SaveBindingOverridesAsJson();

        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save();

        Debug.Log("キー設定を保存しました");
    }

    public void LoadKeyConfig()
    {
        string json = PlayerPrefs.GetString(SaveKey, "");

        if (!string.IsNullOrEmpty(json))
        {
            _inputAsset.LoadBindingOverridesFromJson(json);
        }
    }

    public void StartRebinding()
    {
        if (_action == null) return;
        activeRebind?.CancelRebinding();
        int bindingIndex = _action.GetBindingIndex(InputBinding.MaskByGroup(_scheme));
        if (bindingIndex < 0)
        {
            for (int i = 0; i < _action.bindings.Count; i++)
            {
                if (!_action.bindings[i].isComposite && _action.bindings[i].path.StartsWith("<Keyboard>"))
                {
                    bindingIndex = i;
                    break;
                }
            }
        }
        if (bindingIndex < 0) return;
        wasEnabled = _action.enabled;
        _action.Disable();
        activeRebind = this;
        if (_mask != null) _mask.SetActive(true);
        _rebindOperation = _action.PerformInteractiveRebinding(bindingIndex)
            .WithControlsHavingToMatchPath("<Keyboard>")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnComplete(_ => FinishRebinding())
            .OnCancel(_ => FinishRebinding());
        _rebindOperation.Start();
    }

    public void CancelRebinding() { _rebindOperation?.Cancel(); }

    private void FinishRebinding()
    {
        _rebindOperation?.Dispose();
        _rebindOperation = null;
        if (activeRebind == this) activeRebind = null;
        lastRebindFrame = Time.frameCount;
        if (wasEnabled && !GameTimeController.IsPaused) _action.Enable();
        if (_mask != null) _mask.SetActive(false);
        RefreshDisplay();
    }

    public void ResetOverrides()
    {
        _action?.RemoveAllBindingOverrides();
        RefreshDisplay();
    }

    public void RefreshDisplay()
    {
        if (_action != null && _pathText != null) _pathText.text = _action.GetBindingDisplayString();
    }

    private void OnDisable() { CancelRebinding(); }
    private void OnDestroy()
    {
        CancelRebinding();
        _rebindOperation?.Dispose();
    }
}
