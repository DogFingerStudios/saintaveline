// AI: Manage active and suspended NPC states and resume only the active frame after startup.
#nullable enable

using System.Collections.Generic;

public class NPCStateMachine
{
    private NPCState? _currentState;
    public NPCState? CurrentState => _currentState;

    public Stack<NPCState> StateStack = new();

    private bool _resumePending;

    internal void Restore(List<NPCState> states, bool ready)
    {
        Clear();
        for (int i = 0; i < states.Count - 1; i++)
        {
            StateStack.Push(states[i]);
        }
        _currentState = states[^1];
        _resumePending = true;
        if (ready)
        {
            Resume();
        }
    }

    internal void Resume()
    {
        if (_resumePending)
        {
            _resumePending = false;
            _currentState!.Resume();
        }
    }

    public void SetState(NPCState newState)
    {
        _resumePending = false;
        _currentState?.Exit();
        _currentState = newState;
        _currentState!.Enter();
    }

    public void Clear()
    {
        _resumePending = false;
        _currentState?.Exit();
        _currentState = null;
        StateStack.Clear();
    }

    public void Update()
    {
        if (_resumePending || _currentState == null)
        {
            return;
        }
        NPCStateReturnValue? retval = _currentState!.Update();
        if (retval != null)
        {
            switch (retval!.Action)
            {
                default:
                break;

                case NPCStateReturnValue.ActionType.ChangeState:
                    SetState(retval.NextState!);
                break;

                case NPCStateReturnValue.ActionType.PopState:
                {
                    if (StateStack.Count > 0)
                    {
                        // AI: Suspended objectives already ran Enter. Keep their deadlines and avoid repeating warnings.
                        _currentState.Exit();
                        _currentState = StateStack.Pop();
                        _currentState.Resume();
                    }
                    else
                    {
                        _currentState = null;
                    }
                }
                break;
            }
        }
    }
}
