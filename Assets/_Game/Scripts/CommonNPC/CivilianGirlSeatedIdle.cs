// AI: Adds breathing, small glances and blinks to the civilian girl's authored seated pose.
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CivilianGirlSeatedIdle : MonoBehaviour
{
    private Transform _spine;
    private Transform _head;
    private Quaternion _restSpine;
    private Quaternion _restHead;
    private readonly Transform[] _lids = new Transform[4];
    private readonly Vector3[] _restLids = new Vector3[4];
    private float _elapsed;
    private float _nextBlink;
    private bool _bound;

    private void Awake()
    {
        _spine = transform.Find("root/pelvis/spine_01/spine_02/spine_03");
        _head = _spine?.Find("neck_01/head");
        if (_head != null)
        {
            _lids[0] = _head.Find("eyelashes_01_l");
            _lids[1] = _head.Find("eyelashes_01_r");
            _lids[2] = _head.Find("eyelashes_02_l");
            _lids[3] = _head.Find("eyelashes_02_r");
        }

        if (_head == null || System.Array.Exists(_lids, lid => lid == null))
        {
            Debug.LogWarning("Seated idle requires the civilian_girl spine, head and eyelid bones.", this);
            enabled = false;
            return;
        }

        _restSpine = _spine.localRotation;
        _restHead = _head.localRotation;
        for (int i = 0; i < _lids.Length; i++)
        {
            _restLids[i] = _lids[i].localPosition;
        }
        _bound = true;
        _nextBlink = 2.1f;
    }

    private void LateUpdate()
    {
        _elapsed += Time.deltaTime;
        float breath = Mathf.Sin(_elapsed * 1.55f);
        float turn = 3.5f * Mathf.Sin(_elapsed * 0.67f) + 1.5f * Mathf.Sin(_elapsed * 1.19f);
        float nod = 1.2f * Mathf.Sin(_elapsed * 0.93f);

        // AI: The rig's head turns around local X and pitches around local Z.
        _spine.localRotation = _restSpine * Quaternion.Euler(0f, 0f, 0.65f * breath);
        _head.localRotation = _restHead * Quaternion.Euler(turn, 0f, nod + 0.35f * breath);

        float age = _elapsed - _nextBlink;
        if (age >= 0f)
        {
            float closed = Mathf.SmoothStep(0f, 1f, age / 0.075f)
                         - Mathf.SmoothStep(0f, 1f, (age - 0.11f) / 0.14f);
            SetBlink(closed);
            if (age >= 0.25f)
            {
                _nextBlink = _elapsed + 3.5f + 1.3f * Mathf.Sin(_elapsed * 1.71f);
            }
        }
    }

    private void SetBlink(float closed)
    {
        // AI: Head-local +X points down. The upper lids have partial skin weights.
        for (int i = 0; i < _lids.Length; i++)
        {
            Vector3 travel = i < 2 ? new Vector3(0.014f, 0.002f, 0f) : new Vector3(-0.0025f, 0.001f, 0f);
            _lids[i].localPosition = _restLids[i] + travel * closed;
        }
    }

    private void OnDisable()
    {
        if (!_bound)
        {
            return;
        }

        _spine.localRotation = _restSpine;
        _head.localRotation = _restHead;
        SetBlink(0f);
    }
}
