using UnityEngine;

// Invisible area inside the goal. Tells the GameManager when the ball enters.
public class GoalZone : MonoBehaviour
{
    public GameManager game;
    public bool redScores;   // if checked, a ball in this goal counts for red

    void OnTriggerEnter(Collider other)
    {
        // Ignore players, only the ball counts
        if (other.attachedRigidbody == game.ball) game.GoalScored(redScores);
    }
}
