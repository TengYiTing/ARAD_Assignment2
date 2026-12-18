using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.XR.ARFoundation;

/// Put this on the ARMenu ROOT object in the prefab.
/// - gives the world-space canvas an event camera
/// - switches the panels when a button is tapped (replaces the Inspector OnClick entries)
/// - has a fallback that reads the tap directly if the normal UI click never arrives
/// - prepares and plays the video, and logs why it fails if it does
/// In the Video Player component, keep "Play On Awake" UNTICKED.
public class ARMenuSetup : MonoBehaviour
{
    [SerializeField] VideoPlayer video;     // SnakePreviewVideo (found automatically if left empty)
    [SerializeField] Canvas canvas;         // Canvas (found automatically if left empty)

    // button object name -> panel object name (both direct children of the Canvas)
    static readonly string[,] pairs =
    {
        { "DesignButton",      "DesignPanel"   },
        { "GraphicsButton",    "GraphicsPanel" },
        { "DevelopmentButton", "DevPanel"      },
    };

    readonly Dictionary<Button, GameObject> panels = new Dictionary<Button, GameObject>();
    readonly List<RaycastResult> hits = new List<RaycastResult>();
    int lastClickFrame = -10;
    Vector2 pressPos, lastPos;
    bool pressing;

    void Awake()
    {
        if (canvas == null) canvas = GetComponentInChildren<Canvas>(true);
        if (video == null) video = GetComponentInChildren<VideoPlayer>(true);
        if (canvas == null) { Debug.LogError("ARMenuSetup: no Canvas found"); return; }

        for (int i = 0; i < pairs.GetLength(0); i++)
        {
            Transform bt = canvas.transform.Find(pairs[i, 0]);
            Transform pt = canvas.transform.Find(pairs[i, 1]);
            if (bt == null || pt == null) { Debug.LogWarning($"ARMenuSetup: missing {pairs[i, 0]} or {pairs[i, 1]}"); continue; }

            Button b = bt.GetComponent<Button>();
            if (b == null) continue;

            // Switch off the OnClick entries set in the Inspector, so only this script controls the panels
            for (int n = 0; n < b.onClick.GetPersistentEventCount(); n++)
                b.onClick.SetPersistentListenerState(n, UnityEventCallState.Off);

            panels[b] = pt.gameObject;
            pt.gameObject.SetActive(false);
            Button captured = b;
            b.onClick.AddListener(() => OnButton(captured, "normal click"));
        }
        Debug.Log("ARMenuSetup: wired " + panels.Count + " buttons");
    }

    void OnEnable()
    {
        // Event camera: without it, taps never hit a world-space canvas
        var camManager = FindFirstObjectByType<ARCameraManager>();
        if (canvas != null && camManager != null)
            canvas.worldCamera = camManager.GetComponent<Camera>();
        Debug.Log("ARMenuSetup: event camera = " + (canvas != null && canvas.worldCamera != null ? canvas.worldCamera.name : "NONE"));

        if (video == null) { Debug.LogError("ARMenuSetup: no VideoPlayer found"); return; }
        video.errorReceived += OnVideoError;
        video.prepareCompleted += OnVideoPrepared;
        video.Prepare();
        Debug.Log("ARMenuSetup: video preparing...");
    }

    void OnDisable()
    {
        if (video == null) return;
        video.errorReceived -= OnVideoError;
        video.prepareCompleted -= OnVideoPrepared;
        video.Stop();
    }

    void OnButton(Button b, string how)
    {
        lastClickFrame = Time.frameCount;
        GameObject panel = panels[b];
        bool open = !panel.activeSelf;                       // tap again to close

        foreach (var p in panels.Values) p.SetActive(false); // only one panel at a time
        panel.SetActive(open);

        Debug.Log($"ARMenuSetup: {b.name} pressed ({how}) -> {panel.name} {(open ? "OPEN" : "closed")}, " +
                  $"panel world pos {panel.transform.position}");
    }

    // Fallback: if the normal UI click did not fire on a tap, find the button under the finger ourselves
    void Update()
    {
        var ts = Touchscreen.current;
        if (ts == null || EventSystem.current == null) return;
        var t = ts.primaryTouch;

        if (t.press.wasPressedThisFrame) { pressing = true; pressPos = lastPos = t.position.ReadValue(); }
        else if (t.press.isPressed) lastPos = t.position.ReadValue();

        if (!t.press.wasReleasedThisFrame || !pressing) return;
        pressing = false;

        if ((lastPos - pressPos).magnitude > 60f) return;                       // a drag, not a tap
        if (Mathf.Abs(Time.frameCount - lastClickFrame) <= 1) return;           // normal click already handled it

        hits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = lastPos }, hits);
        foreach (var h in hits)
        {
            Button b = h.gameObject.GetComponentInParent<Button>();
            if (b != null && panels.ContainsKey(b)) { OnButton(b, "FALLBACK - normal click did not arrive"); return; }
        }
    }

    void OnVideoPrepared(VideoPlayer vp)
    {
        Debug.Log($"ARMenuSetup: video prepared {vp.width}x{vp.height}, playing");
        vp.Play();
    }

    void OnVideoError(VideoPlayer vp, string message)
    {
        Debug.LogError("ARMenuSetup: VideoPlayer error: " + message);
    }
}