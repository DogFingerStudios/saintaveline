// AI: Build interaction menus and handle selection, dismissal and Editor diagnostics.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[System.Serializable]
public struct InteractionData
{
    public string key;
    public string description;

    // AI: A missing predicate means this action is always available.
    public Func<bool> IsAvailable;

    public InteractionData(string key, string description, Func<bool> isAvailable = null)
    {
        this.key = key;
        this.description = description;
        this.IsAvailable = isAvailable;
    }
}

public class InteractionManager : MonoBehaviour
{
    [SerializeField] private GameObject _buttonPrefab;
    [SerializeField] private GameObject _buttonPanel;
    [FormerlySerializedAs("crossHair"), SerializeField] private GameObject _crossHair;
    [FormerlySerializedAs("helpText"), SerializeField] private GameObject _helpText;

    public static InteractionManager Instance { get; private set; }
    public event Action OnLateInteractionAction;
    public event Action OnMenuClosed;
    public ItemAction.Flags ActionFlags { get; set; }

    private InteractionCallout _callout;
    private ChoicePanel _choices;
    private GameEntity _target;
    private readonly List<InteractionData> _actions = new();
    private Action<string> _dispatch;
    private GameObject _childDialog;
    private bool _childOpen;
    private bool _crossHairWasActive;
    private bool _helpWasActive;

#if UNITY_EDITOR
    internal NPCMentalOverlay MentalOverlay { get; } = new();

    private void OnGUI() => MentalOverlay.Draw();
#endif

    private void Awake()
    {
        Instance = this;
        _callout = new InteractionCallout((RectTransform)_buttonPanel.transform);
        _choices = new ChoicePanel(_buttonPanel, _buttonPrefab, _callout.Available, 490f, afterLayout: _callout.Place);
        InputManager.Instance.RegisterInputHandler(InputState.InteractionMenu, ProcessInput);
    }

    public void OpenMenu(GameEntity target, string title, List<InteractionData> actions, Action<string> dispatch)
    {
        if (_dispatch != null || _childOpen || actions.Count == 0 || !target)
        {
            return;
        }

        // AI: Freeze the projected point on open so a moving target cannot move buttons under the pointer.
        _callout.SetPoint(PlayerInteractor.Instance?.PointFor(target));
        _target = target;
        _actions.AddRange(actions);
        _dispatch = dispatch;
        _crossHairWasActive = _crossHair.activeSelf;
        _helpWasActive = _helpText.activeSelf;
        InputManager.Instance.SetInputState(InputState.InteractionMenu);
        _crossHair.SetActive(false);
        _helpText.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
        _choices.Show(title, _actions.Count, i => _actions[i].description, Available, Execute);
    }

    private bool TargetValid => _target && _target.isActiveAndEnabled && _target.IsAlive;

    private bool Available(int index) => TargetValid && index < _actions.Count &&
        (_actions[index].IsAvailable?.Invoke() ?? true);

    private void Execute(int index)
    {
        if (InputManager.Instance.CurrentState != InputState.InteractionMenu || !Available(index))
        {
            return;
        }

        try
        {
            _dispatch(_actions[index].key);
        }
        finally
        {
            CloseMenu();
        }
    }

    // AI: Keep gameplay suspended while a command uses its own modal, such as the destination picker.
    public void OpenChildDialog(GameObject dialog)
    {
        _childDialog = dialog;
        _childOpen = true;
        Cursor.visible = true;
    }

    public void CloseChildDialog()
    {
        if (!_childOpen)
        {
            return;
        }

        _childOpen = false;
        Destroy(_childDialog);
        _childDialog = null;
        RestoreGameplay();
    }

    private void RestoreGameplay()
    {
        _target = null;
        if (InputManager.Instance.CurrentState != InputState.InteractionMenu)
        {
            return;
        }

        if (!ActionFlags.HasFlag(ItemAction.Flags.SkipCrossHairReset))
        {
            _crossHair.SetActive(_crossHairWasActive);
        }
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        InputManager.Instance.ReturnToGameplay();
    }

    private void CloseMenu()
    {
        _choices.Hide();
        _dispatch = null;
        _actions.Clear();
        _helpText.SetActive(_helpWasActive);
        var closed = OnMenuClosed;
        var late = OnLateInteractionAction;
        OnMenuClosed = null;
        OnLateInteractionAction = null;
        try
        {
            closed?.Invoke();
            if (!_childOpen && !ActionFlags.HasFlag(ItemAction.Flags.SkipStateChange))
            {
                RestoreGameplay();
            }
        }
        finally
        {
            ActionFlags = ItemAction.Flags.None;
            if (!_childOpen)
            {
                _target = null;
            }
        }

        late?.Invoke();
    }

    private void ProcessInput()
    {
        bool cancel = !TargetValid || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Q);
        if (_childOpen)
        {
            if (cancel || !_childDialog)
            {
                CloseChildDialog();
            }
            return;
        }

        if (cancel)
        {
            CloseMenu();
            return;
        }

        _choices.ProcessInput();
    }
}
