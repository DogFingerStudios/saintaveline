// AI: Exercise the tracker with the production task prefab and concurrent mission factory.
#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class MissionTrackerTests
{
    private GameObject _canvas;
    private MissionOverlayController _tracker;
    private MissionSO _data;
    private Mission _mission;

    [SetUp]
    public void SetUp()
    {
        _canvas = new GameObject("HUD", typeof(RectTransform), typeof(Canvas));
        _canvas.SetActive(false);
        _canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        _tracker = _canvas.AddComponent<MissionOverlayController>();
        var panel = new GameObject("Tracker", typeof(RectTransform), typeof(VerticalLayoutGroup));
        panel.transform.SetParent(_canvas.transform, false);
        panel.GetComponent<VerticalLayoutGroup>().childForceExpandHeight = false;
        _tracker.MissionOverlayPanel = panel;
        _tracker.TaskListParent = (RectTransform)panel.transform;
        _tracker.MissionTitle = Label("Title");
        _tracker.MissionDescription = Label("Description");
        _tracker.TaskItemPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Game/Missions/UI/MissionOverlay/TaskPrefab.prefab").GetComponent<TextMeshProUGUI>();
        _canvas.SetActive(true);

        _data = ScriptableObject.CreateInstance<MissionSO>();
        _data.Name = "Welcome Home";
        _data.ShortDescription = " ";
        _data.ConcurrentTasks = true;
        _data.Tasks = new List<TaskSO>
        {
            ScriptableObject.CreateInstance<TimedArriveAtTaskSO>(),
            ScriptableObject.CreateInstance<ArriveAtTaskSO>()
        };
        _data.Tasks[0].Name = "Get home";
        _data.Tasks[1].Name = "Find the key";
        _mission = MissionFactory.Instance.CreateMissionFromSO(_data, default);
        _tracker.AddMission(_mission);
        foreach (var task in _mission.Tasks)
        {
            task.State = TaskState.InProgress;
            _tracker.AddTask(task);
        }
    }

    private TextMeshProUGUI Label(string name)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(_tracker.TaskListParent, false);
        return label.GetComponent<TextMeshProUGUI>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(_canvas);
        foreach (var task in _data.Tasks)
        {
            Object.Destroy(task);
        }
        Object.Destroy(_data);
        foreach (var task in _mission.Tasks)
        {
            Object.Destroy(task.TypedData<TaskSO>());
        }
        Object.Destroy(_mission.Data);
    }

    [UnityTest]
    public IEnumerator CompletedRowRetiresWithoutHidingParallelCountdown()
    {
        Assert.AreEqual("Welcome Home", _tracker.MissionTitle.text);
        Assert.IsFalse(_tracker.MissionDescription.gameObject.activeSelf);
        var rows = _canvas.GetComponentsInChildren<TaskLabelController>();
        Assert.AreEqual(2, rows.Length);
        var highlight = rows[0].transform.Find("Highlight").gameObject;
        Assert.IsTrue(highlight.activeSelf);
        var other = _mission.Tasks[1];
        other.State = TaskState.Completed;
        _tracker.CompleteTask(other);
        Assert.AreEqual(60, MissionManager.CountdownSeconds(_mission.Tasks));
        Assert.AreEqual(HudPanelStyle.Mint, rows[1].GetComponent<TextMeshProUGUI>().color);
        yield return new WaitForSeconds(3.5f);
        Assert.IsFalse(highlight.activeSelf);
        Assert.AreEqual(1, _canvas.GetComponentsInChildren<TaskLabelController>().Length);
        Assert.AreEqual(60, MissionManager.CountdownSeconds(_mission.Tasks));
        _tracker.AddTask(other);
        Assert.AreEqual(2, _canvas.GetComponentsInChildren<TaskLabelController>().Length);
    }

    [Test]
    public void FailureCancelsSiblingsAndResetClearsPendingResult()
    {
        var failed = _mission.Tasks[1];
        failed.State = TaskState.Failed;
        _tracker.CompleteTask(failed);
        _tracker.EndMission(Result(false));
        var rows = _canvas.GetComponentsInChildren<TaskLabelController>();
        Assert.AreEqual(1, rows.Length);
        Assert.IsNotNull(rows[0].transform.Find("Result/Cross"));
        _data.ShortDescription = "Return before curfew.";
        _tracker.AddMission(new Mission(_data, default));
        Assert.IsTrue(_tracker.MissionDescription.gameObject.activeSelf);
        Assert.IsEmpty(_canvas.GetComponentsInChildren<TaskLabelController>());
    }

    private sealed class FinalTask : Task
    {
        public FinalTask(TaskSO data) : base(data)
        {
        }

        public void Finish(bool success)
        {
            Complete(success);
        }
    }

    private Mission Result(bool success)
    {
        _data.ConcurrentTasks = false;
        var data = _data.Tasks[0];
        data.StartMessage = data.SuccessMessage = data.FailureMessage = string.Empty;
        var final = new FinalTask(data);
        var mission = new Mission(_data, default);
        mission.Tasks.Add(final);
        mission.StartMission();
        final.Finish(success);
        return mission;
    }

    [UnityTest]
    public IEnumerator StartLeavesRoomForTimerAndOmitsBlankMessage()
    {
        var panel = (RectTransform)_canvas.transform.Find("Mission announcement");
        _data.StartMessage = "   ";
        _tracker.AddMission(new Mission(_data, default));
        var timer = Label("Timer");
        _tracker.SetCountdown(timer);
        yield return null;
        Assert.AreEqual("MISSION STARTED", panel.Find("Status").GetComponent<TextMeshProUGUI>().text);
        Assert.AreEqual(_data.Name, panel.Find("Title").GetComponent<TextMeshProUGUI>().text);
        Assert.IsFalse(panel.Find("Message").gameObject.activeSelf);
        float timedY = panel.anchoredPosition.y;
        timer.enabled = false;
        yield return null;
        Assert.Greater(panel.anchoredPosition.y, timedY);
    }

    [TestCase(true, "MISSION COMPLETE", "Home safe")]
    [TestCase(false, "MISSION FAILED", "Curfew began")]
    public void ResultReplacesStart(bool success, string status, string message)
    {
        _data.SuccessMessage = "Home safe";
        _data.FailureMessage = "Curfew began";
        _tracker.EndMission(Result(success));
        var panel = _canvas.transform.Find("Mission announcement");
        Assert.AreEqual(status, panel.Find("Status").GetComponent<TextMeshProUGUI>().text);
        Assert.AreEqual(message, panel.Find("Message").GetComponent<TextMeshProUGUI>().text);
        Assert.IsTrue(panel.Find("Message").gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator TrackerFadesBeforeResultExpires()
    {
        var task = _mission.Tasks[0];
        task.State = TaskState.Completed;
        _tracker.CompleteTask(task);
        _tracker.EndMission(Result(true));
        Assert.IsTrue(_tracker.MissionOverlayPanel.activeSelf);
        yield return new WaitForSeconds(1.5f);
        Assert.IsFalse(_tracker.MissionOverlayPanel.activeSelf);
        var panel = _canvas.transform.Find("Mission announcement");
        Assert.IsTrue(panel.gameObject.activeSelf);
        yield return new WaitForSeconds(4.3f);
        Assert.IsFalse(panel.gameObject.activeSelf);
    }
}
#endif
