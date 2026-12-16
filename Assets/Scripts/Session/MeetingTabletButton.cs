using UnityEngine;
using Oculus.Interaction;

public class MeetingTabletButton : MonoBehaviour
{
    public enum TabletButtonAction
    {
        InviteGuest,
        RemoveGuest,
        ToggleLock
    }

    [Header("Action")]
    public TabletButtonAction actionType;
    public MeetingTabletUI targetTabletUI;

    [Header("Visual Feedback")]
    public Transform buttonVisual;
    public Vector3 pressOffset = new Vector3(0, -0.004f, 0);

    private Vector3 _initialLocalPos;
    private bool _isPressed = false;
    private float _cooldown = 0f;
    private IPointableElement _pointableElement;

    private void Awake()
    {
        if (buttonVisual == null) buttonVisual = transform;
        _initialLocalPos = buttonVisual.localPosition;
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
            TriggerAction();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.transform.IsChildOf(transform.root)) return;
        // Ignore loose props (markers, eraser, notepad...): only hands/controllers should press tablet buttons.
        if (other.GetComponentInParent<PassableObject>() != null) return;
        TriggerAction();
    }

    private void Update()
    {
        if (_cooldown > 0f) _cooldown -= Time.deltaTime;

        Vector3 target = _isPressed ? (_initialLocalPos + pressOffset) : _initialLocalPos;
        buttonVisual.localPosition = Vector3.Lerp(buttonVisual.localPosition, target, Time.deltaTime * 12f);

        if (_isPressed && _cooldown <= 0.15f)
        {
            _isPressed = false;
        }
    }

    public void TriggerAction()
    {
        if (_cooldown > 0f) return;
        _cooldown = 0.35f;
        _isPressed = true;

        if (targetTabletUI == null) targetTabletUI = GetComponentInParent<MeetingTabletUI>();
        if (targetTabletUI == null) return;

        switch (actionType)
        {
            case TabletButtonAction.InviteGuest:
                targetTabletUI.OnClickInvite();
                break;
            case TabletButtonAction.RemoveGuest:
                targetTabletUI.OnClickRemoveLastGuest();
                break;
            case TabletButtonAction.ToggleLock:
                targetTabletUI.OnClickToggleLock();
                break;
        }
    }
}
