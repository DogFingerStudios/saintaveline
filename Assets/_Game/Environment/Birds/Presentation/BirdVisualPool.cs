using System.Collections.Generic;
using UnityEngine;

namespace SaintAveline.Birds
{
    internal sealed class BirdVisualPool
    {
        private readonly List<Transform> _slots = new List<Transform>();
        private GameObject _root;
        private GameObject _prefab;
        private int _active;

        public Transform this[int slot] => _slots[slot];

        public void Resize(GameObject prefab, int count)
        {
            if (!_root || prefab != _prefab)
            {
                Clear();
                _root = new GameObject("Harbor sparrows");
                _prefab = prefab;
            }

            while (_active > count)
            {
                _slots[--_active].gameObject.SetActive(false);
            }

            while (_active < count)
            {
                if (_active == _slots.Count)
                {
                    _slots.Add(Object.Instantiate(prefab, _root.transform).transform);
                }
                else
                {
                    _slots[_active].gameObject.SetActive(true);
                }
                _active++;
            }
        }

        public void Clear()
        {
            if (_root)
            {
                Object.Destroy(_root);
            }
            _slots.Clear();
            _active = 0;
            _root = null;
            _prefab = null;
        }
    }
}
