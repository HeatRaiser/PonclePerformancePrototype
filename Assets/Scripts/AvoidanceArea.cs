using UnityEngine;

public class AvoidanceArea : MonoBehaviour
{
    [SerializeField] private float radius = 0.3f;

    public Vector2 Center => transform.position;
    public float Radius => radius;

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
