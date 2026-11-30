using UnityEngine;

public enum DingusZoneType
{
    BeforeDomeEntrance,
    Dome1Inside,
    BuyTerminal,
    Plants,
    Dome2Inside,
    Rocket,
    CameraOrWindow,
    Decorations
}

[RequireComponent(typeof(Collider))]
public class DingusZoneTrigger : MonoBehaviour
{
    public DingusZoneType zoneType;

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<PlayerInventory>() != null && DingusAI.Instance != null)
        {
            DingusAI.Instance.OnZoneEntered(zoneType);
        }
    }
}
