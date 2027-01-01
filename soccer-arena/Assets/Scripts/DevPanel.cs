using System.Globalization;
using Unity.MLAgents.Policies;
using UnityEngine;
using UnityEngine.InputSystem;

// Developer panel at the bottom left: shows what is going on in the match, colors what the players see and changes the game speed.
// X hides or shows it, V is the view button, the number keys pick a speed (1 = the first button).
// No need to add it to an object, it creates itself. Left out of release builds and training.
public class DevPanel : MonoBehaviour
{
    static readonly float[] Speeds = { 0f, 0.25f, 0.5f, 1f, 2f, 5f, 10f };
    static readonly string[] SpeedNames = { "II", "0.25x", "0.5x", "1x", "2x", "5x", "10x" };
    static readonly Key[] SpeedKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7 };

    // Sizes for a 720 units high screen, everything grows with the window
    const float ScreenHeight = 720f;
    const float Margin = 10f;
    const float Padding = 10f;
    const float Width = 300f;
    const float RowHeight = 17f;
    const float ButtonHeight = 22f;
    const float Space = 6f;          // between the groups of rows
    const int Rows = 12;

    const float MeasureEvery = 0.5f; // how often speed and FPS are refreshed (real seconds)

    static readonly Color Background = new Color(0.02f, 0.02f, 0.02f, 0.96f);
    static readonly Color Dim = new Color(0.65f, 0.65f, 0.65f);
    static readonly Color RedText = new Color(1f, 0.4f, 0.4f);
    static readonly Color BlueText = new Color(0.45f, 0.65f, 1f);
    static readonly Color Selected = new Color(0.4f, 0.9f, 0.5f);

    bool open = true;
    GameManager game;
    Player red;
    Player blue;
    GUIStyle label;
    GUIStyle button;
    float rowY;

    // Values at the last measurement
    float lastRealTime;
    float lastGameTime;
    int lastFrame;

    float reachedSpeed; // how many game seconds really pass in one second
    float fps;

    // The parts of a player the panel reads
    class Player
    {
        public readonly Rigidbody body;
        public readonly PlayerShoot shooter;
        public readonly SoccerAgent agent;
        public readonly BehaviorParameters behavior;

        public Player(Rigidbody body)
        {
            this.body = body;
            shooter = body.GetComponent<PlayerShoot>();
            agent = body.GetComponent<SoccerAgent>();
            behavior = body.GetComponent<BehaviorParameters>();
        }

        public string Controller
        {
            get { return behavior.IsInHeuristicMode() ? "Keyboard" : behavior.Model != null ? agent.NetworkName : "Trainer"; }
        }
    }

    // Players that see the whole field have no area to color
    bool HasViewArea
    {
        get { return red.agent.limitedView || blue.agent.limitedView; }
    }

    [RuntimeInitializeOnLoadMethod]
    static void Create()
    {
        if (Application.isBatchMode) return; // training on the PC has no window
        if (Application.isEditor || Debug.isDebugBuild) new GameObject("DevPanel").AddComponent<DevPanel>();
    }

    void Start()
    {
        game = FindAnyObjectByType<GameManager>();
        red = new Player(game.redPlayer);
        blue = new Player(game.bluePlayer);
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard[Key.X].wasPressedThisFrame) open = !open;
            if (keyboard[Key.V].wasPressedThisFrame && HasViewArea) ViewArea.Show = !ViewArea.Show;

            for (int i = 0; i < Speeds.Length; i++)
            {
                if (keyboard[SpeedKeys[i]].wasPressedThisFrame) Time.timeScale = Speeds[i];
            }
        }

        Measure();
    }

    // Compare game time with the real clock, because the computer may not reach the chosen speed
    void Measure()
    {
        float realPassed = Time.realtimeSinceStartup - lastRealTime;
        if (realPassed < MeasureEvery) return;

        reachedSpeed = (Time.time - lastGameTime) / realPassed;
        fps = (Time.frameCount - lastFrame) / realPassed;

        lastRealTime = Time.realtimeSinceStartup;
        lastGameTime = Time.time;
        lastFrame = Time.frameCount;
    }

    void OnGUI()
    {
        if (!open) return;

        float scale = Screen.height / ScreenHeight;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        CreateStyles();

        float height = Padding + Rows * RowHeight + 3f * Space + 2f * ButtonHeight + Padding;
        Rect panel = new Rect(Margin, ScreenHeight - Margin - height, Width, height);
        GUI.color = Background;
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = Color.white;

        rowY = panel.y + Padding;
        Row("", "Red", "Blue", RedText, BlueText);
        Row("Controlled by", red.Controller, blue.Controller);
        Row("Trained steps", SoccerAgent.FormatStep(red.agent.NetworkStep), SoccerAgent.FormatStep(blue.agent.NetworkStep));
        Row("Goals", Share(game.RedScore), Share(game.BlueScore));
        Row("Shots", red.shooter.Shots.ToString(), blue.shooter.Shots.ToString());
        Row("Shot power", Percent(red.shooter.CurrentCharge), Percent(blue.shooter.CurrentCharge));
        Row("Speed", SpeedOf(red.body), SpeedOf(blue.body));
        Row("Distance to ball", DistanceToBall(red), DistanceToBall(blue));
        Row("Reward this round", Number(red.agent.GetCumulativeReward(), "0.00"), Number(blue.agent.GetCumulativeReward(), "0.00"));
        rowY += Space;
        Row("Rounds / draws", game.RoundsPlayed.ToString(), Share(game.Draws));
        Row("Ball speed / height", SpeedOf(game.ball), Number(game.ball.position.y, "0.0") + " m");
        Row("Game speed / FPS", Number(reachedSpeed, "0.0#") + "x", Number(fps, "0"));

        ViewButton(panel);
        SpeedButtons(panel);
    }

    void CreateStyles()
    {
        if (label != null) return;

        label = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleLeft, wordWrap = false, padding = new RectOffset() };
        label.normal.textColor = Color.white;
        label.hover.textColor = Color.white;
        button = new GUIStyle(GUI.skin.button) { fontSize = 11, padding = new RectOffset() };
    }

    void Row(string name, string first, string second)
    {
        Row(name, first, second, Color.white, Color.white);
    }

    void Row(string name, string first, string second, Color firstColor, Color secondColor)
    {
        float x = Margin + Padding;
        Text(new Rect(x, rowY, 130f, RowHeight), name, Dim);
        Text(new Rect(x + 130f, rowY, 75f, RowHeight), first, firstColor);
        Text(new Rect(x + 205f, rowY, 75f, RowHeight), second, secondColor);
        rowY += RowHeight;
    }

    void Text(Rect area, string text, Color color)
    {
        GUI.color = color;
        GUI.Label(area, text, label);
        GUI.color = Color.white;
    }

    // Colors the part of the field each player can see, green while it is on
    void ViewButton(Rect panel)
    {
        Rect area = new Rect(panel.x + Padding, panel.yMax - Padding - 2f * ButtonHeight - Space, panel.width - 2f * Padding, ButtonHeight);

        GUI.enabled = HasViewArea;
        GUI.color = ViewArea.Show && HasViewArea ? Selected : Color.white;
        if (GUI.Button(area, "Show what the players see", button)) ViewArea.Show = !ViewArea.Show;
        GUI.color = Color.white;
        GUI.enabled = true;
    }

    // One button per speed, the current one is green
    void SpeedButtons(Rect panel)
    {
        const float space = 3f;
        float width = (panel.width - 2f * Padding - (Speeds.Length - 1) * space) / Speeds.Length;
        Rect area = new Rect(panel.x + Padding, panel.yMax - Padding - ButtonHeight, width, ButtonHeight);

        for (int i = 0; i < Speeds.Length; i++)
        {
            GUI.color = Mathf.Approximately(Time.timeScale, Speeds[i]) ? Selected : Color.white;
            if (GUI.Button(area, SpeedNames[i], button)) Time.timeScale = Speeds[i];
            area.x += width + space;
        }

        GUI.color = Color.white;
    }

    // A count and how much of all finished rounds it is
    string Share(int count)
    {
        if (game.RoundsPlayed == 0) return count.ToString();
        return count + " (" + Percent((float)count / game.RoundsPlayed) + ")";
    }

    string DistanceToBall(Player player)
    {
        return Number(Vector3.Distance(player.body.position, game.ball.position), "0.0") + " m";
    }

    static string SpeedOf(Rigidbody body)
    {
        return Number(body.linearVelocity.magnitude, "0.0") + " m/s";
    }

    static string Percent(float part)
    {
        return Number(part * 100f, "0") + "%";
    }

    // Always use a dot for decimals, whatever the computer's language is
    static string Number(float value, string format)
    {
        return value.ToString(format, CultureInfo.InvariantCulture);
    }
}
