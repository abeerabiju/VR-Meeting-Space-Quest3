using UnityEngine;
using Oculus.Interaction;

public class BoardroomDoor : MonoBehaviour
{
    [Header("Door Structure")]
    [Tooltip("Pivot transform at the hinge that rotates.")]
    public Transform doorHinge;

    [Tooltip("Inside room handle lever.")]
    public Transform handleInside;

    [Tooltip("Outside hallway handle lever.")]
    public Transform handleOutside;

    [Header("Angles & Speeds")]
    [Tooltip("Hinge Y-angle when fully closed (degrees).")]
    public float closedAngle = 0f;

    [Tooltip("Hinge Y-angle when fully open (degrees, positive opens outward into hallway).")]
    public float openAngle = 85f;

    [Tooltip("Speed of door opening/closing.")]
    public float swingSpeed = 3.5f;

    [Tooltip("Max lever rotation when pressed (degrees).")]
    public float handlePressAngle = 25f;

    [Header("Current State")]
    public bool isOpen = false;

    [Header("Audio")]
    public AudioSource audioSource;

    private float _currentHingeAngle = 0f;
    private float _angleVelocity = 0f;
    private float _handleDepression = 0f;
    private float _interactionCooldown = 0f;
    private bool _wasOpenLastFrame = false;

    private void Awake()
    {
        if (doorHinge == null) doorHinge = transform;
        _currentHingeAngle = closedAngle;
        doorHinge.localRotation = Quaternion.Euler(0, _currentHingeAngle, 0);

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1.0f; // Full 3D spatial audio
            audioSource.minDistance = 0.5f;
            audioSource.maxDistance = 12f;
            audioSource.rolloffMode = AudioRolloffMode.Linear;
        }
    }

    private void Start()
    {
        _wasOpenLastFrame = isOpen;
    }

    private void Update()
    {
        if (_interactionCooldown > 0f)
        {
            _interactionCooldown -= Time.deltaTime;
        }

        // Animate Hinge Angle smoothly
        float targetAngle = isOpen ? openAngle : closedAngle;
        _currentHingeAngle = Mathf.SmoothDampAngle(_currentHingeAngle, targetAngle, ref _angleVelocity, 0.25f / swingSpeed);
        doorHinge.localRotation = Quaternion.Euler(0, _currentHingeAngle, 0);

        // Detect latch closure click
        if (_wasOpenLastFrame && !isOpen && Mathf.Abs(_currentHingeAngle - closedAngle) < 1.0f)
        {
            PlayLatchSound(0.9f);
            _wasOpenLastFrame = false;
        }

        // Animate Handle spring return
        if (_handleDepression > 0.01f)
        {
            _handleDepression = Mathf.Lerp(_handleDepression, 0f, Time.deltaTime * 12f);
        }
        else
        {
            _handleDepression = 0f;
        }

        ApplyHandleRotation(_handleDepression);
    }

    private void ApplyHandleRotation(float depression)
    {
        float angle = depression * handlePressAngle;
        if (handleInside != null)
        {
            handleInside.localRotation = Quaternion.Euler(0, 0, -angle);
        }
        if (handleOutside != null)
        {
            handleOutside.localRotation = Quaternion.Euler(0, 0, angle);
        }
    }

    public void OnHandleInteracted()
    {
        if (_interactionCooldown > 0f) return;
        _interactionCooldown = 0.4f;

        // Animate handle click
        _handleDepression = 1.0f;
        ApplyHandleRotation(1.0f);

        // Toggle door state
        isOpen = !isOpen;

        if (isOpen)
        {
            PlayLatchSound(1.15f);
            _wasOpenLastFrame = true;
        }
        else
        {
            PlayLatchSound(1.0f);
        }
    }

    public void OpenDoor()
    {
        if (!isOpen)
        {
            isOpen = true;
            _wasOpenLastFrame = true;
            PlayLatchSound(1.15f);
        }
    }

    public void CloseDoor()
    {
        if (isOpen)
        {
            isOpen = false;
            PlayLatchSound(1.0f);
        }
    }

    private void PlayLatchSound(float pitch)
    {
        if (audioSource == null) return;
        audioSource.pitch = pitch;
        audioSource.PlayOneShot(GetProceduralLatchClip());
    }

    private static AudioClip _cachedLatchClip;
    private static AudioClip GetProceduralLatchClip()
    {
        if (_cachedLatchClip != null) return _cachedLatchClip;

        int sampleRate = 44100;
        float duration = 0.08f;
        int sampleCount = (int)(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float env = Mathf.Exp(-t * 90f);
            // Click pop sound + mechanical metallic snap
            float tone1 = Mathf.Sin(2f * Mathf.PI * 680f * t);
            float tone2 = Mathf.Sin(2f * Mathf.PI * 1420f * t) * 0.5f;
            float noise = (Random.value * 2f - 1f) * 0.15f;
            samples[i] = (tone1 + tone2 + noise) * env * 0.35f;
        }

        _cachedLatchClip = AudioClip.Create("DoorLatchClick", sampleCount, 1, sampleRate, false);
        _cachedLatchClip.SetData(samples, 0);
        return _cachedLatchClip;
    }
}
