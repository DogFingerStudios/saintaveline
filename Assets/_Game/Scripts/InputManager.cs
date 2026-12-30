// AI: Dispatch gameplay controls and optional menu shortcuts for the active input state.
using System;
using System.Collections.Generic;
using UnityEngine;

public enum InputState
{
    Gameplay,
    InventoryDlg,
    CodexDlg,
    MapLabeling,
    BoatDriving,
    PauseMenu,
    InteractionMenu,
    Conversation,
    Loading
}

[DefaultExecutionOrder(-1)]
public class InputManager : MonoBehaviour
{
    [SerializeField, Tooltip("Only dispatch gameplay controls in scenes without menu services.")]
    private bool _gameplayOnly;

    public static InputManager Instance { get; private set; }
    private InputState _playState = InputState.Gameplay;
    private InputState _currentState = InputState.Gameplay;
    public InputState CurrentState => SceneLoader.IsLoading ? InputState.Loading : _currentState;

    private readonly Dictionary<InputState, Action> _inputHandlers = new();
    private Action _currentHandler;

    private void Awake()
    {
        if (Instance != null)
        {
            throw new Exception("InputManager: Multiple instances detected. InputManager is a singleton and there should only be one instance in the scene.");
        }

        Instance = this;
    }

    public void RegisterInputHandler(InputState state, Action handler)
    {
        _inputHandlers[state] = handler;
    }

    public void SetInputState(InputState newState)
    {
        _currentState = newState;
        // AI: Bind the requested handler while the loading screen temporarily masks the state.
        _inputHandlers.TryGetValue(newState, out _currentHandler);
    }

    private void Start()
    {
        SetInputState(InputState.Gameplay);
    }

    private int _gameplayResumedFrame = -1;
    private bool _waitForMouseRelease;

    public bool GameplayResumedThisFrame => Time.frameCount == _gameplayResumedFrame;

    // AI: Only a fresh press in gameplay can start an attack.
    public bool CanAttack => (!_gameplayOnly || Cursor.lockState == CursorLockMode.Locked) &&
        CurrentState == InputState.Gameplay && !GameplayResumedThisFrame && !_waitForMouseRelease;

    public void SetPlayState(InputState state)
    {
        _playState = state;
        SetInputState(state);
    }

    public void ReturnToGameplay()
    {
        _gameplayResumedFrame = Time.frameCount;
        _waitForMouseRelease = Input.GetMouseButton(0);
        SetInputState(_playState);
    }

    private void Update()
    {
        if (SceneLoader.IsLoading)
        {
            _waitForMouseRelease = Input.GetMouseButton(0);
            return;
        }

        if (!Input.GetMouseButton(0))
        {
            _waitForMouseRelease = false;
        }

        if (_gameplayOnly)
        {
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                _currentHandler?.Invoke();
            }
            else
            {
                _waitForMouseRelease = Input.GetMouseButton(0);
            }
            return;
        }

        // AI: Dispatch the modal first so the opening M press cannot also dismiss it.
        if (CurrentState == InputState.CodexDlg)
        {
            _currentHandler?.Invoke();
            return;
        }

        if (Input.GetKeyDown(KeyCode.I)
            && CurrentState == InputState.Gameplay)
        {
            if (InventoryUI.Instance.IsActive)
            {
                throw new Exception("InputManager: Inventory UI is already active when trying to open it.");
            }

            var playerEntity = this.GetComponentInParent<CharacterEntity>();
            if (playerEntity == null)
            {
                throw new System.Exception("PlayerInteractor: CharacterEntity script not found on Player object.");
            }

            InventoryUI.Instance.ShowInventory(playerEntity);
        }
        else if (Input.GetKeyDown(KeyCode.M))
        {
            if (CurrentState == InputState.Gameplay)
            {
                if (CodexOverlayController.Instance.IsActive)
                {
                    throw new Exception("InputManager: Codex Overlay is already active when trying to open it.");
                }

                var playerEntity = this.GetComponentInParent<CharacterEntity>();
                if (playerEntity == null)
                {
                    throw new System.Exception("PlayerInteractor: CharacterEntity script not found on Player object.");
                }

                this.SetInputState(InputState.CodexDlg);
                CodexOverlayController.Instance.OpenCodexOverlay(playerEntity);
                return;
            }
        }
        else if (Input.GetKeyDown(KeyCode.Comma)
            && CurrentState == InputState.Gameplay)
        {
            MapLabeler.Instance.Init();
            this.SetInputState(InputState.MapLabeling);
        }
        else if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (CurrentState == _playState)
            {
                PauseMenuController.Instance.PauseGame();
                this.SetInputState(InputState.PauseMenu);
            }
            else if (CurrentState == InputState.PauseMenu)
            {
                PauseMenuController.Instance.Back();
            }
        }

        _currentHandler?.Invoke();
    }
}
