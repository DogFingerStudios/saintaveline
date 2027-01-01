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

    [Test]
    public void DuplicateResultsAreIgnoredAndDistinctTasksKeepTheirOrder()
    {
        var results = new TaskResults();
        var first = _mission.Tasks[0];
        var second = _mission.Tasks[1];
        Assert.IsTrue(results.Record(first));
        Assert.IsFalse(results.Record(first));
        Assert.IsTrue(results.Record(second));
        Assert.IsNull(results.Next());
        results.Resolve();
        Assert.AreSame(first, results.Next());
        Assert.AreSame(second, results.Next());
        Assert.IsNull(results.Next());
        results.Clear();
        Assert.IsTrue(results.Record(first));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void FinalTaskSuppliesMissingMissionExplanation(bool success)
    {
        _data.SuccessMessage = " ";
        _data.FailureMessage = null;
        var task = _mission.Tasks[1];
        task.TypedData<TaskSO>().SuccessMessage = "Door unlocked";
        task.TypedData<TaskSO>().FailureMessage = "Key lost";
        task.State = success ? TaskState.Completed : TaskState.Failed;
        _tracker.CompleteTask(task);
        _tracker.EndMission(Result(success));
        _tracker.ResolveTaskResults();
        var message = _canvas.transform.Find("Mission announcement/Message").GetComponent<TextMeshProUGUI>();
        Assert.AreEqual(success ? "Door unlocked" : "Key lost", message.text);
        Assert.IsFalse(_canvas.transform.Find("Task result").gameObject.activeSelf);
    }

    [Test]
    public void DialogueDefersAndSuspendsTheStrip()
    {
        var results = new TaskResults();
        var task = _mission.Tasks[0];
        task.State = TaskState.Completed;
        task.TypedData<TaskSO>().SuccessMessage = "You made it.";
        results.Record(task);
        results.Resolve();
        var canvas = new GameObject("Strip test", typeof(RectTransform));
        canvas.transform.SetParent(_canvas.transform, false);
        var rect = (RectTransform)canvas.transform;
        rect.sizeDelta = new Vector2(1920, 1080);
        using var strip = new TaskResultStrip(rect, new NoticeTiming { SlideDistance = 0 });
        var panel = (RectTransform)rect.Find("Task result");
        strip.Tick(results, true, null);
        Assert.IsFalse(panel.gameObject.activeSelf);
        strip.Tick(results, false, null);
        Assert.IsTrue(panel.gameObject.activeSelf);
        Assert.AreEqual(task.Name, panel.Find("Task name").GetComponent<TextMeshProUGUI>().text);
        Assert.AreEqual("You made it.", panel.Find("Message").GetComponent<TextMeshProUGUI>().text);
        var baseline = panel.anchoredPosition;
        var hint = new GameObject("Vehicle prompt", typeof(RectTransform)).GetComponent<RectTransform>();
        hint.SetParent(rect, false);
        hint.anchorMin = hint.anchorMax = hint.pivot = panel.pivot;
        hint.anchoredPosition = baseline;
        hint.sizeDelta = new Vector2(320, 80);
        strip.Tick(results, false, hint);
        Assert.Greater(panel.anchoredPosition.y, baseline.y + hint.rect.height);
        strip.Tick(results, false, null);
        Assert.AreEqual(baseline, panel.anchoredPosition);
        strip.Tick(results, true, null);
        Assert.IsFalse(panel.gameObject.activeSelf);
        strip.Tick(results, false, null);
        Assert.IsTrue(panel.gameObject.activeSelf);
    }

    [UnityTest]
    public IEnumerator InstructionsRetireWhileTheNextObjectiveRemainsVisible()
    {
        _tracker.AddMission(_mission);
        var task = _mission.Tasks[0];
        task.TypedData<TaskSO>().StartMessage = "Take the side road.";
        _tracker.AddTask(task);
        var instruction = _tracker.TaskListParent.Find("Instruction");
        Assert.AreEqual("Take the side road.", instruction.GetComponent<TextMeshProUGUI>().text);
        task.State = TaskState.Completed;
        _tracker.CompleteTask(task);
        _tracker.AddTask(_mission.Tasks[1]);
        Assert.IsFalse(instruction.gameObject.activeSelf);
        _tracker.ResolveTaskResults();
        yield return null;
        var panel = _canvas.transform.Find("Task result");
        Assert.IsTrue(panel.gameObject.activeSelf);
        Assert.IsFalse(panel.Find("Message").gameObject.activeSelf);
        Assert.AreEqual(2, _canvas.GetComponentsInChildren<TaskLabelController>().Length);
    }

    [UnityTest]
    public IEnumerator LongMessagesUseFourLinesAndResetClearsBothViews()
    {
        _data.StartMessage = "One\nTwo\nThree\nFour\nFive\nSix";
        _tracker.AddMission(new Mission(_data, default));
        var task = _mission.Tasks[0];
        task.TypedData<TaskSO>().SuccessMessage = _data.StartMessage;
        _tracker.AddTask(task);
        task.State = TaskState.Completed;
        _tracker.CompleteTask(task);
        _tracker.ResolveTaskResults();
        yield return null;
        var mission = _canvas.transform.Find("Mission announcement");
        var strip = _canvas.transform.Find("Task result");
        foreach (var view in new[] { mission, strip })
        {
            var body = view.Find("Message").GetComponent<TextMeshProUGUI>();
            body.ForceMeshUpdate();
            Assert.AreEqual(4, body.textInfo.lineCount);
            Assert.AreEqual("Five\nSix", view.Find("Next page").GetComponent<TextMeshProUGUI>().text);
        }
        var title = (RectTransform)mission.Find("Title");
        var position = title.anchoredPosition;
        yield return new WaitForSeconds(5.65f);
        Assert.AreEqual("Five\nSix", mission.Find("Message").GetComponent<TextMeshProUGUI>().text);
        Assert.AreEqual(position, title.anchoredPosition);
        _tracker.ResetSession();
        yield return null;
        Assert.IsFalse(mission.gameObject.activeSelf);
        Assert.IsFalse(strip.gameObject.activeSelf);
        Assert.IsFalse(_tracker.MissionOverlayPanel.activeSelf);
    }
}
#endif
