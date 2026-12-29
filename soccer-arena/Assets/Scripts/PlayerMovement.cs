using UnityEngine;
using UnityEngine.InputSystem;

// Moves the player with the chosen keys (or as SoccerAgent says) and turns it to face the way it is going.
[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    public float maxSpeed = 6f;       // top speed (units/second)
    public float acceleration = 40f;  // speeding up and slowing down (units/second²)
    public float turnSpeed = 720f;    // turning speed (degrees/second)

    // Keys: set separately for each player in the Inspector
    public Key upKey = Key.W;
    public Key downKey = Key.S;
    public Key leftKey = Key.A;
    public Key rightKey = Key.D;

    [HideInInspector] public bool useKeyboard = true; // SoccerAgent turns this off when a network plays

    Rigidbody rb;
    Vector3 direction;    // which way to go on the field

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    // Every frame: which keys are pressed?
    void Update()
    {
        if (!useKeyboard) return;

        Vector3 pressed = Vector3.zero;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard[rightKey].isPressed) pressed.x += 1;
            if (keyboard[leftKey].isPressed) pressed.x -= 1;
            if (keyboard[upKey].isPressed) pressed.z += 1;
            if (keyboard[downKey].isPressed) pressed.z -= 1;
        }

        Move(pressed);
    }

    // Sets which way to go until the next call
    public void Move(Vector3 newDirection)
    {
        // Don't go faster diagonally
        direction = newDirection.normalized;
    }

    // Every physics step: apply speed and rotation
    void FixedUpdate()
    {
        // Move the current velocity toward the target, limited by the acceleration
        Vector3 current = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        Vector3 next = Vector3.MoveTowards(current, direction * maxSpeed, acceleration * Time.fixedDeltaTime);

        // Leave Y alone, gravity handles it
        rb.linearVelocity = new Vector3(next.x, rb.linearVelocity.y, next.z);

        // If moving, turn toward the direction of movement
        if (direction != Vector3.zero)
        {
            Quaternion look = Quaternion.LookRotation(direction);
            rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, look, turnSpeed * Time.fixedDeltaTime));
        }
    }
}
