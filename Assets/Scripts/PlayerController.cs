using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private Transform visualRoot;
    [SerializeField] private float moveSpeed;
    [SerializeField] private InputActionReference moveInput;
    
    private Rigidbody2D rb;
    private Animator animator;
    private Vector2 desiredVelocity;
    private Vector3 startingVisualScale;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = visualRoot.GetComponent<Animator>();
        startingVisualScale = visualRoot.localScale;
    }

    private void Update()
    {
        Vector2 input = moveInput.action.ReadValue<Vector2>();
        desiredVelocity = Vector2.ClampMagnitude(input, 1f) * moveSpeed;

        if (desiredVelocity.x != 0f)
        {
            Vector3 scale = startingVisualScale;
            if (desiredVelocity.x > 0f)
            {
                scale.x = -scale.x;
            }

            visualRoot.localScale = scale;
        }

        animator.SetFloat("Speed", desiredVelocity.magnitude);
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = desiredVelocity;
    }
}
