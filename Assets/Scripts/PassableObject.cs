using UnityEngine;
using Oculus.Interaction;

[RequireComponent(typeof(Grabbable))]
[RequireComponent(typeof(Rigidbody))]
public class PassableObject : MonoBehaviour
{
    [Header("Floor & Recovery Settings")]
    [Tooltip("Floor Y position for recovery if ever dropped out of the world.")]
    public float floorY = 0.05f;

    [Tooltip("Out-of-bounds threshold. Only resets if fallen below the room floor entirely.")]
    public float voidThresholdY = -4.0f;

    [Tooltip("Fallback reset position if object gets thrown completely outside the room.")]
    public Vector3 tableCenter = new Vector3(0, 0.85f, 0);

    [Header("Visual Feedback")]
    public Renderer targetRenderer;
    public Color hoverTint = new Color(0.4f, 0.8f, 1.0f);
    public Color grabTint = new Color(0.2f, 0.9f, 0.5f);

    private Color _originalColor;
    private Material _mat;
    private Grabbable _grabbable;
    private Rigidbody _rb;
    private BoxCollider _boxCollider;

    // Tracks which specific hand/controller is currently holding the object
    private int _currentInteractorId = -1;

    private void Awake()
    {
        _grabbable = GetComponent<Grabbable>();
        _rb = GetComponent<Rigidbody>();
        _boxCollider = GetComponent<BoxCollider>();

        // 1. Ensure solid physics so it collides with table and floor (NOT a trigger)
        if (_boxCollider != null && _boxCollider.isTrigger)
        {
            _boxCollider.isTrigger = false;
        }

        // 2. Ensure gravity & continuous collision detection to prevent tunneling through table
        if (_rb != null)
        {
            _rb.useGravity = true;
            _rb.isKinematic = false;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        // 3. Setup Renderer & Material
        if (targetRenderer == null)
        {
            targetRenderer = GetComponentInChildren<Renderer>();
        }

        if (targetRenderer != null)
        {
            // If the material is missing or using incompatible Standard shader (pink in URP), load MeetingPropMat
            Material currentMat = targetRenderer.sharedMaterial;
            if (currentMat == null || currentMat.shader == null || currentMat.shader.name == "Standard" || currentMat.shader.name.Contains("InternalErrorShader"))
            {
                Material fixedMat = Resources.Load<Material>("MeetingPropMat");
                if (fixedMat == null)
                {
                    // Fallback to finding URP Lit shader directly
                    Shader urpShader = Shader.Find("Universal Render Pipeline/Lit");
                    if (urpShader != null)
                    {
                        fixedMat = new Material(urpShader);
                        fixedMat.SetColor("_BaseColor", new Color(0.15f, 0.55f, 0.82f));
                    }
                }

                if (fixedMat != null)
                {
                    targetRenderer.material = fixedMat;
                }
            }

            _mat = targetRenderer.material;
            _originalColor = _mat.HasProperty("_BaseColor") ? _mat.GetColor("_BaseColor") : _mat.color;
        }
    }

    private void OnEnable()
    {
        if (_grabbable != null)
        {
            _grabbable.WhenPointerEventRaised += HandlePointerEvent;
        }
    }

    private void OnDisable()
    {
        if (_grabbable != null)
        {
            _grabbable.WhenPointerEventRaised -= HandlePointerEvent;
        }
    }

    private void HandlePointerEvent(PointerEvent evt)
    {
        switch (evt.Type)
        {
            case PointerEventType.Hover:
                if (_currentInteractorId == -1)
                {
                    SetColor(hoverTint);
                }
                break;

            case PointerEventType.Unhover:
                if (_currentInteractorId == -1)
                {
                    SetColor(_originalColor);
                }
                break;

            case PointerEventType.Select:
                // Two-handed handover logic: track new owner ID cleanly
                _currentInteractorId = evt.Identifier;
                SetColor(grabTint);
                break;

            case PointerEventType.Unselect:
                // When passing between hands, ensure only the releasing hand triggers drop
                if (evt.Identifier == _currentInteractorId)
                {
                    _currentInteractorId = -1;
                    SetColor(_originalColor);
                }
                break;
        }
    }

    private void SetColor(Color c)
    {
        if (_mat != null)
        {
            if (_mat.HasProperty("_BaseColor"))
                _mat.SetColor("_BaseColor", c);
            else
                _mat.color = c;
        }
    }

    private void Update()
    {
        // When dropped, physics lets the object land on the floor or table naturally.
        // It stays on the ground!
        // ONLY recover if it falls completely into the void below the room floor:
        if (transform.position.y < voidThresholdY)
        {
            RecoverToFloor();
        }
        else if (transform.position.magnitude > 20f)
        {
            // If somehow thrown 20 meters outside the building
            RespawnToTable();
        }
    }

    /// <summary>
    /// Recovers the object to rest on the floor at its current XZ position.
    /// Does NOT teleport back to the table when dropped on the floor.
    /// </summary>
    public void RecoverToFloor()
    {
        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }

        Vector3 pos = transform.position;
        pos.y = floorY;
        // Keep within room bounds (-3.8m to 3.8m X, -5.8m to 5.8m Z)
        pos.x = Mathf.Clamp(pos.x, -3.8f, 3.8f);
        pos.z = Mathf.Clamp(pos.z, -5.8f, 5.8f);
        transform.position = pos;
        transform.rotation = Quaternion.identity;
    }

    /// <summary>
    /// Respawns the object onto the table center (only as an emergency fallback).
    /// </summary>
    public void RespawnToTable()
    {
        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
        }

        transform.position = tableCenter;
        transform.rotation = Quaternion.identity;
    }
}
