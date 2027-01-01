// AI: Traverse dialogue nodes, execute their scripts once and route speech and reply input.
#nullable enable
using Miniscript;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

[AttributeUsage(AttributeTargets.Field)]
public class MiniscriptStatAttribute : Attribute
{
    public string Name { get; }
    public MiniscriptStatAttribute(string name)
    {
        Name = name;
    }
}

public class MiniscriptImplementation
{
    private readonly Dictionary<string, FieldInfo> _statFieldsByName = typeof(MentalState)
        .GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
        .Select(fieldInfo => new
        {
            Field = fieldInfo,
            Attribute = fieldInfo.GetCustomAttribute<MiniscriptStatAttribute>()
        })
        .Where(entry => entry.Attribute != null)
        .ToDictionary(entry => entry.Attribute!.Name, entry => entry.Field);


    [MiniscriptFunction("adjust_npc_mentalstate", 3)]
    public void AdjustNpcAttribute(BaseNPC npc, string stat, double delta)
    {
        if (_statFieldsByName.TryGetValue(stat, out FieldInfo field))
        {
            float currentValue = (float)field.GetValue(npc.Profile.MentalState);
            float newValue = Mathf.Clamp(currentValue + (float)delta, -1f, 1f);
            field.SetValue(npc.Profile.MentalState, newValue);
        }
    }

    [MiniscriptFunction("echo", 1)]
    public void Echo(object arg)
    {
        Console.WriteLine($"Echo: {arg} (Type: {arg.GetType().Name})");
    }
}

public class ConversationManager : MonoBehaviour
{
    public static ConversationManager Instance { get; private set; } = null!;

    [SerializeField] private PanelManager _panelManager = null!;

    private readonly Scanner _scanner = new();
    private readonly Parser _parser = new();
    private readonly MiniscriptImplementation _functions = new();
    private readonly List<DialogNodeSO> _options = new();
    private readonly HashSet<DialogNodeSO> _silentNodes = new();
    private BaseNPC _currentCharacter = null!;
    private PlayerEntity? _discoveryPlayer;
    private CharacterEntity _playerEntity = null!;
    private DialogNodeSO _currentNode = null!;
    internal bool IsPresenting => _process != null;
    private Action? _process;
    private int _enteredFrame;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        InputManager.Instance.RegisterInputHandler(InputState.Conversation, ProcessInput);
        var player = GameObject.FindGameObjectWithTag("Player");
        if (!player || !player.TryGetComponent(out _playerEntity))
        {
            throw new InvalidOperationException("Conversations require a tagged Player with a CharacterEntity.");
        }
        _discoveryPlayer = _playerEntity as PlayerEntity;
    }

    public void StartConversation(BaseNPC character, ConversationSO conversation)
    {
        _currentCharacter = character;
        InputManager.Instance.SetInputState(InputState.Conversation);
        UIManager.Instance.SetState(false, CursorLockMode.None, false);
        EnterNode(conversation.RootLine);
    }

    private void ProcessInput()
    {
        if (!_currentCharacter || !_currentCharacter.isActiveAndEnabled || !_currentCharacter.IsAlive ||
            Input.GetKeyDown(KeyCode.Escape))
        {
            EndConversation();
            return;
        }

        if (_enteredFrame != Time.frameCount)
        {
            _process?.Invoke();
        }
    }

    private void EnterNode(DialogNodeSO node)
    {
        if (!node)
        {
            EndConversation();
            return;
        }

        _enteredFrame = Time.frameCount;
        _currentNode = node;
        _options.Clear();
        foreach (var option in node.Options)
        {
            if (option)
            {
                _options.Add(option);
            }
        }

        try
        {
            RunScript(node.MiniscriptText);
            _discoveryPlayer?.Discoveries?.EnterDialogue(node);
        }
        catch (Exception error)
        {
            Debug.LogException(error, node);
            EndConversation();
            return;
        }

        var phrase = node.Line.Count == 0 ? null : node.GetRandomLine();
        string text = phrase?.GetText() ?? string.Empty;
        var clip = phrase?.GetAudio();
        if (clip == null && string.IsNullOrWhiteSpace(text))
        {
            // AI: Ignore has no spoken content. Follow silent links at most once per frame.
            _silentNodes.Add(node);
            ResolveLine(true);
            return;
        }

        _silentNodes.Clear();
        CharacterEntity speaker = node.IsPlayerSpeaking ? _playerEntity : _currentCharacter;
        string fallback = node.IsPlayerSpeaking ? "Father" : speaker.name;
        _panelManager.ShowLine(string.IsNullOrWhiteSpace(speaker.Name) ? fallback : speaker.Name, text, clip);
        _process = ProcessLine;
    }

    private void RunScript(string source)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return;
        }

        _scanner.Tokens.Clear();
        _parser.Statements.Clear();
        using var reader = new StringReader(source);
        _scanner.Scan(reader);
        _parser.Parse(_scanner.Tokens);
        var vm = new Miniscript.Miniscript(_parser.Statements, _functions);
        vm.SpecialVariables["target"] = _currentCharacter;
        vm.Run();
    }

    private void ProcessLine()
    {
        _panelManager.ResizeLine();
        // AI: Keep the line visible after playback. Mouse clicks select replies only.
        ResolveLine(ChoicePanel.ConfirmPressed);
    }

    private void ResolveLine(bool finished)
    {
        var outcome = ConversationFlow.Resolve(_options.Count, _currentNode.AutoAdvance, finished);
        switch (outcome)
        {
            case LineOutcome.Wait:
                return;
            case LineOutcome.End:
                EndConversation();
                break;
            case LineOutcome.Continue:
                _panelManager.StopLine();
                _process = ContinueLine;
                break;
            case LineOutcome.Choose:
                _panelManager.StopLine();
                _silentNodes.Clear();
                _process = _panelManager.ProcessReplies;
                _panelManager.ShowReplies(_options, SelectReply);
                break;
        }
    }

    private void ContinueLine()
    {
        if (_silentNodes.Contains(_options[0]))
        {
            Debug.LogWarning("Conversation stopped at a cycle of empty lines.", _currentNode);
            EndConversation();
            return;
        }

        EnterNode(_options[0]);
    }

    private void SelectReply(int index)
    {
        var next = _options[index];
        _panelManager.Hide();
        EnterNode(next);
    }

    private void EndConversation()
    {
        _process = null;
        _options.Clear();
        _silentNodes.Clear();
        _currentNode = null!;
        _currentCharacter = null!;
        _panelManager.Hide();
        InputManager.Instance.ReturnToGameplay();
        UIManager.Instance.SetState(true, CursorLockMode.Locked, false);
    }
}
