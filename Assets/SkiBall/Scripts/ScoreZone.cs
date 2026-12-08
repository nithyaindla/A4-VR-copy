using UnityEngine;

namespace SkiBall
{
    /// <summary>Trigger inside a cup (or the gutter). Awards points to a counted ball that lands in it.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ScoreZone : MonoBehaviour
    {
        public int points = 10;
        public bool requireSettled = true;  // cups: the ball must actually sit inside, not just fly over
        public float ballRadius = 0.04f;
        public float cupRadius;

        void OnTriggerStay(Collider other)
        {
            var ball = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<SkiBallBall>() : null;
            if (ball == null || ball.held || ball.game == null) return;
            if (!Contains(ball.transform.position)) return;
            if (ball.counted) ball.game.Resolve(ball, points, transform.position);
            else ball.game.ReturnToTray(ball, ball.game.balls.IndexOf(ball)); // tossed in without using the lane
        }

        /// <summary>True if a ball centred at worldPos counts as "in" this zone.</summary>
        public bool Contains(Vector3 worldPos)
        {
            var box = GetComponent<BoxCollider>();
            Vector3 l = transform.InverseTransformPoint(worldPos) - box.center;
            Vector3 h = box.size * 0.5f;
            if (Mathf.Abs(l.x) > h.x || Mathf.Abs(l.y) > h.y || Mathf.Abs(l.z) > h.z) return false;
            if (!requireSettled) return true;
            // Cup: centre must be low inside the cup (resting on the board) and within the wall.
            Vector3 cupLocal = transform.parent.InverseTransformPoint(worldPos);
            float radial = new Vector2(cupLocal.x, cupLocal.z).magnitude;
            return cupLocal.y < ballRadius + 0.02f && radial < cupRadius;
        }
    }
}
