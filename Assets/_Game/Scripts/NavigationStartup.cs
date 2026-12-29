// AI: NavigationStartup holds navigation clients until the scene loader has registered all active baked tiles.
using System;
using System.Collections.Generic;
using SaintAveline.Wildlife;
using UnityEngine;
using UnityEngine.AI;

// AI: Run before NavMeshSurface (-102), ladder links (-150) and herd registration (-40).
[DefaultExecutionOrder(-30000), DisallowMultipleComponent]
public sealed class NavigationStartup : MonoBehaviour
{
    [SerializeField, Min(1)] private int _tilesPerFrame = 4;
    [SerializeField, Min(1)] private float _frameBudgetMs = 8f;

    private readonly List<GroundNavigationSurface> _tiles = new();
    private readonly List<GameObject> _clients = new();
    private readonly List<LadderNavigation> _ladders = new();

    internal int Total => _tiles.Count;
    internal int Completed { get; private set; }

    private void Awake()
    {
        if (enabled)
        {
            SceneLoader.DeferNavigation(this);
        }
    }

    internal void Prepare()
    {
        foreach (var tile in GetComponentsInChildren<GroundNavigationSurface>())
        {
            if (tile.DeferRegistration())
            {
                _tiles.Add(tile);
            }
        }
        if (Total == 0)
        {
            return;
        }

        // AI: Hold whole herds before finding individual agents so their children retain their authored state.
        HoldClients<HerdAuthoring>();
        HoldClients<NavMeshAgent>();
        foreach (var ladder in FindObjectsByType<LadderNavigation>(FindObjectsSortMode.None))
        {
            if (ladder.gameObject.scene == gameObject.scene && ladder.enabled)
            {
                _ladders.Add(ladder);
                ladder.enabled = false;
            }
        }
    }

    private void HoldClients<T>() where T : Behaviour
    {
        foreach (var client in FindObjectsByType<T>(FindObjectsSortMode.None))
        {
            if (client.gameObject.scene == gameObject.scene && client.enabled && client.gameObject.activeInHierarchy)
            {
                _clients.Add(client.gameObject);
                client.gameObject.SetActive(false);
            }
        }
    }

    internal void RegisterBatch()
    {
        double deadline = Time.realtimeSinceStartupAsDouble + _frameBudgetMs / 1000.0;
        int end = Math.Min(Total, Completed + Math.Max(1, _tilesPerFrame));
        while (Completed < end)
        {
            // AI: A native registration cannot yield halfway through a tile.
            _tiles[Completed].RegisterTile();
            Completed++;
            if (Time.realtimeSinceStartupAsDouble >= deadline)
            {
                break;
            }
        }
    }

    internal void ReleaseClients()
    {
        foreach (var ladder in _ladders)
        {
            if (ladder)
            {
                ladder.enabled = true;
            }
        }
        foreach (var client in _clients)
        {
            if (client)
            {
                client.SetActive(true);
            }
        }
        _clients.Clear();
        _ladders.Clear();
    }
}
