// AI: Enable inventory use and restore the flashlight switch without playing the interaction sound.
using UnityEngine;

[System.Serializable]
public class FlashlightEntity : ItemEntity
{
    [SerializeField] public Light FlashlightLight;

    private AudioSource _click;

    public override bool CanUseFromInventory => true;
    internal override string CaptureProperties() => FlashlightLight.enabled ? "on" : "off";

    internal override void ValidateProperties(string properties)
    {
        if (!FlashlightLight || (properties != "on" && properties != "off"))
        {
            throw new System.IO.InvalidDataException("Invalid flashlight state.");
        }
    }

    internal override void RestoreProperties(string properties)
    {
        FlashlightLight.enabled = properties == "on";
    }

    protected override void Awake()
    {
        base.Awake();
        _click = this.GetComponent<AudioSource>();
        if (_click == null)
        {
            throw new System.Exception("FlashlightEntity: AudioSource component is missing.");
        }
    }

    [ItemAction("take_equip")]
    protected override void onTakeEquip()
    {
        Debug.Log("Flashlight equipped");
    }

    public override void PrimaryAction()
    {
        _click.Play();
        FlashlightLight.enabled = !FlashlightLight.enabled;
    }
}
