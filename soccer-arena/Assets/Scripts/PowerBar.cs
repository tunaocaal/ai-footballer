using UnityEngine;

// Power bar above the player that fills up while the shoot button is held.
public class PowerBar : MonoBehaviour
{
    public Transform back;            // dark background
    public Transform fill;            // colored part that fills up
    public float width = 1.2f;        // width when full (units)
    public float heightAbove = 1.2f;  // height above the player's center (units)
    public float showAfter = 0.15f;   // shown only above this charge, so a short press doesn't make it flash
    public Color lowColor = new Color(0.25f, 0.85f, 0.35f);  // starts green
    public Color midColor = new Color(1f, 0.84f, 0.25f);     // yellow halfway
    public Color highColor = new Color(0.92f, 0.25f, 0.2f);    // red when full

    PlayerShoot shooter;
    Renderer fillRenderer;
    Transform cam;

    void Start()
    {
        shooter = GetComponentInParent<PlayerShoot>();
        fillRenderer = fill.GetComponent<Renderer>();
        cam = Camera.main.transform;
        Show(false);
    }

    // LateUpdate: runs after the player has moved, so the bar doesn't lag behind
    void LateUpdate()
    {
        float charge = shooter.CurrentCharge;
        bool visible = charge > showAfter;
        Show(visible);
        if (!visible) return;

        // Stay above the player and face the camera even when the player turns
        transform.position = shooter.transform.position + Vector3.up * heightAbove;
        transform.rotation = cam.rotation;

        // Fill from left to right
        Vector3 scale = fill.localScale;
        scale.x = width * charge;
        fill.localScale = scale;

        Vector3 position = fill.localPosition;
        position.x = (scale.x - width) / 2f;
        fill.localPosition = position;

        // Green to yellow in the first half, yellow to red in the second
        if (charge < 0.5f) fillRenderer.material.color = Color.Lerp(lowColor, midColor, charge * 2f);
        else fillRenderer.material.color = Color.Lerp(midColor, highColor, charge * 2f - 1f);
    }

    void Show(bool visible)
    {
        back.gameObject.SetActive(visible);
        fill.gameObject.SetActive(visible);
    }
}
