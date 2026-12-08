using UnityEngine;

namespace SkiBall
{
    [RequireComponent(typeof(Rigidbody))]
    public class SkiBallBall : MonoBehaviour
    {
        [HideInInspector] public SkiBallGame game;
        [HideInInspector] public bool held;
        [HideInInspector] public bool counted;   // rolled onto the lane this throw

        public Rigidbody Body { get; private set; }
        float idleTime, playTime;

        void Awake() { Body = GetComponent<Rigidbody>(); }

        public void ResetState()
        {
            counted = false;
            held = false;
            idleTime = 0;
            playTime = 0;
        }

        public void Teleport(Vector3 pos)
        {
            if (Body == null) Body = GetComponent<Rigidbody>();
            transform.SetParent(game != null ? game.setup.transform : null, true);
            Body.isKinematic = false;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.position = pos;
            transform.position = pos;
        }

        public void OnGrabbed(Transform hand)
        {
            held = true;
            idleTime = 0;
            Body.isKinematic = true;
            transform.SetParent(hand, true);
        }

        public void OnReleased(Vector3 velocity, Vector3 angular)
        {
            held = false;
            idleTime = 0;
            transform.SetParent(game.setup.transform, true);
            Body.isKinematic = false;
            Body.linearVelocity = velocity;
            Body.angularVelocity = angular;
        }

        void Update()
        {
            if (held || game == null) return;
            Vector3 p = transform.position;

            // Fell out of the world.
            if (p.y < -1f) { Finish(); return; }

            bool slow = Body.linearVelocity.sqrMagnitude < 0.03f * 0.03f;
            idleTime = slow ? idleTime + Time.deltaTime : 0;

            if (counted)
            {
                // Stopped somewhere without scoring (e.g. rolled back down the lane).
                playTime += Time.deltaTime;
                if (idleTime > 2.5f || playTime > 12f) Finish();
            }
            else if (!game.InTray(p))
            {
                // Dropped on the floor or left lying around: put it back (doesn't use up a ball).
                if (p.y < 0.3f || idleTime > 3f) game.ReturnToTray(this, game.balls.IndexOf(this));
            }
        }

        void Finish()
        {
            if (counted) game.Resolve(this, 0, transform.position);
            else game.ReturnToTray(this, game.balls.IndexOf(this));
        }
    }
}
