using UnityEngine;

[DisallowMultipleComponent]
public sealed class StonesManager : MonoBehaviour
{
    [SerializeField] private StoneManager[] _stones = System.Array.Empty<StoneManager>();

    private StoneManager GetStone(int idx)
    {
        return (uint)idx < (uint)_stones.Length ? _stones[idx] : null;
    }

    public void SetIlluminated(int idx, bool enabled)
    {
        var stone = GetStone(idx);
        if (stone)
        {
            stone.SetIlluminated(enabled);
        }
    }

    public void SetAllIlluminated(bool enabled)
    {
        for (int i = 0; i < _stones.Length; i++)
        {
            SetIlluminated(i, enabled);
        }
    }

    public void SetColor(int idx, Color color)
    {
        var stone = GetStone(idx);
        if (stone)
        {
            stone.SetColor(color);
        }
    }

    public void SetAllColor(Color color)
    {
        for (int i = 0; i < _stones.Length; i++)
        {
            SetColor(i, color);
        }
    }

    public void SetBlink(int idx, float rate)
    {
        var stone = GetStone(idx);
        if (stone)
        {
            stone.SetBlink(rate);
        }
    }

    public void SetAllBlink(float rate)
    {
        for (int i = 0; i < _stones.Length; i++)
        {
            SetBlink(i, rate);
        }
    }
}
