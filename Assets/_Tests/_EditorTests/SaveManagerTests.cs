// AI: SaveManagerTests exercises persistence in isolated directories without touching player data.
using System;
using System.IO;
using NUnit.Framework;
using SaintAveline.Persistence;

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
    public void NewSessionRestoresByIdInAnyRegistrationOrder()
    {
        _manager.Register(new Counter("b", 42));
        Guid slot = _manager.Save();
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
        Assert.Throws<InvalidOperationException>(() => _manager.Save());
    }

    [Test]
    public void MissingOrInvalidSecondSectionLeavesFirstUntouched()
    {
        Guid slot = _manager.Save();
        var second = new Counter("b", 42);
        _manager.Register(second);
        Assert.Throws<InvalidDataException>(() => _manager.Load(slot));
        slot = _manager.Save();
        _first.Value = 99;
        second.Maximum = 10;
        Assert.Throws<InvalidDataException>(() => _manager.Load(slot));
        Assert.AreEqual(99, _first.Value);
    }

    [Test]
    public void OverwritesRotateOneBackupAndFailedCaptureKeepsBoth()
    {
        Guid slot = _manager.Save();
        _first.Value = 20;
        _manager.Save(slot);
        _first.Value = 30;
        _manager.Save(slot);
        _first.Value = 101;
        Assert.Throws<InvalidDataException>(() => _manager.Save(slot));
        _manager.Load(slot, backup: true);
        Assert.AreEqual(20, _first.Value);
        _manager.Load(slot);
        Assert.AreEqual(30, _first.Value);
        Assert.AreEqual(2, Directory.GetFiles(_directory).Length);
    }

    [Test]
    public void CorruptPrimaryCannotReplaceBackup()
    {
        Guid slot = _manager.Save();
        _first.Value = 13;
        _manager.Save(slot);
        File.WriteAllText(Path.Combine(_directory, slot.ToString("N") + ".json"), "{");
        Assert.Throws<InvalidDataException>(() => _manager.Load(slot));
        Assert.Throws<InvalidDataException>(() => _manager.Save(slot));
        _manager.Load(slot, backup: true);
        Assert.AreEqual(12, _first.Value);
    }

    [Test]
    public void FailedPublishCleansTemporaryFile()
    {
        Guid slot = Guid.NewGuid();
        Directory.CreateDirectory(Path.Combine(_directory, slot.ToString("N") + ".json"));
        Assert.Catch<IOException>(() => _manager.Save(slot));
        Assert.IsEmpty(Directory.GetFiles(_directory));
    }
}
