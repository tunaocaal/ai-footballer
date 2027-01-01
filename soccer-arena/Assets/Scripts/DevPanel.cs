using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

// Developer panel at the top left: picks the network of each player, colors what the players see and changes the game speed.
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
    const float Padding = 14f;
    const float Width = 320f;
    const float RowHeight = 18f;
    const float ButtonHeight = 24f;
    const float ButtonSpace = 4f;
    const float GroupSpace = 12f;
    const float CloseWidth = 80f;
    const float Frame = 3f;          // how far inside the chosen button its frame is

    const float MeasureEvery = 0.5f; // how often speed and FPS are refreshed (real seconds)

    static readonly Color Dim = new Color(0.6f, 0.6f, 0.6f);
    static readonly Color Red = new Color(0.9f, 0.15f, 0.15f);
    static readonly Color Blue = new Color(0.15f, 0.4f, 1f);

    bool open = true;
    GameManager game;
    SoccerAgent red;
    SoccerAgent blue;
    NetworkVersions.Version[] versions;
    string[] versionNames;

    GUIStyle text;
    GUIStyle buttonText;
    float panelHeight;
    float y;            // where the next row goes

    // Values at the last measurement
    float lastRealTime;
    float lastGameTime;
    int lastFrame;

    float reachedSpeed; // how many game seconds really pass in one second
    float fps;

    // Players that see the whole field have no area to color
    bool HasViewArea
    {
        get { return red.limitedView || blue.limitedView; }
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
        red = game.redPlayer.GetComponent<SoccerAgent>();
        blue = game.bluePlayer.GetComponent<SoccerAgent>();

        versions = Resources.Load<NetworkVersions>("NetworkVersions").versions;
        versionNames = System.Array.ConvertAll(versions, version => version.name);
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

        Fill(new Rect(Margin, Margin, Width, panelHeight), Color.black);
        y = Margin + Padding;

        Header();
        NetworkButtons("Red player", red, Red);
        NetworkButtons("Blue player", blue, Blue);

        Title("What the players see", HasViewArea ? "" : "learning-3 only", Color.white);
        int view = Buttons(new[] { "Off", "On" }, ViewArea.Show && HasViewArea ? 1 : 0, Color.black, HasViewArea);
        if (view >= 0) ViewArea.Show = view == 1;

        Title("Game speed", Number(reachedSpeed, "0.0#") + "x, " + Number(fps, "0") + " FPS", Color.white);
        int speed = Buttons(SpeedNames, System.Array.FindIndex(Speeds, value => Mathf.Approximately(value, Time.timeScale)), Color.black, true);
        if (speed >= 0) Time.timeScale = Speeds[speed];

        // The panel is as high as its rows
        panelHeight = y - GroupSpace + Padding - Margin;
    }

    void CreateStyles()
    {
        if (text != null) return;

        text = new GUIStyle { fontSize = 12, alignment = TextAnchor.MiddleLeft };
        text.normal.textColor = Color.white;
        buttonText = new GUIStyle { fontSize = 12, alignment = TextAnchor.MiddleCenter };
        buttonText.normal.textColor = Color.black;
    }

    void Header()
    {
        text.fontStyle = FontStyle.Bold;
        Text("Developer panel", ButtonHeight, TextAnchor.MiddleLeft, Color.white);
        text.fontStyle = FontStyle.Normal;

        Rect close = new Rect(Margin + Width - Padding - CloseWidth, y, CloseWidth, ButtonHeight);
        if (Button(close, "Close (X)", true)) open = false;
        y += ButtonHeight + GroupSpace;
    }

    // One button per network. Another network starts a new match, so the score belongs to the players on the field
    void NetworkButtons(string title, SoccerAgent player, Color color)
    {
        Title(title, player.NetworkStep > 0 ? SoccerAgent.FormatStep(player.NetworkStep) + " steps" : "", color);
        int chosen = Buttons(versionNames, System.Array.FindIndex(versions, version => player.Uses(version)), color, true);
        if (chosen < 0 || player.Uses(versions[chosen])) return;

        player.UseNetwork(versions[chosen]);
        game.RestartMatch();
    }

    // A row of white buttons, the chosen one has a frame. Returns the one that was clicked or -1
    int Buttons(string[] names, int chosen, Color frame, bool usable)
    {
        int clicked = -1;
        float width = (Width - 2f * Padding - (names.Length - 1) * ButtonSpace) / names.Length;
        Rect area = new Rect(Margin + Padding, y, width, ButtonHeight);

        for (int i = 0; i < names.Length; i++)
        {
            if (Button(area, names[i], usable)) clicked = i;
            if (i == chosen && usable) DrawFrame(Shrink(area, Frame), frame);
            area.x += width + ButtonSpace;
        }

        y += ButtonHeight + GroupSpace;
        return clicked;
    }

    // A white button, gray while it can't be used. True when it was clicked
    bool Button(Rect area, string name, bool usable)
    {
        Fill(area, usable ? Color.white : Dim);
        GUI.Label(area, name, buttonText);
        return usable && GUI.Button(area, GUIContent.none, GUIStyle.none);
    }

    static void DrawFrame(Rect area, Color color)
    {
        const float line = 2f;
        Fill(new Rect(area.x, area.y, area.width, line), color);
        Fill(new Rect(area.x, area.yMax - line, area.width, line), color);
        Fill(new Rect(area.x, area.y, line, area.height), color);
        Fill(new Rect(area.xMax - line, area.y, line, area.height), color);
    }

    void Title(string name, string note, Color color)
    {
        text.fontStyle = FontStyle.Bold;
        Text(name, RowHeight, TextAnchor.MiddleLeft, color);
        text.fontStyle = FontStyle.Normal;
        Text(note, RowHeight, TextAnchor.MiddleRight, Dim);
        y += RowHeight + 2f;
    }

    void Text(string content, float height, TextAnchor side, Color color)
    {
        text.alignment = side;
        text.normal.textColor = color;
        GUI.Label(new Rect(Margin + Padding, y, Width - 2f * Padding, height), content, text);
    }

    static void Fill(Rect area, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    static Rect Shrink(Rect area, float by)
    {
        return new Rect(area.x + by, area.y + by, area.width - 2f * by, area.height - 2f * by);
    }

    // Always use a dot for decimals, whatever the computer's language is
    static string Number(float value, string format)
    {
        return value.ToString(format, CultureInfo.InvariantCulture);
    }
}
