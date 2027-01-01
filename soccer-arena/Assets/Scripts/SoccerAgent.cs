using System.Globalization;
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
    public bool seesSpeed = false;         // learning-1 is told the speeds, learning-2 works them out from the last 3 moments
    public bool limitedView = false;       // learning-3 only sees what is in front of it, see PlayerView

    // Divide by these to keep the numbers the network sees roughly between -1 and 1
    const float PositionScale = 10f;
    const float SpeedScale = 10f;

    Rigidbody rb;
    PlayerMovement movement;
    PlayerShoot shooter;
    PlayerView view;
    BehaviorParameters behavior;
    float lastProgress;

    // True while the Python trainer is connected
    public static bool IsTraining
    {
        get { return Academy.Instance.IsCommunicatorOn; }
    }

    // The network's name without its step: learning-1-4999935 -> learning-1
    public string NetworkName
    {
        get { return behavior.Model == null ? "" : behavior.Model.name.Substring(0, StepStart); }
    }

    // How many steps the network has trained for, read from the end of its file name. 0 without a network
    public int NetworkStep
    {
        get { return behavior.Model != null && int.TryParse(behavior.Model.name.Substring(StepStart).TrimStart('-'), out int step) ? step : 0; }
    }

    // At least 4 digits, dots only in larger numbers: 0000, 0950, 25.000, 1.000.000
    public static string FormatStep(int step)
    {
        if (step < 10000) return step.ToString("0000");
        return step.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
    }

    // Where the step begins in the file name. Trained networks are named like learning-1-4999935
    int StepStart
    {
        get
        {
            string name = behavior.Model.name;
            int dash = name.LastIndexOf('-');
            bool hasStep = dash > 0 && name.IndexOf('-') != dash; // learning-1 alone has no step
            return hasStep ? dash : name.Length;
        }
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
        view = GetComponent<PlayerView>();
        behavior = GetComponent<BehaviorParameters>();
    }

    // Is this the network that plays as this player?
    public bool Uses(NetworkVersions.Version version)
    {
        return !behavior.IsInHeuristicMode() && behavior.Model == version.network;
    }

    // Lets another network play as this player. ML-Agents reads the settings again when the agent is turned on
    public void UseNetwork(NetworkVersions.Version version)
    {
        enabled = false;

        seesSpeed = version.seesSpeed;
        limitedView = version.limitedView;
        behavior.BrainParameters.VectorObservationSize = limitedView ? 15 : seesSpeed ? 19 : 12;
        behavior.BrainParameters.NumStackedVectorObservations = version.moments;
        behavior.BehaviorName = version.name;
        behavior.BehaviorType = BehaviorType.Default;
        behavior.Model = version.network;

        enabled = true;
    }

    // What the network sees: 19 numbers with the speeds, 12 without, 15 with the limited view.
    // Must match Space Size in Behavior Parameters. Stacked Vectors there adds the moments before
    public override void CollectObservations(VectorSensor sensor)
    {
        if (limitedView)
        {
            AddView(sensor);
            return;
        }

        AddPlayer(sensor, rb);
        AddPlayer(sensor, opponent);

        Vector3 ballPosition = FromCenter(ball);
        AddFlat(sensor, ballPosition / PositionScale);
        sensor.AddObservation(ballPosition.y / PositionScale);
        if (seesSpeed)
        {
            AddFlat(sensor, ball.linearVelocity / SpeedScale);
            sensor.AddObservation(ball.linearVelocity.y / SpeedScale);
        }

        sensor.AddObservation(shooter.CurrentCharge);
    }

    // Only what is in front of the player, measured from the player itself. It is not told where it stands or where the goals are
    void AddView(VectorSensor sensor)
    {
        PlayerView.Sight ballSight = view.LookAt(ball);
        AddSight(sensor, ballSight);
        sensor.AddObservation(ballSight.up / view.height);

        AddSight(sensor, view.LookAt(opponent));

        for (int i = 0; i < PlayerView.WallDirections; i++) sensor.AddObservation(view.WallDistance(i) / PositionScale);

        // Which way it faces, like a compass: the buttons move it along the field, not along its own view
        AddFlat(sensor, rb.rotation * Vector3.forward);
        sensor.AddObservation(shooter.CurrentCharge);
    }

    // Whether it is in view, how far it is and how far to the left or right
    void AddSight(VectorSensor sensor, PlayerView.Sight sight)
    {
        sensor.AddObservation(sight.seen);
        sensor.AddObservation(sight.distance / PositionScale);
        sensor.AddObservation(sight.side / (view.width / 2f));
    }

    // Position, speed if the network is told it, and facing direction
    void AddPlayer(VectorSensor sensor, Rigidbody player)
    {
        AddFlat(sensor, FromCenter(player) / PositionScale);
        if (seesSpeed) AddFlat(sensor, player.linearVelocity / SpeedScale);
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

        // Forget the moments before the round, or the jump to the new places looks like very fast movement.
        // In training the memory is already empty here, because the next round starts right away
        if (!IsTraining) EndEpisode();
    }

    // GameManager calls this at the end of a round. result: 1 = won, -1 = lost, 0 = time ran out
    public void RoundEnded(int result)
    {
        SetReward(result);

        if (result == 0) EpisodeInterrupted();
        else EndEpisode();
    }
}
