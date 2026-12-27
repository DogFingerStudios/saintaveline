// AI: HabitatSearch estimates trips and ranks sites by kind, territory, occupancy and shelter preference. HabitatRegistrySystem tracks capacity and lets travelers reject inaccessible sites.
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;

namespace SaintAveline.Wildlife
{
    public interface IHabitatRoute
    {
        bool TryStart(Entity site, in WildlifeHabitat area);
    }

    public struct HabitatSearch
    {
        public UnityObjectRef<AnimalSpecies> Species;
        public HabitatUse Uses;
        public float3 Origin;
        public int Slots;
        public int Territory;
        public float ShelterPreference;
        public Entity Home;
        public Entity Avoid;
        public bool PreferVacant;
        public HabitatKind PreferredHabitat;
        public HabitatUse PreferredUses;

        public void PreferAlternative(Entity site, HabitatUse previous)
        {
            Avoid = site;
            PreferredUses = Uses & ~previous;
        }

        // AI: Prefer home, then scheduled habitat, vacancy and alternative activities. Distance breaks ties.
        public int Rank(Entity site, in WildlifeHabitat area, bool vacant)
        {
            if (site == Avoid)
            {
                return 0;
            }
            if (site == Home && (Uses == HabitatUse.Sleep || PreferredHabitat == HabitatKind.Roost))
            {
                return int.MaxValue;
            }
            int kind = PreferredHabitat != HabitatKind.Any && area.Kind == PreferredHabitat ? 8 : 0;
            int occupancy = PreferVacant && vacant ? 4 : 0;
            int activity = (area.Activities & PreferredUses) != 0 ? 2 : 1;
            return kind + occupancy + activity;
        }

        // AI: Return a cost in metres. A lower cost is better.
        public float Cost(in WildlifeHabitat area)
        {
            float shelterWeight = (Uses & (HabitatUse.Sleep | HabitatUse.Rest)) != 0 ? 50 : 10;
            return math.distance(Origin, area.Center) - area.Shelter * (shelterWeight + ShelterPreference * 60);
        }
    }

    // AI: Rebuild the ledger from live ECS claims so disabled and unloaded owners release their space.
    public partial class HabitatRegistrySystem : SystemBase
    {
        private readonly HashSet<Entity> _unreachable = new HashSet<Entity>();
        private readonly Dictionary<Entity, WildlifeHabitat> _sites = new Dictionary<Entity, WildlifeHabitat>();
        private readonly Dictionary<Entity, int> _reserved = new Dictionary<Entity, int>();

        protected override void OnUpdate()
        {
            _sites.Clear();
            _reserved.Clear();
            foreach (var (site, entity) in SystemAPI.Query<RefRO<WildlifeHabitat>>().WithAll<HabitatSpecies>().WithEntityAccess())
            {
                _sites.Add(entity, site.ValueRO);
            }
            foreach (var claim in SystemAPI.Query<RefRO<HabitatReservation>>())
            {
                Adjust(claim.ValueRO.Site, claim.ValueRO.Slots);
            }
        }

        public int Reserved(Entity site)
        {
            return _reserved.TryGetValue(site, out int count) ? count : 0;
        }

        private void Adjust(Entity site, int count)
        {
            if (site != Entity.Null)
            {
                _reserved[site] = Reserved(site) + count;
            }
        }

        private bool Accepts(Entity site, in WildlifeHabitat area, in HabitatSearch search, in HabitatReservation claim)
        {
            int used = Reserved(site) - (claim.Site == site ? claim.Slots : 0);
            if (area.Territory != search.Territory || search.Slots <= 0 || area.Capacity - used < search.Slots || (area.Activities & search.Uses) == 0)
            {
                return false;
            }
            if (area.AllSpecies)
            {
                return true;
            }
            var profiles = EntityManager.GetBuffer<HabitatSpecies>(site, true);
            for (int i = 0; i < profiles.Length; i++)
            {
                if (profiles[i].Species.Equals(search.Species))
                {
                    return true;
                }
            }
            return false;
        }

        public bool Valid(in HabitatSearch search, in HabitatReservation claim)
        {
            return _sites.TryGetValue(claim.Site, out var area) && claim.Slots == search.Slots &&
                area.Center.Equals(claim.Area.Center) && area.Radius == claim.Area.Radius &&
                area.Kind == claim.Area.Kind && area.Activities == claim.Area.Activities && Accepts(claim.Site, area, search, claim);
        }

        public float Distance(in HabitatSearch search, in HabitatReservation claim)
        {
            Entity site = Find(search, claim);
            return site == Entity.Null ? float.PositiveInfinity : math.distance(search.Origin, _sites[site].Center);
        }

        public string Explain(HabitatSearch search)
        {
            if (search.Uses == HabitatUse.None)
            {
                return "No permitted activity";
            }
            if (Find(search, default) != Entity.Null)
            {
                return "No reachable path";
            }
            search.Slots = 1;
            foreach (var pair in _sites)
            {
                var site = pair.Value;
                site.Capacity = int.MaxValue;
                if (Accepts(pair.Key, site, search, default))
                {
                    return "Insufficient free places";
                }
            }
            return "No compatible habitat";
        }

        public void Release(ref HabitatReservation claim)
        {
            Adjust(claim.Site, -claim.Slots);
            claim = new HabitatReservation { Managed = claim.Managed };
        }

        public Entity Find(in HabitatSearch search, in HabitatReservation claim, HashSet<Entity> excluded = null)
        {
            Entity best = Entity.Null;
            float cost = float.PositiveInfinity;
            int priority = -1;
            foreach (var pair in _sites)
            {
                Entity id = pair.Key;
                if ((excluded != null && excluded.Contains(id)) || !Accepts(id, pair.Value, search, claim))
                {
                    continue;
                }
                bool vacant = Reserved(id) == (id == claim.Site ? claim.Slots : 0);
                int rank = search.Rank(id, pair.Value, vacant);
                float candidate = search.Cost(pair.Value);
                if (rank > priority || (rank == priority && (candidate < cost || (candidate == cost && id.Index < best.Index))))
                {
                    best = id;
                    cost = candidate;
                    priority = rank;
                }
            }
            return best;
        }

        public bool Reserve(in HabitatSearch search, ref HabitatReservation claim, IHabitatRoute route = null)
        {
            Entity best = Find(search, claim);
            if (route != null)
            {
                _unreachable.Clear();
                while (best != Entity.Null && !route.TryStart(best, _sites[best]))
                {
                    _unreachable.Add(best);
                    best = Find(search, claim, _unreachable);
                }
            }
            Release(ref claim);
            if (best == Entity.Null)
            {
                return false;
            }
            claim.Site = best;
            claim.Area = _sites[best];
            claim.Slots = search.Slots;
            claim.Managed = true;
            claim.Open = true;
            Adjust(best, claim.Slots);
            return true;
        }
    }
}
