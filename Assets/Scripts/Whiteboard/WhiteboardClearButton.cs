using UnityEngine;
using Oculus.Interaction;

public class WhiteboardClearButton : MonoBehaviour
{
    [Header("Target Whiteboard")]
    public WhiteboardCanvas targetCanvas;

    [Header("Visual Press Animation")]
    public Transform buttonPiston;
    public Vector3 pressedLocalOffset = new Vector3(0, 0, 0.015f);
    public float returnSpeed = 10f;

    [Header("Sound")]
    public AudioSource clickAudio;

    private Vector3 _initialLocalPos;
    private bool _isPressed = false;
    private float _pressCooldown = 0f;
    private IPointableElement _pointableElement;

    private void Awake()
    {
        if (buttonPiston != null)
        {
            _initialLocalPos = buttonPiston.localPosition;
        }
        else
        {
            _initialLocalPos = transform.localPosition;
            buttonPiston = transform;
        }
    }

    private void OnEnable()
    {
        _pointableElement = GetComponent<IPointableElement>();
        if (_pointableElement != null)
        {
            _pointableElement.WhenPointerEventRaised += HandlePointerEvent;
        }
    }

    private void OnDisable()
    {
        if (_pointableElement != null)
        {
            _pointableElement.WhenPointerEventRaised -= HandlePointerEvent;
        }
    }

    private void HandlePointerEvent(PointerEvent evt)
    {
        if (evt.Type == PointerEventType.Select)
        {
            PressButton();
        }
    }

    private void Update()
    {
        if (_pressCooldown > 0f)
        {
            _pressCooldown -= Time.deltaTime;
        }

        // Animate button back to resting position
        if (buttonPiston != null)
        {
            Vector3 target = _isPressed ? (_initialLocalPos + pressedLocalOffset) : _initialLocalPos;
            buttonPiston.localPosition = Vector3.Lerp(buttonPiston.localPosition, target, Time.deltaTime * returnSpeed);
        }

        if (_isPressed && _pressCooldown <= 0.15f)
        {
            _isPressed = false;
        }

        CheckKeyboardInput();
    }

    private void CheckKeyboardInput()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null)
        {
            if (kb.cKey.wasPressedThisFrame ||
                kb.deleteKey.wasPressedThisFrame ||
                kb.backspaceKey.wasPressedThisFrame)
            {
                PressButton();
                return;
            }
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        try
        {
            if (Input.GetKeyDown(KeyCode.C) ||
                Input.GetKeyDown(KeyCode.Delete) ||
                Input.GetKeyDown(KeyCode.Backspace))
            {
                PressButton();
            }
        }
        catch { }
#endif
    }

    public void PressButton()
    {
        if (_pressCooldown > 0f) return;
        _pressCooldown = 0.35f;
        _isPressed = true;

        if (targetCanvas != null)
        {
            targetCanvas.Clear();
        }
        else
        {
            WhiteboardCanvas canvas = GetComponentInParent<WhiteboardCanvas>();
            if (canvas == null) canvas = FindFirstObjectByType<WhiteboardCanvas>();
            if (canvas != null) canvas.Clear();
        }

        if (clickAudio != null)
        {
            clickAudio.Play();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        PressButton();
    }
}
