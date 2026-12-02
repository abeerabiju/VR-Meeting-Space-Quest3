using UnityEngine;
using Oculus.Interaction;

[RequireComponent(typeof(Grabbable))]
[RequireComponent(typeof(Rigidbody))]
public class WhiteboardPen : MonoBehaviour
{
    [Header("Marker Settings")]
    public Color inkColor = new Color(0.12f, 0.28f, 0.75f, 1f); // Classic Blue
    public float inkRadius = 0.006f;
    public bool isEraser = false;

    [Header("Tip Alignment")]
    [Tooltip("Transform representing the writing tip of the marker")]
    public Transform penTip;
    public float rayDistance = 0.025f;

    [Header("Audio & Haptics")]
    public AudioSource squeakAudio;

    private WhiteboardCanvas _currentCanvas;
    private Vector2 _lastUV;
    private bool _isTouching = false;
    private Grabbable _grabbable;

    private void Awake()
    {
        _grabbable = GetComponent<Grabbable>();
        if (penTip == null)
        {
            Transform tip = transform.Find("PenTip");
            penTip = tip != null ? tip : transform;
        }
    }

    private void Update()
    {
        Vector3 tipPos = penTip != null ? penTip.position : transform.position;
        Vector3 tipDir = penTip != null ? penTip.forward : transform.forward;

        // Perform raycast from tip slightly behind to slightly ahead
        Ray ray = new Ray(tipPos - tipDir * 0.01f, tipDir);
        if (Physics.Raycast(ray, out RaycastHit hit, rayDistance + 0.015f))
        {
            WhiteboardCanvas canvas = hit.collider.GetComponent<WhiteboardCanvas>();
            if (canvas == null)
            {
                canvas = hit.collider.GetComponentInParent<WhiteboardCanvas>();
            }

            if (canvas != null)
            {
                Vector2 uv = hit.textureCoord;

                if (!_isTouching || _currentCanvas != canvas)
                {
                    _isTouching = true;
                    _currentCanvas = canvas;
                    _lastUV = uv;

                    if (isEraser)
                    {
                        canvas.DrawCircle(uv, new Color(0.96f, 0.96f, 0.96f, 1f), inkRadius * 3.5f);
                    }
                    else
                    {
                        canvas.DrawCircle(uv, inkColor, inkRadius);
                    }

                    if (squeakAudio != null && !squeakAudio.isPlaying)
                    {
                        squeakAudio.Play();
                    }
                }
                else
                {
                    // Draw continuous interpolated line to prevent gaps when waving hand fast
                    if (isEraser)
                    {
                        canvas.DrawLine(_lastUV, uv, new Color(0.96f, 0.96f, 0.96f, 1f), inkRadius * 3.5f);
                    }
                    else
                    {
                        canvas.DrawLine(_lastUV, uv, inkColor, inkRadius);
                    }
                    _lastUV = uv;
                }
                return;
            }
        }

        // Lifted off whiteboard
        if (_isTouching)
        {
            _isTouching = false;
            _currentCanvas = null;
            if (squeakAudio != null && squeakAudio.isPlaying)
            {
                squeakAudio.Stop();
            }
        }
    }
}
