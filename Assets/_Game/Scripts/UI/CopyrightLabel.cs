// AI: Display the current local year on the splash and main menu copyright labels.
using System;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public sealed class CopyrightLabel : MonoBehaviour
{
    private void OnEnable()
    {
        GetComponent<TextMeshProUGUI>().text = $"Copyright © {DateTime.Now.Year} DogFinger Studios";
    }
}
