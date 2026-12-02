using UnityEngine;

public class SimulatorSanityCheck : MonoBehaviour
{
    [Header("Sanity Check Settings")]
    [Tooltip("Logs continuously while grip is held, rather than just on down press.")]
    public bool logHoldStates = false;

    void Update()
    {
        // Meta SDK usually handles hands and controllers via OVRInput.
        // We check if ANY controller (Touch, Hands, etc.) is connected.
        bool leftConnected = OVRInput.IsControllerConnected(OVRInput.Controller.LTouch);
        bool rightConnected = OVRInput.IsControllerConnected(OVRInput.Controller.RTouch);

        if (!leftConnected && !rightConnected)
        {
            // Optional: Log once when disconnected to avoid spam, but for simplicity we omit spamming here.
            return;
        }

        // --- LEFT CONTROLLER ---
        if (leftConnected)
        {
            if (OVRInput.GetDown(OVRInput.Button.PrimaryHandTrigger, OVRInput.Controller.LTouch))
                Debug.Log("🟢 [Simulator Sanity] Left GRIP pressed!");
            
            if (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.LTouch))
                Debug.Log("🟢 [Simulator Sanity] Left PINCH / INDEX TRIGGER pressed!");

            if (OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.LTouch))
                Debug.Log("🟢 [Simulator Sanity] Left THUMBSTICK clicked!");
                
            if (OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.LTouch)) // X Button
                Debug.Log("🟢 [Simulator Sanity] Left X Button pressed!");
        }

        // --- RIGHT CONTROLLER ---
        if (rightConnected)
        {
            if (OVRInput.GetDown(OVRInput.Button.PrimaryHandTrigger, OVRInput.Controller.RTouch))
                Debug.Log("🔵 [Simulator Sanity] Right GRIP pressed!");
            
            if (OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch))
                Debug.Log("🔵 [Simulator Sanity] Right PINCH / INDEX TRIGGER pressed!");

            if (OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.RTouch))
                Debug.Log("🔵 [Simulator Sanity] Right THUMBSTICK clicked!");
                
            if (OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch)) // A Button
                Debug.Log("🔵 [Simulator Sanity] Right A Button pressed!");
        }
    }
}
