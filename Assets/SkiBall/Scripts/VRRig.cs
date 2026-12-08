using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;

namespace SkiBall
{
    /// <summary>Head tracking + floor-level tracking origin. Falls back to a fixed desktop camera with no headset.</summary>
    public class VRRig : MonoBehaviour
    {
        public Transform head;
        public List<VRHand> hands = new List<VRHand>();
        TrackedPoseDriver headDriver;
        bool originSet;

        void Awake()
        {
            headDriver = head.gameObject.AddComponent<TrackedPoseDriver>();
            headDriver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            headDriver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            headDriver.positionInput = new InputActionProperty(new InputAction("HeadPos", InputActionType.Value, "<XRHMD>/centerEyePosition", expectedControlType: "Vector3"));
            headDriver.rotationInput = new InputActionProperty(new InputAction("HeadRot", InputActionType.Value, "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion"));
            headDriver.trackingStateInput = new InputActionProperty(new InputAction("HeadState", InputActionType.Value, "<XRHMD>/trackingState", expectedControlType: "Integer"));
        }

        void Start()
        {
            // No headset (plain Play in the editor): keep the fixed desktop camera.
            if (!XRSettings.isDeviceActive) headDriver.enabled = false;
        }

        void Update()
        {
            if (originSet) return;
            var subsystems = new List<XRInputSubsystem>();
            SubsystemManager.GetSubsystems(subsystems);
            foreach (var s in subsystems)
            {
                if (s.running && s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor))
                {
                    originSet = true;
                }
            }
        }
    }
}
