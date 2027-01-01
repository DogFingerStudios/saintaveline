// AI: Run the player mission and publish task state for the HUD and world map.
#nullable enable
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class MissionManager : MonoBehaviour
{
    public static MissionManager Instance { get; private set; } = null!;

    [FormerlySerializedAs("InitialMission")]
    [SerializeField] private MissionSO _initialMission = null!;
    [FormerlySerializedAs("MissionOverlay")]
    [SerializeField] private MissionOverlayController _missionOverlay = null!;

    [FormerlySerializedAs("TaskTimerText")]
    [SerializeField] private TextMeshProUGUI _taskTimerText = null!;

    private int? _displayedSeconds;
    private Mission? _currentMission;
    private RunOnce _init = null!;

    public event Action<Mission> OnMissionStarted = null!;
    public event Action<Mission> OnMissionCompleted = null!;

    public void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (_initialMission == null)
        {
            throw new Exception("_initialMission not assigned.");
        }

        if (_taskTimerText != null)
        {
            _taskTimerText.enabled = false;
        }
        _init = new RunOnce()
        {
            PreCalls = 1,
            Func = () => Initialization()
        };
    }

    void Initialization()
    {
        var player = GameObject.FindWithTag("Player");
        var entity = player.GetComponent<CharacterEntity>();

        MissionConfig config = new()
        {
            Host = entity
        };

        _currentMission =
            MissionFactory.Instance.CreateMissionFromSO(_initialMission, config);

        if (_currentMission == null)
        {
            throw new Exception("_currentMission is null after creation in Initialization.");
        }

        _currentMission.OnMissionStarted += MissionStartedHandler;
        _currentMission.OnMissionCompleted += MissionCompleteHandler;

        _currentMission.OnTaskStarted += _missionOverlay.AddTask;
        _currentMission.OnTaskCompleted += _missionOverlay.CompleteTask;

        _missionOverlay.SetCountdown(_taskTimerText);
        OnMissionStarted += _missionOverlay.AddMission;
        OnMissionCompleted += _missionOverlay.EndMission;
        _currentMission.StartMission();
    }

    void Update()
    {
        _init.Run();
        if (_currentMission != null)
        {
            _currentMission.ManualUpdate();
            _missionOverlay.ResolveTaskResults();
        }
        UpdateCountdown(CountdownSeconds(_currentMission?.Tasks));
    }

    // AI: Select after all parallel updates so callback order cannot hide another deadline.
    internal static int? CountdownSeconds(List<Task>? tasks)
    {
        if (tasks == null)
        {
            return null;
        }

        float nearest = float.PositiveInfinity;
        foreach (var task in tasks)
        {
            if (task.State == TaskState.InProgress)
            {
                nearest = Math.Min(nearest, task.RemainingSeconds);
            }
        }

        return float.IsPositiveInfinity(nearest) ? null : (int)Math.Ceiling(Math.Max(0f, nearest));
    }

    private void UpdateCountdown(int? seconds)
    {
        if (_taskTimerText == null || _displayedSeconds == seconds)
        {
            return;
        }

        _displayedSeconds = seconds;
        _taskTimerText.enabled = seconds.HasValue;
        if (seconds.HasValue)
        {
            _taskTimerText.SetText(TimeSpan.FromSeconds(seconds.Value).ToString(@"mm\:ss"));
        }
    }

    void MissionStartedHandler(Mission mission)
    {
        this.OnMissionStarted?.Invoke(mission);
    }

    void MissionCompleteHandler(Mission mission)
    {
        if (_currentMission == null)
        {
            throw new Exception("_currentMission is null in MissionCompleteHandler.");
        }

        UpdateCountdown(null);
        this.OnMissionCompleted?.Invoke(mission);
        Detach(mission);
    }

    private void Detach(Mission mission)
    {
        mission.OnMissionStarted -= MissionStartedHandler;
        mission.OnMissionCompleted -= MissionCompleteHandler;
        mission.OnTaskStarted -= _missionOverlay.AddTask;
        mission.OnTaskCompleted -= _missionOverlay.CompleteTask;
        OnMissionStarted -= _missionOverlay.AddMission;
        OnMissionCompleted -= _missionOverlay.EndMission;
        _currentMission = null;
    }

    private void OnDestroy()
    {
        if (Instance != this)
        {
            return;
        }
        if (_currentMission != null)
        {
            Detach(_currentMission);
        }
        Instance = null!;
    }
}
