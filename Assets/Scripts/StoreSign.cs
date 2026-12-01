using UnityEngine;

/// <summary>
/// The wholesale STORE sign on the shop's left wall (by the door).
/// Click it to open the buy-stock panel.
/// </summary>
public class StoreSign : MonoBehaviour
{
    void OnMouseDown()
    {
        if (ShopManager.Instance != null)
            ShopManager.Instance.OpenStore();
    }
}
