// AI: Resolve behavior targets and directed relationships using the same permanent character IDs.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SaintAveline.Persistence
{
    internal sealed class NPCRelationships
    {
        [Serializable]
        internal sealed class Link
        {
            public string From;
            public string To;
            public RelationshipTraits Traits;
        }

        private const string _playerId = "player";
        private readonly Dictionary<GameObject, string> _ids = new();
        private readonly List<Link> _unresolved = new();
        private readonly Dictionary<string, GameEntity> _targets = new(StringComparer.OrdinalIgnoreCase);

        public void Bind(PlayerEntity player, IEnumerable<BaseNPC> actors)
        {
            Register(_playerId, player);
            foreach (var npc in actors)
            {
                Register(npc.PersistentId, npc);
            }
        }

        private void Register(string id, GameEntity target)
        {
            _ids.Add(target.gameObject, id);
            _targets.Add(id, target);
        }

        public string Identify(Transform target)
        {
            if (!target)
            {
                return null;
            }
            var actor = target.GetComponentInParent<GameEntity>();
            return actor && _ids.TryGetValue(actor.gameObject, out var id) ? id : null;
        }

        public GameEntity Resolve(string id)
        {
            return !string.IsNullOrEmpty(id) && _targets.TryGetValue(id, out var actor) && actor && actor.IsAlive
                ? actor : null;
        }

        public static bool Known(string id, HashSet<string> ids) => id == _playerId || ids.Contains(id);

        public Link[] Capture(IEnumerable<BaseNPC> actors)
        {
            var links = new List<Link>(_unresolved);
            foreach (var npc in actors)
            {
                if (!npc || !npc.IsAlive)
                {
                    continue;
                }
                foreach (var pair in npc.Profile.Relationships)
                {
                    if (!pair.Key)
                    {
                        continue;
                    }
                    if (!_ids.TryGetValue(pair.Key, out var target))
                    {
                        throw new InvalidDataException($"Unregistered relationship from {npc.name} to {pair.Key.name}.");
                    }
                    links.Add(new Link
                    {
                        From = npc.PersistentId,
                        To = target,
                        Traits = pair.Value
                    });
                }
            }
            links.Sort((a, b) =>
            {
                int order = string.CompareOrdinal(a.From, b.From);
                return order != 0 ? order : string.CompareOrdinal(a.To, b.To);
            });
            return links.ToArray();
        }

        public static void Validate(Link[] links, HashSet<string> ids)
        {
            if (links == null)
            {
                throw new InvalidDataException("Missing NPC relationships.");
            }
            var seen = new HashSet<string>(ids.Comparer);
            foreach (var link in links)
            {
                if (link == null || !ids.Contains(link.From) ||
                    !Known(link.To, ids) || ids.Comparer.Equals(link.From, link.To) ||
                    !seen.Add(link.From + "/" + link.To))
                {
                    throw new InvalidDataException("Invalid or duplicate NPC relationship.");
                }
                var traits = link.Traits;
                if (traits == null || !(Math.Abs(traits.TrustToward) <= 1 && Math.Abs(traits.Affection) <= 1 &&
                    Math.Abs(traits.FearOf) <= 1 && Math.Abs(traits.SuspicionOf) <= 1))
                {
                    throw new InvalidDataException("Invalid NPC relationship traits.");
                }
            }
        }

        public void Restore(NPCPersistence.State state, Dictionary<string, BaseNPC> actors)
        {
            _unresolved.Clear();
            foreach (var body in state.Members)
            {
                if (actors.TryGetValue(body.Id, out var npc) && npc)
                {
                    npc.Profile.Relationships.Clear();
                }
            }
            foreach (var link in state.Relationships)
            {
                // AI: Keep links across scene revisions without creating placeholder GameObjects.
                if (!actors.TryGetValue(link.From, out var source) ||
                    !_targets.TryGetValue(link.To, out var target))
                {
                    _unresolved.Add(link);
                    continue;
                }
                if (source && source.IsAlive && target && target.IsAlive)
                {
                    source.Profile.Relationships.Add(target.gameObject, link.Traits);
                }
            }
        }
    }
}
