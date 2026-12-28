using System.Collections;
using TMPro;
using UnityEngine;

// Keeps the score and the timer, and shows them on the scoreboard.
// After a goal or when time runs out, puts everyone back in place after a short wait.
public class GameManager : MonoBehaviour
{
    public Rigidbody ball;
    public Rigidbody redPlayer;
    public Rigidbody bluePlayer;
    public TMP_Text scoreText;
    public TMP_Text timeText;

    public float matchDuration = 20f; // round length (seconds)
    public float resetDelay = 2f;     // wait before the reset after a goal or time-out (seconds)

    // Start positions change by up to this much every round (set to 0 to always start in the same place)
    public float ballRandomRange = 2f;       // farthest the ball can start from the center (units, x and z)
    public float playerRandomRange = 1f;     // farthest a player can start from its own spot (units, x and z)
    public float playerRandomAngle = 30f;    // largest random turn at the start (degrees)

    int redScore;
    int blueScore;
    float timeLeft;
    bool waitingForReset;

    Rigidbody[] bodies;
    Vector3[] startPositions;
    Quaternion[] startRotations;

    void Start()
    {
        // Remember where everything starts
        bodies = new Rigidbody[] { ball, redPlayer, bluePlayer };
        startPositions = new Vector3[bodies.Length];
        startRotations = new Quaternion[bodies.Length];

        for (int i = 0; i < bodies.Length; i++)
        {
            startPositions[i] = bodies[i].position;
            startRotations[i] = bodies[i].rotation;
        }

        UpdateScoreText();
        BeginRound();
    }

    // Every physics step: count down
    void FixedUpdate()
    {
        // Stop the clock during the wait
        if (waitingForReset) return;

        timeLeft = Mathf.Max(0f, timeLeft - Time.fixedDeltaTime);
        UpdateTimeText();

        if (timeLeft <= 0f) EndRound();
    }

    // GoalZone calls this when the ball enters a goal
    public void GoalScored(bool redScored)
    {
        // Don't count the same goal twice, and don't allow goals after time is up
        if (waitingForReset) return;

        if (redScored) redScore++;
        else blueScore++;
        UpdateScoreText();

        EndRound();
    }

    void EndRound()
    {
        waitingForReset = true;
        StartCoroutine(NewRoundAfterDelay());
    }

    // Players can still move during the wait, but goals don't count
    IEnumerator NewRoundAfterDelay()
    {
        yield return new WaitForSeconds(resetDelay);

        BeginRound();
    }

    // Reset positions and restart the timer (the score stays)
    void BeginRound()
    {
        ResetPositions();
        timeLeft = matchDuration;
        UpdateTimeText();
        waitingForReset = false;
    }

    // Put everyone at a random spot near their start position and stop them
    void ResetPositions()
    {
        for (int i = 0; i < bodies.Length; i++)
        {
            bool isBall = bodies[i] == ball;
            float range = isBall ? ballRandomRange : playerRandomRange;
            float angle = isBall ? 0f : Random.Range(-playerRandomAngle, playerRandomAngle);

            Vector3 position = startPositions[i] + new Vector3(Random.Range(-range, range), 0f, Random.Range(-range, range));
            Quaternion rotation = Quaternion.Euler(0f, angle, 0f) * startRotations[i];

            // Move the transform too, so nothing is drawn sliding to its new spot
            bodies[i].position = position;
            bodies[i].rotation = rotation;
            bodies[i].transform.SetPositionAndRotation(position, rotation);
            bodies[i].linearVelocity = Vector3.zero;
            bodies[i].angularVelocity = Vector3.zero;
        }
    }

    void UpdateScoreText()
    {
        scoreText.text = redScore + " - " + blueScore;
    }

    void UpdateTimeText()
    {
        // Round up, so 00:00 only shows when time is really up
        int seconds = Mathf.CeilToInt(timeLeft);
        timeText.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
    }
}
