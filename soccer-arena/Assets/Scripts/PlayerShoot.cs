using UnityEngine;

// When SoccerAgent says so, shoots the ball in front of the player in the direction it faces.
// A short press of the shoot button gives a low shot, holding gives a high one. The shot happens when it is released.
public class PlayerShoot : MonoBehaviour
{
    public float shotSpeed = 14f;    // forward speed of the shot (units/second)
    public float shotLift = 4f;      // upward speed after a short press (units/second)
    public float maxLift = 9f;       // upward speed after a full charge (units/second)
    public float chargeTime = 0.7f;  // how long to hold for the highest shot (seconds)
    public float reach = 1.5f;       // the ball can be hit from at most this far away (units)
    public float maxAngle = 60f;     // the ball can be at most this far to the side of the facing direction (degrees)
    public float cooldown = 0.4f;    // wait between two shots (seconds)
    public float buffer = 0.15f;     // if the button is released slightly early, remember it for this long (seconds)

    public Rigidbody ball;           // set in the scene

    bool charging;
    float pressedTime;
    float releasedTime = -10f;
    float charge;                    // 0 = short press, 1 = fully charged
    float lastShotTime = -10f;

    // Current charge (0 to 1), read by the power bar
    public float CurrentCharge
    {
        get { return charging ? Mathf.Clamp01((Time.time - pressedTime) / chargeTime) : 0f; }
    }

    // Number of shots so far, for measuring how good a network is
    public int Shots { get; private set; }

    // Holds down or lets go of the shoot button
    public void HoldButton(bool held)
    {
        if (held && !charging) Press();
        if (!held) Release();
    }

    // Forgets a shot that was being prepared
    public void CancelShot()
    {
        charging = false;
        releasedTime = -10f;
    }

    void Press()
    {
        charging = true;
        pressedTime = Time.time;
    }

    void Release()
    {
        if (!charging) return;

        // Store the charge at the moment of release for the shot
        charge = CurrentCharge;
        charging = false;
        releasedTime = Time.time;
    }

    // Every physics step: shoot if requested and the ball is in reach
    void FixedUpdate()
    {
        bool wantsToShoot = Time.time - releasedTime <= buffer;
        bool ready = Time.time - lastShotTime >= cooldown;

        if (wantsToShoot && ready && CanReachBall()) Shoot();
    }

    bool CanReachBall()
    {
        Vector3 toBall = ball.position - transform.position;
        if (toBall.magnitude > reach) return false;

        // Ignore the height difference, only the direction matters
        toBall.y = 0;
        return Vector3.Angle(transform.forward, toBall) <= maxAngle;
    }

    void Shoot()
    {
        // Pick a value between low and high based on how long the button was held
        float lift = Mathf.Lerp(shotLift, maxLift, charge);

        // Replace the ball's old velocity, so its previous movement doesn't affect the shot
        ball.linearVelocity = transform.forward * shotSpeed + Vector3.up * lift;

        Shots++;
        lastShotTime = Time.time;
        releasedTime = -10f;
    }
}
