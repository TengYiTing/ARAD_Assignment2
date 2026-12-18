using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class TapDebug : MonoBehaviour
{
    readonly List<RaycastResult> results = new List<RaycastResult>();

    void Update()
    {
        var ts = Touchscreen.current;
        if (ts == null || !ts.primaryTouch.press.wasPressedThisFrame) return;

        Vector2 pos = ts.primaryTouch.position.ReadValue();

        if (EventSystem.current == null) { Debug.Log("TapDebug: NO EventSystem in the scene"); return; }

        results.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = pos }, results);

        if (results.Count == 0) { Debug.Log($"TapDebug: tap at {pos} hit NO UI"); return; }

        string list = "";
        for (int i = 0; i < Mathf.Min(results.Count, 5); i++) list += results[i].gameObject.name + (i < 4 ? " > " : "");
        Debug.Log($"TapDebug: tap at {pos} hit: {list}");
    }
}