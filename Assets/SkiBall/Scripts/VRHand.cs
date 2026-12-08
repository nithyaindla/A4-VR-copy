using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace SkiBall
{
    /// <summary>
    /// One tracked controller. Hold GRIP (or TRIGGER) near a ball to pick it up, let go to throw/roll it.
    /// Throw velocity is the hand's average velocity over the last few frames.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class VRHand : MonoBehaviour
    {
        public bool isLeft;
        public Renderer visual;
        public SkiBallGame game;
        public float grabRadius = 0.1f;
        public float throwBoost = 1.3f;   // a little help so gentle rolls still reach the target

        InputAction grabAction, trackedAction;
        SkiBallBall heldBall;
        Color baseColor;

        const int Hist = 6;
        readonly Vector3[] posHist = new Vector3[Hist];
        readonly float[] timeHist = new float[Hist];
        int histCount, histIdx;

        public bool Tracked { get; private set; }

        void Awake()
        {
            string h = isLeft ? "{LeftHand}" : "{RightHand}";

            var tpd = gameObject.AddComponent<TrackedPoseDriver>();
            tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            tpd.positionInput = new InputActionProperty(new InputAction("Pos", InputActionType.Value, $"<XRController>{h}/devicePosition", expectedControlType: "Vector3"));
            tpd.rotationInput = new InputActionProperty(new InputAction("Rot", InputActionType.Value, $"<XRController>{h}/deviceRotation", expectedControlType: "Quaternion"));
            tpd.trackingStateInput = new InputActionProperty(new InputAction("State", InputActionType.Value, $"<XRController>{h}/trackingState", expectedControlType: "Integer"));

            grabAction = new InputAction("Grab", InputActionType.Value, expectedControlType: "Axis");
            grabAction.AddBinding($"<XRController>{h}/grip");
            grabAction.AddBinding($"<XRController>{h}/trigger");
            grabAction.Enable();

            trackedAction = new InputAction("Tracked", InputActionType.Button, $"<XRController>{h}/isTracked");
            trackedAction.Enable();

            if (visual) baseColor = visual.material.color;
        }

        void OnDestroy()
        {
            grabAction?.Dispose();
            trackedAction?.Dispose();
        }

        void Update()
        {
            Tracked = trackedAction.IsPressed();
            if (visual) visual.enabled = Tracked;

            // velocity history
            posHist[histIdx] = transform.position;
            timeHist[histIdx] = Time.time;
            histIdx = (histIdx + 1) % Hist;
            histCount = Mathf.Min(histCount + 1, Hist);

            // Read the strongest of grip / trigger.
            float grab = 0;
            foreach (var c in grabAction.controls) grab = Mathf.Max(grab, ((UnityEngine.InputSystem.Controls.AxisControl)c).ReadValue());
            bool wantsHold = grab > 0.55f;
            bool wantsRelease = grab < 0.35f;

            if (heldBall == null && wantsHold && Tracked) TryGrab();
            else if (heldBall != null && (wantsRelease || !Tracked)) Release();

            if (visual) visual.material.color = heldBall ? new Color(0.5f, 1f, 0.5f) : (wantsHold ? baseColor * 0.8f : baseColor);
        }

        void TryGrab()
        {
            if (game == null || !game.CanGrab) return;
            SkiBallBall best = null;
            float bestDist = grabRadius;
            foreach (var b in game.balls)
            {
                if (b.held) continue;
                float d = Vector3.Distance(b.transform.position, transform.position);
                if (d < bestDist) { bestDist = d; best = b; }
            }
            if (best == null) return;
            // Grabbing a ball back out of the lane before it's resolved isn't allowed.
            if (best.counted) return;
            heldBall = best;
            best.OnGrabbed(transform);
            Buzz(0.3f, 0.05f);
        }

        void Release()
        {
            Vector3 v = Velocity() * throwBoost;
            var b = heldBall;
            heldBall = null;
            b.OnReleased(v, Vector3.zero);
            Buzz(0.15f, 0.03f);
        }

        Vector3 Velocity()
        {
            if (histCount < 2) return Vector3.zero;
            int newest = (histIdx - 1 + Hist) % Hist;
            int oldest = histCount < Hist ? 0 : histIdx;
            float dt = timeHist[newest] - timeHist[oldest];
            return dt > 1e-4f ? (posHist[newest] - posHist[oldest]) / dt : Vector3.zero;
        }

        public void Buzz(float amplitude, float duration)
        {
            var dev = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(isLeft ? UnityEngine.XR.XRNode.LeftHand : UnityEngine.XR.XRNode.RightHand);
            if (dev.isValid) dev.SendHapticImpulse(0, amplitude, duration);
        }
    }
}
