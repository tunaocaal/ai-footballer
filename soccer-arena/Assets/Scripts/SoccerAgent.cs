using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using Unity.MLAgents.Sensors;
using UnityEngine;

// Lets a neural network play as this player: tells it what is on the field and carries out what it decides.
// Without a network the keyboard keeps working as usual.
[RequireComponent(typeof(PlayerMovement), typeof(PlayerShoot))]
public class SoccerAgent : Agent
{
    public Rigidbody opponent;             // set in the scene
    public Rigidbody ball;                 // set in the scene
    public float attackDirection = 1f;     // 1 = attacks the right goal, -1 = attacks the left goal
    public float progressReward = 0.01f;   // small reward per unit the ball moves toward the opponent's goal

    // Divide by these to keep the numbers the network sees roughly between -1 and 1
    const float PositionScale = 10f;
    const float SpeedScale = 10f;

    Rigidbody rb;
    PlayerMovement movement;
    PlayerShoot shooter;
    BehaviorParameters behavior;
    float lastProgress;

    // True while the Python trainer is connected
    public static bool IsTraining
    {
        get { return Academy.Instance.IsCommunicatorOn; }
    }

    // How far the ball is toward the opponent's goal
    float BallProgress
    {
        get { return ball.position.x * attackDirection; }
    }

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        movement = GetComponent<PlayerMovement>();
        shooter = GetComponent<PlayerShoot>();
        behavior = GetComponent<BehaviorParameters>();
    }

    // What the network sees: 19 numbers
    public override void CollectObservations(VectorSensor sensor)
    {
        AddPlayer(sensor, rb);
        AddPlayer(sensor, opponent);

        Vector3 ballPosition = FromCenter(ball);
        AddFlat(sensor, ballPosition / PositionScale);
        sensor.AddObservation(ballPosition.y / PositionScale);
        AddFlat(sensor, ball.linearVelocity / SpeedScale);
        sensor.AddObservation(ball.linearVelocity.y / SpeedScale);

        sensor.AddObservation(shooter.CurrentCharge);
    }

    // Position, speed and facing direction
    void AddPlayer(VectorSensor sensor, Rigidbody player)
    {
        AddFlat(sensor, FromCenter(player) / PositionScale);
        AddFlat(sensor, player.linearVelocity / SpeedScale);
        AddFlat(sensor, player.rotation * Vector3.forward);
    }

    // Position measured from the center of this field (training plays on many fields side by side)
    Vector3 FromCenter(Rigidbody body)
    {
        return body.position - transform.parent.position;
    }

    // Both players see the field as if they attack to the right, so one network can play on either side
    void AddFlat(VectorSensor sensor, Vector3 value)
    {
        sensor.AddObservation(value.x * attackDirection);
        sensor.AddObservation(value.z * attackDirection);
    }

    // What the network decides: left/right, up/down and the shoot button, the same as on the keyboard
    public override void OnActionReceived(ActionBuffers actions)
    {
        bool human = behavior.IsInHeuristicMode();
        movement.useKeyboard = human;
        shooter.useKeyboard = human;
        if (human) return;

        Vector3 direction = new Vector3(ToAxis(actions.DiscreteActions[0]), 0f, ToAxis(actions.DiscreteActions[1]));
        movement.Move(direction * attackDirection);
        shooter.HoldButton(actions.DiscreteActions[2] == 1);

        // Moving the ball forward earns a little, letting it come back costs the same
        AddReward((BallProgress - lastProgress) * progressReward);
        lastProgress = BallProgress;
    }

    // 0 = don't move, 1 = forward, 2 = backward
    static float ToAxis(int action)
    {
        return action == 1 ? 1f : action == 2 ? -1f : 0f;
    }

    // The keyboard is read in PlayerMovement and PlayerShoot, so there is nothing to do here
    public override void Heuristic(in ActionBuffers actionsOut) { }

    // GameManager calls this after everyone is put in place
    public void RoundStarted()
    {
        shooter.CancelShot();
        lastProgress = BallProgress;
    }

    // GameManager calls this at the end of a round. result: 1 = won, -1 = lost, 0 = time ran out
    public void RoundEnded(int result)
    {
        SetReward(result);

        if (result == 0) EpisodeInterrupted();
        else EndEpisode();
    }
}
