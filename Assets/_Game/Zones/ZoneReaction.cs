// AI: Bind a location's confirmed visits and first discovery to scene encounters and observations.
using UnityEngine;
using UnityEngine.Events;

public sealed class ZoneReaction : MonoBehaviour
{
    [SerializeField] private ZoneManager _manager;
    [SerializeField] private ZoneData _location;
    [SerializeField] private UnityEvent _onEnter = new();
    [SerializeField] private UnityEvent _onExit = new();
    [SerializeField] private UnityEvent _onFirstDiscovery = new();

    public UnityEvent OnEnter => _onEnter;
    public UnityEvent OnExit => _onExit;
    public UnityEvent OnFirstDiscovery => _onFirstDiscovery;

    internal void OnEnable()
    {
        if (!_manager || !_location)
        {
            Debug.LogWarning("Assign a manager and location to the zone reaction.", this);
            return;
        }
        _manager.LocationEntered += Enter;
        _manager.LocationExited += Exit;
        _manager.LocationDiscovered += Discover;
    }

    internal void OnDisable()
    {
        if (_manager)
        {
            _manager.LocationEntered -= Enter;
            _manager.LocationExited -= Exit;
            _manager.LocationDiscovered -= Discover;
        }
    }

    private void Enter(ZoneData location)
    {
        if (location == _location)
        {
            _onEnter.Invoke();
        }
    }

    private void Exit(ZoneData location)
    {
        if (location == _location)
        {
            _onExit.Invoke();
        }
    }

    private void Discover(ZoneData location)
    {
        if (location == _location)
        {
            _onFirstDiscovery.Invoke();
        }
    }

    public void Observe(string line)
    {
        if (BottomTypewriter.Instance && !string.IsNullOrWhiteSpace(line))
        {
            BottomTypewriter.Instance.Enqueue(line);
        }
    }
}
