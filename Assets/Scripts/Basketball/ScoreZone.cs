using UnityEngine;

public class ScoreZone : MonoBehaviour
{
    [SerializeField] private BasketballCourt court;

    private void OnTriggerEnter(Collider other)
    {
        Ball ball = other.GetComponent<Ball>();
        if (ball == null || ball.State == Ball.BallState.Held)
            return;

        if (ball.Rb.linearVelocity.y > 0f)
        {
            ball.MarkPassedUpThroughHoop();
            return;
        }

        if (ball.LastShooter == null || ball.PassedUpThroughHoop)
            return;

        court.OnScored();
    }
}