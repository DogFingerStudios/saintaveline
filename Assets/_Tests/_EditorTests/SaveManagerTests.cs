// AI: SaveManagerTests exercises save dialog routing and persistence in isolated directories without touching player data.
using System;
using System.IO;
using NUnit.Framework;
using SaintAveline.Persistence;
using UnityEngine.UIElements;

public sealed class SaveManagerTests
{
    [Serializable]
    public sealed class State
    {
        public int Value;
    }

    private sealed class Counter : JsonPersistent<State>
    {
        public override string PersistenceId { get; }
        public int Value { get; set; }
        public int Maximum { get; set; } = 100;

        public Counter(string id, int value)
        {
            PersistenceId = id;
            Value = value;
        }

        protected override State Capture() => new State { Value = Value };

        protected override void Validate(State state)
        {
            if (state.Value > Maximum)
            {
                throw new InvalidDataException(PersistenceId);
            }
        }

        protected override void Restore(State state) => Value = state.Value;
    }

    private readonly SaveMetadata _metadata = new("Session", "Game");
    private string _directory;
    private SaveManager _manager;
    private Counter _first;

    [SetUp]
    public void SetUp()
    {
        _directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        _manager = new SaveManager(new SaveFileStorage(_directory));
        _first = new Counter("a", 12);
        _manager.Register(_first);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, true);
        }
    }

    [Test]
    public void SaveWithoutSessionOffersOnlyBackAndNeverOpensLoad()
    {
        var screen = new VisualElement();
        bool closed = false;
        var dialog = new SaveGameDialog(screen, null, null, () => closed = true,
            _ => Assert.Fail("Unexpected load."), SaveGameDialog.Mode.Save);
        Assert.AreEqual("Save Game", screen.Q<Label>(className: "save-title").text);
        Assert.IsNull(screen.Q<Button>(className: "save-primary"));
        Assert.AreEqual("Back", screen.Q<Button>().text);
        dialog.Back();
        Assert.IsTrue(closed);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ExplicitDialogModeControlsNewSaveAndPrimaryAction(bool saving)
    {
        var storage = new SaveFileStorage(_directory);
        var session = new GameSession(storage, "Game", () => 0);
        var screen = new VisualElement();
        var mode = saving ? SaveGameDialog.Mode.Save : SaveGameDialog.Mode.Load;
        new SaveGameDialog(screen, null, storage, () => { }, _ => Assert.Fail("Unexpected load."), mode, session);
        Assert.AreEqual(saving ? "Save Game" : "Load Game", screen.Q<Label>(className: "save-title").text);
        Assert.AreEqual(saving ? "Save" : "Load", screen.Q<Button>(className: "save-primary").text);
        Assert.AreEqual(saving, screen.Q<Button>(className: "save-row") != null);
    }

    [Test]
    public void NewSessionRestoresByIdInAnyRegistrationOrder()
    {
        _manager.Register(new Counter("b", 42));
        Guid slot = _manager.Save(_metadata);
        var session = new SaveManager(new SaveFileStorage(_directory));
        var second = new Counter("b", 0);
        var first = new Counter("a", 0);
        session.Register(second);
        session.Register(first);
        session.Load(slot);
        Assert.AreEqual(12, first.Value);
        Assert.AreEqual(42, second.Value);
    }

    [Test]
    public void RejectsInvalidIdsAndStaleUnregistration()
    {
        var duplicate = new Counter("a", 8);
        Assert.Throws<ArgumentException>(() => _manager.Register(duplicate));
        Assert.Throws<ArgumentException>(() => _manager.Register(new Counter(" ", 8)));
        Assert.IsFalse(_manager.Unregister(duplicate));
        Assert.IsTrue(_manager.Unregister(_first));
        Assert.Throws<InvalidOperationException>(() => _manager.Save(_metadata));
    }

    [Test]
    public void MissingOrInvalidSecondSectionLeavesFirstUntouched()
    {
        Guid slot = _manager.Save(_metadata);
        var second = new Counter("b", 42);
        _manager.Register(second);
        Assert.Throws<InvalidDataException>(() => _manager.Load(slot));
        slot = _manager.Save(_metadata);
        _first.Value = 99;
        second.Maximum = 10;
        Assert.Throws<InvalidDataException>(() => _manager.Load(slot));
        Assert.AreEqual(99, _first.Value);
    }

    [Test]
    public void OverwritesRotateOneBackupAndFailedCaptureKeepsBoth()
    {
        Guid slot = _manager.Save(_metadata);
        _first.Value = 20;
        _manager.Save(slot, _metadata);
        _first.Value = 30;
        _manager.Save(slot, _metadata);
        _first.Value = 101;
        Assert.Throws<InvalidDataException>(() => _manager.Save(slot, _metadata));
        _manager.Load(slot, backup: true);
        Assert.AreEqual(20, _first.Value);
        _manager.Load(slot);
        Assert.AreEqual(30, _first.Value);
        Assert.AreEqual(2, Directory.GetFiles(_directory).Length);
    }

    [Test]
    public void CorruptPrimaryCannotReplaceBackup()
    {
        Guid slot = _manager.Save(_metadata);
        _first.Value = 13;
        _manager.Save(slot, _metadata);
        File.WriteAllText(Path.Combine(_directory, slot.ToString("N") + ".json"), "{");
        Assert.Throws<InvalidDataException>(() => _manager.Load(slot));
        Assert.Throws<InvalidDataException>(() => _manager.Save(slot, _metadata));
        _manager.Load(slot, backup: true);
        Assert.AreEqual(12, _first.Value);
    }

    [Test]
    public void FailedPublishCleansTemporaryFile()
    {
        Guid slot = Guid.NewGuid();
        Directory.CreateDirectory(Path.Combine(_directory, slot.ToString("N") + ".json"));
        Assert.Catch<IOException>(() => _manager.Save(slot, _metadata));
        Assert.IsEmpty(Directory.GetFiles(_directory));
    }

    [Test]
    public void SessionResumesElapsedTimeAcrossRestarts()
    {
        double now = 100;
        var storage = new SaveFileStorage(_directory);
        var session = new GameSession(storage, "Game", () => now);
        now += 65;
        Guid id = session.Save("  Pier / West  ");
        now += 500;
        var next = new GameSession(new SaveFileStorage(_directory), "Game", () => now);
        next.Manager.Load(id);
        now += 2;
        Assert.AreEqual(67, next.PlaytimeSeconds);
        var slot = storage.Discover().Latest;
        Assert.AreEqual(id, slot.Id);
        Assert.AreEqual("Pier / West", slot.Metadata.Name);
        Assert.AreEqual("Game", slot.Metadata.Scene);
        Assert.AreEqual(SaveKind.Manual, slot.Metadata.Kind);
        Assert.AreEqual(65, slot.Playtime.TotalSeconds);
        Assert.AreEqual(DateTimeKind.Utc, slot.SavedUtc.Kind);
    }

    [Test]
    public void EmptyCatalogDoesNotCreateFilesOrDirectories()
    {
        var catalog = new SaveFileStorage(_directory).Discover();
        Assert.IsNull(catalog.Latest);
        Assert.IsEmpty(catalog.Errors);
        Assert.IsFalse(Directory.Exists(_directory));
    }

    [Test]
    public void CatalogSortsByStoredTimeAndSkipsBackupsAndTemporaryFiles()
    {
        var storage = new SaveFileStorage(_directory);
        var session = new GameSession(storage, "Game", () => 0);
        Guid first = session.Save("First");
        Guid second = session.Save("Second", SaveKind.Autosave);
        var older = storage.Read(first);
        older.SavedUtcTicks = 1;
        storage.Write(first, older);
        File.WriteAllText(Path.Combine(_directory, "partial.json.tmp"), "{");
        var catalog = storage.Discover();
        Assert.AreEqual(2, catalog.Slots.Count);
        Assert.AreEqual(second, catalog.Latest.Id);
        Assert.AreEqual(SaveKind.Autosave, catalog.Latest.Metadata.Kind);
        Assert.IsEmpty(catalog.Errors);
    }

    [Test]
    public void CatalogIsolatesBrokenIncompatibleAndInvalidSessionFiles()
    {
        var storage = new SaveFileStorage(_directory);
        var session = new GameSession(storage, "Game", () => 0);
        Guid valid = session.Save("Valid");
        File.WriteAllText(Path.Combine(_directory, Guid.NewGuid().ToString("N") + ".json"), "{");
        Guid invalid = session.Save("Bad session");
        var data = storage.Read(invalid);
        data.Sections[0].Json = "{}";
        storage.Write(invalid, data);
        Guid incompatible = session.Save("Future");
        string path = Path.Combine(_directory, incompatible.ToString("N") + ".json");
        File.WriteAllText(path, "{\"Version\":999}");
        var catalog = storage.Discover();
        Assert.AreEqual(3, catalog.Errors.Count);
        Assert.AreEqual(1, catalog.Slots.Count);
        Assert.AreEqual(valid, catalog.Latest.Id);
    }

    [Test]
    public void InvalidMetadataCannotOverwriteExistingSlot()
    {
        Guid slot = _manager.Save(_metadata);
        Assert.Throws<InvalidDataException>(() => _manager.Save(slot, new SaveMetadata("  ", "Game")));
        Assert.AreEqual(1, Directory.GetFiles(_directory).Length);
        Assert.AreEqual(_metadata.Name, new SaveFileStorage(_directory).Read(slot).Metadata.Name);
    }

    [Test]
    public void ManualOverwriteKeepsIdentityAndBacksUpPreviousSession()
    {
        double now = 0;
        var storage = new SaveFileStorage(_directory);
        var session = new GameSession(storage, "Game", () => now);
        now = 30;
        Guid id = session.Save("  West pier  ");
        var target = storage.Discover().Latest;
        now = 95;
        Assert.AreEqual(id, session.Overwrite(target));

        var catalog = new SaveFileStorage(_directory).Discover();
        Assert.AreEqual(1, catalog.Slots.Count);
        Assert.AreEqual(id, catalog.Latest.Id);
        Assert.AreEqual("West pier", catalog.Latest.Metadata.Name);
        Assert.AreEqual(SaveKind.Manual, catalog.Latest.Metadata.Kind);
        Assert.AreEqual(95, catalog.Latest.Playtime.TotalSeconds);
        session.Manager.Load(id, backup: true);
        Assert.AreEqual(30, session.PlaytimeSeconds);
    }

    [Test]
    public void SameNameCreatesDistinctManualSlotsAndOnlySelectedSlotChanges()
    {
        double now = 0;
        var storage = new SaveFileStorage(_directory);
        var session = new GameSession(storage, "Game", () => now);
        Guid first = session.Save("Pier");
        var target = storage.Discover().Latest;
        now = 15;
        Guid second = session.Save("Pier");
        Assert.AreNotEqual(first, second);
        now = 40;
        session.Overwrite(target);
        var slots = storage.Discover().Slots;
        Assert.AreEqual(2, slots.Count);
        session.Manager.Load(first);
        Assert.AreEqual(40, session.PlaytimeSeconds);
        session.Manager.Load(second);
        Assert.AreEqual(15, session.PlaytimeSeconds);
    }

    [Test]
    public void FailedManualCapturePreservesPreviousSlotAndAllowsRetry()
    {
        double now = 0;
        var storage = new SaveFileStorage(_directory);
        var session = new GameSession(storage, "Game", () => now);
        Assert.Throws<InvalidDataException>(() => session.Save("   "));
        Assert.IsEmpty(storage.Discover().Slots);
        now = 10;
        session.Save("Pier");
        var target = storage.Discover().Latest;
        now = double.NaN;
        Assert.Throws<InvalidDataException>(() => session.Overwrite(target));
        Assert.AreEqual(10, storage.Discover().Latest.Playtime.TotalSeconds);
        now = 25;
        session.Overwrite(target);
        Assert.AreEqual(25, storage.Discover().Latest.Playtime.TotalSeconds);
    }

    [Test]
    public void RenamePreservesOrderGameplayAndPreviousRevision()
    {
        var storage = new SaveFileStorage(_directory);
        var session = new GameSession(storage, "Game", () => 0);
        Guid older = session.Save("Original", SaveKind.Quicksave);
        var data = storage.Read(older);
        data.SavedUtcTicks = 1;
        storage.Write(older, data);
        Guid latest = session.Save("Latest");
        string backup = Path.Combine(_directory, older.ToString("N") + ".json.bak");
        byte[] before = File.ReadAllBytes(backup);

        storage.Rename(older, "  West / Pier  ");

        var reopened = new SaveFileStorage(_directory);
        var renamed = reopened.Read(older);
        Assert.AreEqual("West / Pier", renamed.Metadata.Name);
        Assert.AreEqual(data.Metadata.Scene, renamed.Metadata.Scene);
        Assert.AreEqual(data.Metadata.Kind, renamed.Metadata.Kind);
        Assert.AreEqual(data.SavedUtcTicks, renamed.SavedUtcTicks);
        Assert.AreEqual(data.Sections[0].Json, renamed.Sections[0].Json);
        Assert.AreEqual(latest, reopened.Discover().Latest.Id);
        CollectionAssert.AreEqual(before, File.ReadAllBytes(backup));
    }

    [Test]
    public void InvalidRenameLeavesOriginalFileUnchanged()
    {
        var storage = new SaveFileStorage(_directory);
        Guid id = new GameSession(storage, "Game", () => 0).Save("Pier");
        string path = Path.Combine(_directory, id.ToString("N") + ".json");
        byte[] before = File.ReadAllBytes(path);
        Assert.Throws<InvalidDataException>(() => storage.Rename(id, "   "));
        Assert.Throws<InvalidDataException>(() => storage.Rename(id, new string('x', SaveMetadata.MaxNameLength + 1)));
        CollectionAssert.AreEqual(before, File.ReadAllBytes(path));
        Assert.AreEqual(1, Directory.GetFiles(_directory).Length);
    }

    [Test]
    public void DeleteRemovesOnlySelectedSlotAndItsBackup()
    {
        var storage = new SaveFileStorage(_directory);
        var session = new GameSession(storage, "Game", () => 0);
        Guid selected = session.Save("Pier");
        session.Overwrite(storage.Discover().Latest);
        Guid other = session.Save("Pier");
        storage.Delete(selected);
        Assert.AreEqual(1, Directory.GetFiles(_directory).Length);
        Assert.AreEqual(other, storage.Discover().Latest.Id);
        storage.Delete(other);
        Assert.IsEmpty(Directory.GetFiles(_directory));
        Assert.IsEmpty(storage.Discover().Slots);
    }

    [Test]
    public void BlockedBackupDeletionRestoresPrimaryAndAllowsRetry()
    {
        var storage = new SaveFileStorage(_directory);
        Guid id = new GameSession(storage, "Game", () => 0).Save("Pier");
        string backup = Path.Combine(_directory, id.ToString("N") + ".json.bak");
        Directory.CreateDirectory(backup);
        Assert.Catch(() => storage.Delete(id));
        Assert.AreEqual(id, storage.Discover().Latest.Id);
        Assert.AreEqual(1, Directory.GetFiles(_directory).Length);
        Directory.Delete(backup);
        storage.Delete(id);
        Assert.IsEmpty(Directory.GetFiles(_directory));
    }

    [Test]
    public void LoadAppliesSelectedRevisionOnceAndExcludesTransitionTime()
    {
        var storage = new SaveFileStorage(_directory);
        double now = 0;
        var active = new GameSession(storage, "Game", () => now);
        now = 75;
        Guid selectedId = active.Save("Pier");
        var selected = storage.Discover().Latest;
        now = 200;
        active.Save("Pier");
        var request = new SessionLoad(storage, selected, "Game", () => now);
        Assert.AreEqual(selectedId, request.SlotId);
        Assert.AreEqual(200, active.PlaytimeSeconds);
        now = 230;
        var restored = request.Complete("Game");
        Assert.AreEqual(75, restored.PlaytimeSeconds);
        now += 5;
        Assert.AreEqual(80, restored.PlaytimeSeconds);
        Assert.Throws<InvalidOperationException>(() => request.Complete("Game"));
        Assert.AreEqual(80, restored.PlaytimeSeconds);
        Assert.AreEqual(2, storage.Discover().Slots.Count);
    }

    [Test]
    public void LoadRejectsWrongSceneAndUnexpectedParticipantsBeforeSwitching()
    {
        var storage = new SaveFileStorage(_directory);
        var session = new GameSession(storage, "MainMenu", () => 0);
        session.Save("Not a gameplay scene");
        var target = storage.Discover().Latest;
        Assert.Throws<InvalidDataException>(() => new SessionLoad(storage, target, "Game", () => 0));
        storage.Delete(target.Id);
        session = new GameSession(storage, "Game", () => 0);
        session.Manager.Register(_first);
        session.Save("Unknown system");
        target = storage.Discover().Latest;
        Assert.Throws<InvalidDataException>(() => new SessionLoad(storage, target, "Game", () => 0));
    }

    [Test]
    public void LoadChecksForStaleOrMissingFilesBeforeLeavingCurrentSession()
    {
        var storage = new SaveFileStorage(_directory);
        var session = new GameSession(storage, "Game", () => 0);
        Guid id = session.Save("Pier");
        var selected = storage.Discover().Latest;
        storage.Rename(id, "Changed");
        Assert.Throws<InvalidDataException>(() => new SessionLoad(storage, selected, "Game", () => 0));
        storage.Delete(id);
        Assert.Throws<FileNotFoundException>(() => new SessionLoad(storage, selected, "Game", () => 0));
    }

    [Test]
    public void ValidatedLoadDoesNotReadTheFileAgainDuringSceneStartup()
    {
        var storage = new SaveFileStorage(_directory);
        double now = 0;
        var session = new GameSession(storage, "Game", () => now);
        now = 34;
        Guid id = session.Save("Pier");
        var request = new SessionLoad(storage, storage.Discover().Latest, "Game", () => now);
        storage.Delete(id);
        Assert.Throws<InvalidOperationException>(() => request.Complete("Other"));
        Assert.AreEqual(34, request.Complete("Game").PlaytimeSeconds);
        Assert.IsEmpty(storage.Discover().Slots);
    }

    private static void SetSaveTime(SaveFileStorage storage, Guid id, long ticks)
    {
        var data = storage.Read(id);
        data.SavedUtcTicks = ticks;
        storage.Write(id, data);
    }

    [Test]
    public void ContinueUsesSaveTimeAcrossKindsAndIgnoresRenames()
    {
        var storage = new SaveFileStorage(_directory);
        double now = 0;
        var session = new GameSession(storage, "Game", () => now);
        now = 40;
        Guid latest = session.Save("Pier", SaveKind.Autosave);
        now = 100;
        Guid older = session.Save("Church");
        SetSaveTime(storage, latest, 200);
        SetSaveTime(storage, older, 100);
        storage.Rename(older, "Renamed");
        var request = SessionLoad.PrepareLatest(storage, "Game", () => now);
        Assert.AreEqual(latest, request.SlotId);
        Assert.AreEqual("Pier", request.Name);
        now += 15;
        Assert.AreEqual(40, request.Complete("Game").PlaytimeSeconds);
        Assert.AreEqual(200, storage.Read(latest).SavedUtcTicks);
    }

    [Test]
    public void ContinueSkipsNewerUnreadableAndIncompatibleSaves()
    {
        var storage = new SaveFileStorage(_directory);
        var session = new GameSession(storage, "Game", () => 0);
        Guid valid = session.Save("Valid", SaveKind.Quicksave);
        SetSaveTime(storage, valid, 1);
        new GameSession(storage, "Other", () => 0).Save("Wrong scene");
        session.Manager.Register(_first);
        session.Save("Unknown section");
        File.WriteAllText(Path.Combine(_directory, Guid.NewGuid().ToString("N") + ".json"), "{");
        Assert.AreEqual(valid, SessionLoad.PrepareLatest(storage, "Game", () => 0).SlotId);
        storage.Delete(valid);
        Assert.IsNull(SessionLoad.PrepareLatest(storage, "Game", () => 0));
    }

    [Test]
    public void ContinueRefreshesAfterDeletionAndIgnoresOrphanBackups()
    {
        var storage = new SaveFileStorage(_directory);
        Assert.IsNull(SessionLoad.PrepareLatest(storage, "Game", () => 0));
        Assert.IsFalse(Directory.Exists(_directory));
        var session = new GameSession(storage, "Game", () => 0);
        Guid first = session.Save("First");
        Guid second = session.Save("Second");
        SetSaveTime(storage, first, 1);
        SetSaveTime(storage, second, 2);
        Assert.AreEqual(second, SessionLoad.PrepareLatest(storage, "Game", () => 0).SlotId);
        storage.Delete(second);
        Assert.AreEqual(first, SessionLoad.PrepareLatest(storage, "Game", () => 0).SlotId);
        File.Delete(Path.Combine(_directory, first.ToString("N") + ".json"));
        Assert.IsNull(SessionLoad.PrepareLatest(storage, "Game", () => 0));
        Assert.AreEqual(1, Directory.GetFiles(_directory, "*.bak").Length);
    }

    [Test]
    public void ContinueUsesCatalogTieBreakForIdenticalTimestamps()
    {
        var storage = new SaveFileStorage(_directory);
        var session = new GameSession(storage, "Game", () => 0);
        SetSaveTime(storage, session.Save("A"), 123);
        SetSaveTime(storage, session.Save("B"), 123);
        var latest = storage.Discover().Latest;
        Assert.AreEqual(latest.Id, SessionLoad.PrepareLatest(storage, "Game", () => 0).SlotId);
    }

    [Test]
    public void PreviewFollowsTheSlotThroughRestartRenameOverwriteAndDelete()
    {
        var storage = new SaveFileStorage(_directory);
        var session = new GameSession(storage, "Game", () => 0);
        string original = Convert.ToBase64String(new byte[] { 1, 2, 3 });
        string replacement = Convert.ToBase64String(new byte[] { 4, 5, 6 });
        Guid id = session.Save("Docks", previewJpeg: original);

        var reopened = new SaveFileStorage(_directory);
        Assert.AreEqual(original, reopened.Discover().Latest.Metadata.PreviewJpeg);
        reopened.Rename(id, "Pier");
        var slot = reopened.Discover().Latest;
        Assert.AreEqual(original, slot.Metadata.PreviewJpeg);
        session.Overwrite(slot, replacement);
        Assert.AreEqual(replacement, reopened.Read(id).Metadata.PreviewJpeg);
        Assert.AreEqual(original, reopened.Read(id, backup: true).Metadata.PreviewJpeg);
        reopened.Rename(id, "Harbour");
        Assert.AreEqual(replacement, reopened.Read(id).Metadata.PreviewJpeg);
        Assert.AreEqual(original, reopened.Read(id, backup: true).Metadata.PreviewJpeg);
        reopened.Delete(id);
        Assert.IsEmpty(Directory.GetFiles(_directory));
    }

    [Test]
    public void MissingOrDamagedPreviewDoesNotBlockDiscoveryOrLoad()
    {
        var storage = new SaveFileStorage(_directory);
        double now = 0;
        var session = new GameSession(storage, "Game", () => now);
        now = 42;
        Guid id = session.Save("Docks", previewJpeg: "invalid image");
        Assert.IsEmpty(storage.Discover().Errors);
        var load = SessionLoad.PrepareLatest(storage, "Game", () => now);
        Assert.AreEqual(42, load.Complete("Game").PlaytimeSeconds);
        session.Overwrite(storage.Discover().Latest);
        Assert.IsTrue(string.IsNullOrEmpty(storage.Read(id).Metadata.PreviewJpeg));
        Assert.AreEqual(id, SessionLoad.PrepareLatest(storage, "Game", () => now).SlotId);
    }

    [Test]
    public void FailedOverwriteCannotReplaceTheSavedPreview()
    {
        var storage = new SaveFileStorage(_directory);
        double now = 0;
        var session = new GameSession(storage, "Game", () => now);
        Guid id = session.Save("Pier", previewJpeg: "AQID");
        var target = storage.Discover().Latest;
        now = double.NaN;
        Assert.Throws<InvalidDataException>(() => session.Overwrite(target, "BAUG"));
        Assert.AreEqual("AQID", storage.Read(id).Metadata.PreviewJpeg);
        Assert.AreEqual(1, Directory.GetFiles(_directory).Length);
    }
}
