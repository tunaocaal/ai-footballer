using UnityEngine;
using UnityEngine.InputSystem;

// Colors the part of the field this player can see. Only for watching, press V to hide or show it.
// Players that see the whole field have no area.
[RequireComponent(typeof(PlayerView), typeof(SoccerAgent))]
public class ViewArea : MonoBehaviour
{
    public Material material;            // see-through, in the color of the player

    const float GoalLine = 10f;          // the area ends here, so the goal floors keep their own color (units from the center)
    const int Slices = 60;               // more slices follow the round corners better
    const float AboveGround = 0.03f;     // just above the ground, so the two don't flicker

    static bool show = true;

    PlayerView view;
    SoccerAgent agent;
    MeshRenderer area;
    Mesh mesh;
    readonly Vector3[] corners = new Vector3[Slices + 2];

    [RuntimeInitializeOnLoadMethod]
    static void ShowAgain()
    {
        show = true;
    }

    void Start()
    {
        // Nobody is watching while training
        if (SoccerAgent.IsTraining)
        {
            enabled = false;
            return;
        }

        view = GetComponent<PlayerView>();
        agent = GetComponent<SoccerAgent>();

        mesh = new Mesh();
        mesh.MarkDynamic();
        mesh.vertices = corners;
        mesh.triangles = Triangles();

        GameObject areaObject = new GameObject("ViewArea", typeof(MeshFilter), typeof(MeshRenderer));
        areaObject.transform.SetParent(transform.parent, false);
        areaObject.GetComponent<MeshFilter>().sharedMesh = mesh;

        area = areaObject.GetComponent<MeshRenderer>();
        area.sharedMaterial = material;
        area.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void LateUpdate()
    {
        // One player reads the key for both
        Keyboard keyboard = Keyboard.current;
        if (agent.attackDirection > 0f && keyboard != null && keyboard.vKey.wasPressedThisFrame) show = !show;

        area.enabled = show && agent.limitedView;
        if (area.enabled) UpdateMesh();
    }

    // A fan that starts at the player and ends at the walls and the goal lines
    void UpdateMesh()
    {
        Vector3 player = transform.position;
        area.transform.position = new Vector3(player.x, transform.parent.position.y + AboveGround, player.z);

        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        for (int i = 0; i <= Slices; i++)
        {
            float angle = Mathf.Lerp(-view.width / 2f, view.width / 2f, i / (float)Slices);
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * forward;
            corners[i + 1] = direction * Mathf.Min(view.WallDistanceAt(angle), GoalLineDistance(player, direction));
        }

        mesh.vertices = corners;
        mesh.RecalculateBounds();
    }

    // How far the goal line is that this direction leads to
    float GoalLineDistance(Vector3 player, Vector3 direction)
    {
        if (Mathf.Abs(direction.x) < 0.001f) return Mathf.Infinity;

        float line = transform.parent.position.x + GoalLine * Mathf.Sign(direction.x);
        return Mathf.Max(0f, (line - player.x) / direction.x);
    }

    static int[] Triangles()
    {
        int[] triangles = new int[Slices * 3];
        for (int i = 0; i < Slices; i++)
        {
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = i + 2;
        }

        return triangles;
    }

    void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
    }
}
