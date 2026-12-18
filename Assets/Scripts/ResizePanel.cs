using UnityEngine;
using UnityEngine.EventSystems;

public class ResizePanel : MonoBehaviour
{
    public RectTransform panel;
    
    public void OnDrag(PointerEventData e)
    {
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, e.position, e.pressEventCamera, out Vector2 p))
            panel.sizeDelta = new Vector2(Mathf.Clamp(p.x, 350, 700), Mathf.Clamp(-p.y, 300, 700));
    }
}
