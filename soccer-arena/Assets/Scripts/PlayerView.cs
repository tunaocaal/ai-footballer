using UnityEngine;

// What this player can see: only what is in front of it, like a person who can't turn their head.
// ViewArea draws it on the field.
public class PlayerView : MonoBehaviour
{
    public float width = 90f;   // how wide the view is, half to the left and half to the right (degrees)
    public float height = 60f;  // how far up it reaches, starting level with the ground (degrees)

    // The walls are seen in this many directions, spread evenly from the left edge of the view to the right edge
    public const int WallDirections = 5;

    const float WallHeight = 0.5f;    // the height at which the distance to the walls is measured (units)
    const float MaxDistance = 30f;    // longer than the field

    static readonly RaycastHit[] hits = new RaycastHit[16];

    // One object, seen from this player. Everything is 0 if it is outside the view
    public struct Sight
    {
        public bool seen;
        public float distance; // units
        public float side;     // degrees from straight ahead, right is positive
        public float up;       // degrees above the ground
    }

    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    // Looks from the ground under the player, so a ball lying on the ground is inside the view too
    Vector3 Eye
    {
        get { return new Vector3(rb.position.x, transform.parent.position.y, rb.position.z); }
    }

    // Where the player faces, without any tilt
    Vector3 Forward
    {
        get { return Vector3.ProjectOnPlane(rb.rotation * Vector3.forward, Vector3.up).normalized; }
    }

    // Other players don't block the view
    public Sight LookAt(Rigidbody target)
    {
        Vector3 offset = target.position - Eye;
        Vector3 flat = new Vector3(offset.x, 0f, offset.z);

        float side = Vector3.SignedAngle(Forward, flat, Vector3.up);
        float up = Mathf.Atan2(offset.y, flat.magnitude) * Mathf.Rad2Deg;
        if (Mathf.Abs(side) > width / 2f || up < 0f || up > height) return new Sight();

        return new Sight { seen = true, distance = offset.magnitude, side = side, up = up };
    }

    // How far the wall is in one of the directions. A goal is not marked, it is only an opening that goes deeper
    public float WallDistance(int index)
    {
        return WallDistanceAt(Mathf.Lerp(-width / 2f, width / 2f, index / (WallDirections - 1f)));
    }

    // How far the wall is at an angle from straight ahead (degrees, right is positive)
    public float WallDistanceAt(float angle)
    {
        Vector3 from = Eye + Vector3.up * WallHeight;
        Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Forward;
        int count = Physics.RaycastNonAlloc(from, direction, hits, MaxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        float nearest = MaxDistance;
        for (int i = 0; i < count; i++)
        {
            // The ball and the players have a Rigidbody, the arena does not
            if (hits[i].rigidbody == null) nearest = Mathf.Min(nearest, hits[i].distance);
        }

        return nearest;
    }
}
