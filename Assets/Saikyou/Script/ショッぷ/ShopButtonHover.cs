
using UnityEngine;
using UnityEngine.EventSystems;

public class ShopButtonHover : MonoBehaviour, IPointerEnterHandler
{
    public ShopManagerkari shopManager;

    public int buttonIndex;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (shopManager == null)
            return;

        shopManager.HoverButton(buttonIndex);
    }
}
