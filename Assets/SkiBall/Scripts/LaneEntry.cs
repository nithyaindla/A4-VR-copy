using UnityEngine;

namespace SkiBall
{
    /// <summary>Trigger at the start of the lane: a ball passing it uses up one of the player's balls.</summary>
    public class LaneEntry : MonoBehaviour
    {
        void OnTriggerEnter(Collider other)
        {
            var ball = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<SkiBallBall>() : null;
            if (ball != null && !ball.held && ball.game != null) ball.game.CountThrow(ball);
        }

        void OnTriggerExit(Collider other)
        {
            // Also count a ball that was released while already inside the trigger.
            OnTriggerEnter(other);
        }
    }
}
