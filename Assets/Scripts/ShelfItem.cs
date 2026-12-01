using UnityEngine;

/// <summary>
/// One accessory on the pegboard. Click it to serve the waiting customer
/// who asked for it (Phase 1: player clicks the accessory, not the customer).
/// </summary>
public class ShelfItem : MonoBehaviour
{
    public string ItemId;

    void OnMouseDown()
    {
        if (ShopManager.Instance != null)
            ShopManager.Instance.TryServeWithItem(ItemId);
    }
}
