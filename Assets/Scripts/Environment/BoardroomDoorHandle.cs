using UnityEngine;
using Oculus.Interaction;

public class BoardroomDoorHandle : MonoBehaviour
{
    [Tooltip("Target BoardroomDoor script to toggle when interacted with.")]
    public BoardroomDoor targetDoor;

    private IPointableElement _pointableElement;

    private void Awake()
    {
        if (targetDoor == null)
        {
            targetDoor = GetComponentInParent<BoardroomDoor>();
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
            if (targetDoor != null) targetDoor.OnHandleInteracted();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Ignore door parts themselves
        if (other.transform.IsChildOf(transform.root)) return;

        if (targetDoor != null)
        {
            targetDoor.OnHandleInteracted();
        }
    }
}
