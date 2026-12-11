using UnityEngine;

public class Moth : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer spriteVisual;

    [Header("Movement")]
    [SerializeField] private float moveSpeed;
    [SerializeField] private float mothRadius;

    [Header("Rotation")]
    [SerializeField] private float turnSpeed = 540f;
    [SerializeField] private float rotationThreshold = 0.25f;

    public float Radius => mothRadius;
    public float MoveSpeed => moveSpeed;

    public void UpdateRotation(Vector2 movement, float maxStep, float deltaTime)
    {
        // Ignore small movements to prevent rotation jitter in dense groups
        float minimumStep = maxStep * rotationThreshold;

        if (movement.sqrMagnitude <= minimumStep * minimumStep)
            return;

        float heading = Vector2.SignedAngle(Vector2.up, movement);

        Quaternion facing = Quaternion.Euler(0f, 0f, heading);

        spriteVisual.transform.rotation = Quaternion.RotateTowards(spriteVisual.transform.rotation, facing, turnSpeed * deltaTime);
    }

    public void SetSprite(Sprite sprite)
    {
        spriteVisual.sprite = sprite;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, mothRadius);
    }
}