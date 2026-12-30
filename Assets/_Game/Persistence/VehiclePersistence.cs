// AI: Restore placed vehicles and their exact cargo slots before the player resumes driving.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("EditorTests")]
#endif

namespace SaintAveline.Persistence
{
    internal sealed class VehiclePersistence : JsonPersistent<VehiclePersistence.State>
    {
        [Serializable]
        internal sealed class State
        {
            public int Version;
            public Vehicle[] Vehicles;
        }

        [Serializable]
        internal sealed class Vehicle
        {
            public string Id;
            public Vector3 Position;
            public Quaternion Rotation;
            public float Fuel, Health, MaxHealth;
            public InventoryPersistence.State Cargo;
        }

        public override string PersistenceId => "game.vehicles";
        private readonly SortedDictionary<string, PoweredVehicle> _vehicles = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<Vehicle> _absent = new();
        private readonly CharacterInventory _inventory = new();

        internal void Bind(PlayerEntity player)
        {
            foreach (var root in player.gameObject.scene.GetRootGameObjects())
            {
                foreach (var vehicle in root.GetComponentsInChildren<PoweredVehicle>(true))
                {
                    if (!ValidId(vehicle.TraversalId) || !_vehicles.TryAdd(vehicle.TraversalId, vehicle))
                    {
                        throw new InvalidDataException($"Missing or duplicate traversal ID on {vehicle.name}.");
                    }
                }
            }
        }

        private static bool ValidId(string id) => Guid.TryParseExact(id, "N", out var guid) && guid != Guid.Empty;

        protected override State Capture()
        {
            var records = new List<Vehicle>(_absent);
            foreach (var vehicle in _vehicles.Values)
            {
                var body = vehicle.GetComponent<Rigidbody>();
                records.Add(new Vehicle
                {
                    Id = vehicle.TraversalId,
                    Position = body.position,
                    Rotation = body.rotation,
                    Fuel = vehicle.FuelPercent,
                    Health = vehicle.Health,
                    MaxHealth = vehicle.MaxHealth,
                    Cargo = _inventory.Capture(vehicle.Slots, null)
                });
            }
            return new State { Version = 2, Vehicles = records.ToArray() };
        }

        protected override void Validate(State state)
        {
            if (state.Version is < 1 or > 2 || state.Vehicles == null)
            {
                throw new InvalidDataException("Invalid vehicle section.");
            }
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in state.Vehicles)
            {
                if (entry == null || !ValidId(entry.Id) || !ids.Add(entry.Id) ||
                    !float.IsFinite(entry.Position.sqrMagnitude) ||
                    !(Mathf.Abs(Quaternion.Dot(entry.Rotation, entry.Rotation) - 1f) < .001f) ||
                    !(entry.Fuel >= 0 && entry.Fuel <= 100) || !(entry.MaxHealth > 0 && float.IsFinite(entry.MaxHealth)) ||
                    !(entry.Health >= 0 && entry.Health <= entry.MaxHealth))
                {
                    throw new InvalidDataException("Invalid vehicle ID, pose, fuel or health.");
                }
                _inventory.Validate(entry.Cargo);
                // AI: Version 1 stored consecutive slots. Version 2 permits gaps in ascending order.
                int previous = 0;
                foreach (var item in entry.Cargo.Items)
                {
                    if (item.Equipped || item.Slot <= previous || (state.Version == 1 && item.Slot != previous + 1))
                    {
                        throw new InvalidDataException("Invalid cargo slot order or equipped cargo.");
                    }
                    previous = item.Slot;
                }
            }
        }

        protected override void Restore(State state)
        {
            _absent.Clear();
            foreach (var entry in state.Vehicles)
            {
                if (!_vehicles.TryGetValue(entry.Id, out var vehicle))
                {
                    _absent.Add(entry);
                    continue;
                }
                TraversalSnapshot.PlaceVehicle(vehicle.GetComponent<Rigidbody>(), entry.Position, entry.Rotation);
                vehicle.RestoreHealth(entry.Health, entry.MaxHealth);
                vehicle.RestoreSupplies(entry.Fuel, _inventory.RestoreCargo(vehicle.transform, entry.Cargo));
            }
        }
    }
}
