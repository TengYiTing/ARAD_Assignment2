using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// Put this on the XR Origin, next to the AR Tracked Image Manager.
/// Spawns the menu when the QR image is first tracked and keeps it on top of the code.
[RequireComponent(typeof(ARTrackedImageManager))]
public class QRImageAnchor : MonoBehaviour
{
    [SerializeField] GameObject menuPrefab;                              // ARMenu
    [SerializeField] float scale = 0.1f;                                 // ARMenu is ~1.9 m wide at scale 1
    [SerializeField] Vector3 worldOffset = new Vector3(0f, 0.1f, 0f);    // above the code, in world space
    [SerializeField] bool faceCamera = true;                             // turn toward the user (upright only)
    [SerializeField] float followSpeed = 20f;                            // higher = snappier, 0 = no smoothing
    [SerializeField] float hideDelay = 1.5f;                             // seconds to keep showing after tracking is lost

    ARTrackedImageManager manager;
    Camera cam;
    readonly Dictionary<TrackableId, GameObject> menus = new Dictionary<TrackableId, GameObject>();
    readonly Dictionary<TrackableId, float> lastTracked = new Dictionary<TrackableId, float>();

    void Awake()
    {
        manager = GetComponent<ARTrackedImageManager>();
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;

        foreach (ARTrackedImage image in manager.trackables)
        {
            bool tracked = image.trackingState == TrackingState.Tracking;

            if (!menus.TryGetValue(image.trackableId, out GameObject menu))
            {
                if (!tracked) continue;                 // wait until it is really tracked
                menu = Instantiate(menuPrefab);         // NOT a child, so the image's tilt isn't inherited
                menu.transform.localScale = Vector3.one * scale;
                menu.transform.position = Target(image);
                menus[image.trackableId] = menu;

                var canvas = menu.GetComponentInChildren<Canvas>();
                if (canvas != null && cam != null) canvas.worldCamera = cam;
                Debug.Log("QR image tracked: " + image.referenceImage.name + " at " + menu.transform.position);
            }

            if (tracked) lastTracked[image.trackableId] = Time.time;

            // Stay visible while tracking is only briefly lost (Limited), hide after hideDelay
            bool visible = tracked ||
                           (lastTracked.TryGetValue(image.trackableId, out float t) && Time.time - t < hideDelay);
            if (menu.activeSelf != visible) menu.SetActive(visible);

            // Only move the menu when the image is actually tracked; otherwise hold its last position
            if (!tracked) continue;

            Vector3 target = Target(image);
            menu.transform.position = followSpeed > 0f
                ? Vector3.Lerp(menu.transform.position, target, 1f - Mathf.Exp(-followSpeed * Time.deltaTime))
                : target;

            // Face the user, staying upright
            if (faceCamera && cam != null)
            {
                Vector3 d = menu.transform.position - cam.transform.position;
                d.y = 0f;
                if (d.sqrMagnitude > 0.0001f)
                    menu.transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
            }
        }
    }

    Vector3 Target(ARTrackedImage image) => image.transform.position + worldOffset;
}