using System.Collections;
using TMPro;
using UnityEngine;

// Keeps the score and the timer, and shows them on the scoreboard.
// After a goal or when time runs out, starts a new round after a short wait.
public class GameManager : MonoBehaviour
{
    public Rigidbody ball;
    public Rigidbody redPlayer;
    public Rigidbody bluePlayer;
    public TMP_Text scoreText;
    public TMP_Text timeText;
    public TMP_Text stepText;         // how many steps the network has trained for

    public float matchDuration = 30f; // round length (seconds)
    public float resetDelay = 2f;     // wait before the reset after a goal or time-out (seconds)

    // Every round starts with the ball and the players at random spots, facing random ways
    public bool randomStart = true;                        // if unchecked, everyone starts from their place in the scene
    public Vector2 randomArea = new Vector2(8f, 5f);       // farthest start from the center (units, x and z)
    public float minStartDistance = 1.5f;                  // smallest distance between any two at the start (units)

    int redScore;
    int blueScore;
    int draws;
    float timeLeft;
    bool waitingForReset;

    SoccerAgent redAgent;
    SoccerAgent blueAgent;
    Rigidbody[] bodies;
    Vector3[] startPositions;
    Quaternion[] startRotations;

    // For measuring how good a network is
    public int RedScore { get { return redScore; } }
    public int BlueScore { get { return blueScore; } }
    public int Draws { get { return draws; } }
    public int RoundsPlayed { get { return redScore + blueScore + draws; } }

    void Start()
    {
        redAgent = redPlayer.GetComponent<SoccerAgent>();
        blueAgent = bluePlayer.GetComponent<SoccerAgent>();

        // The nets are only for show, skip them while training to save time
        if (SoccerAgent.IsTraining)
        {
            foreach (Cloth net in FindObjectsByType<Cloth>()) net.gameObject.SetActive(false);
        }

        // Remember where everything starts
        bodies = new Rigidbody[] { ball, redPlayer, bluePlayer };
        startPositions = new Vector3[bodies.Length];
        startRotations = new Quaternion[bodies.Length];

        for (int i = 0; i < bodies.Length; i++)
        {
            startPositions[i] = bodies[i].position;
            startRotations[i] = bodies[i].rotation;
        }

        RestartMatch();
    }

    // Starts again from 0 - 0. The developer panel calls this after it changes a network
    public void RestartMatch()
    {
        StopAllCoroutines(); // a round may be waiting to start
        redScore = 0;
        blueScore = 0;
        draws = 0;

        // Show the more trained one if the players use different networks
        stepText.text = SoccerAgent.FormatStep(Mathf.Max(redAgent.NetworkStep, blueAgent.NetworkStep));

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

        if (timeLeft <= 0f) EndRound(0);
    }

    // GoalZone calls this when the ball enters a goal
    public void GoalScored(bool redScored)
    {
        // Don't count the same goal twice, and don't allow goals after time is up
        if (waitingForReset) return;

        if (redScored) redScore++;
        else blueScore++;
        UpdateScoreText();

        EndRound(redScored ? 1 : -1);
    }

    // redResult: 1 = red scored, -1 = blue scored, 0 = time ran out
    void EndRound(int redResult)
    {
        if (redResult == 0) draws++;

        redAgent.RoundEnded(redResult);
        blueAgent.RoundEnded(-redResult);

        // Nobody is watching while training, so start again right away
        if (SoccerAgent.IsTraining)
        {
            BeginRound();
            return;
        }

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
        redAgent.RoundStarted();
        blueAgent.RoundStarted();

        timeLeft = matchDuration;
        UpdateTimeText();
        waitingForReset = false;
    }

    // Put everyone in place and stop them
    void ResetPositions()
    {
        Vector3[] positions = randomStart ? RandomPositions() : startPositions;

        for (int i = 0; i < bodies.Length; i++)
        {
            Quaternion rotation = randomStart ? Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) : startRotations[i];

            // Move the transform too, so nothing is drawn sliding to its new spot
            bodies[i].position = positions[i];
            bodies[i].rotation = rotation;
            bodies[i].transform.SetPositionAndRotation(positions[i], rotation);
            bodies[i].linearVelocity = Vector3.zero;
            bodies[i].angularVelocity = Vector3.zero;
        }
    }

    // Random spots on the field that are not too close to each other
    Vector3[] RandomPositions()
    {
        Vector3[] positions = new Vector3[bodies.Length];
        Vector3 center = transform.position; // the GameManager sits in the middle of its field

        for (int i = 0; i < positions.Length; i++)
        {
            do
            {
                float x = Random.Range(-randomArea.x, randomArea.x);
                float z = Random.Range(-randomArea.y, randomArea.y);
                positions[i] = new Vector3(center.x + x, startPositions[i].y, center.z + z);
            }
            while (IsTooClose(positions, i));
        }

        return positions;
    }

    // Is this spot too close to one of the spots before it?
    bool IsTooClose(Vector3[] positions, int index)
    {
        for (int i = 0; i < index; i++)
        {
            Vector3 offset = positions[index] - positions[i];
            offset.y = 0f;
            if (offset.magnitude < minStartDistance) return true;
        }

        return false;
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
