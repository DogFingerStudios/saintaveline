using Unity.Cinemachine;
using UnityEngine;

public class CameraToggle : MonoBehaviour
{
    [SerializeField] private CinemachineBrain _brain;
    [SerializeField] private CinemachineCamera _firstPerson;
    [SerializeField] private CinemachineCamera _thirdPerson;
    [SerializeField] private KeyCode _toggleKey = KeyCode.BackQuote;

    private void OnEnable()
    {
        _brain.enabled = true;
    }

    private void OnDisable()
    {
        // AI: Vehicles drive the output camera directly until the player dismounts.
        if (_brain != null)
        {
            _brain.enabled = false;
        }
    }

    private void Update()
    {
        if (Cursor.lockState == CursorLockMode.Locked && Input.GetKeyDown(_toggleKey))
        {
            int firstPriority = _firstPerson.Priority.Value;
            _thirdPerson.Priority = _thirdPerson.Priority.Value > firstPriority
                ? firstPriority - 1
                : firstPriority + 1;
        }
    }
}
