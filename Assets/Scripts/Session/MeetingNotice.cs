using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows a short message floating in front of the user's eyes (e.g. "The host ended the meeting").
/// Created at runtime; no scene setup needed. Uses the OVRCameraRig center eye, falling back to Camera.main.
/// </summary>
public class MeetingNotice : MonoBehaviour
{
    private const float Distance = 1.2f;
    private const float HeightOffset = -0.15f;
    private const float FollowSpeed = 4f;

    private static MeetingNotice _instance;

    private Text _text;
    private Transform _head;
    private float _hideAt;

    public static void Show(string message, float seconds = 6f)
    {
        Debug.Log($"[MeetingNotice] {message}");
        if (_instance == null) _instance = Create();
        _instance.Display(message, seconds);
    }

    private static MeetingNotice Create()
    {
        var root = new GameObject("[MeetingNotice]");
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 100;
        var rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(900f, 220f);
        root.transform.localScale = Vector3.one * 0.001f; // 0.9 m x 0.22 m

        var background = new GameObject("Background").AddComponent<Image>();
        background.transform.SetParent(root.transform, false);
        background.color = new Color(0.05f, 0.05f, 0.08f, 0.85f);
        Stretch(background.rectTransform, 0f);

        var text = new GameObject("Text").AddComponent<Text>();
        text.transform.SetParent(root.transform, false);
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.font = font;
        text.fontSize = 42;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        Stretch(text.rectTransform, 24f);

        var notice = root.AddComponent<MeetingNotice>();
        notice._text = text;
        root.SetActive(false);
        return notice;
    }

    private static void Stretch(RectTransform rt, float padding)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
    }

    private void Display(string message, float seconds)
    {
        _text.text = message;
        _hideAt = Time.unscaledTime + seconds;
        gameObject.SetActive(true);
        _head = FindHead();
        SnapToHead(1f);
    }

    private void Update()
    {
        if (Time.unscaledTime >= _hideAt)
        {
            gameObject.SetActive(false);
            return;
        }
        if (_head == null) _head = FindHead();
        SnapToHead(Time.unscaledDeltaTime * FollowSpeed);
    }

    private void SnapToHead(float t)
    {
        if (_head == null) return;
        Vector3 forward = Vector3.ProjectOnPlane(_head.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
        forward.Normalize();
        Vector3 targetPos = _head.position + forward * Distance + Vector3.up * HeightOffset;
        Quaternion targetRot = Quaternion.LookRotation(forward, Vector3.up);
        transform.position = Vector3.Lerp(transform.position, targetPos, Mathf.Clamp01(t));
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Mathf.Clamp01(t));
    }

    private static Transform FindHead()
    {
        var rig = FindAnyObjectByType<OVRCameraRig>();
        if (rig != null && rig.centerEyeAnchor != null) return rig.centerEyeAnchor;
        return Camera.main != null ? Camera.main.transform : null;
    }
}
