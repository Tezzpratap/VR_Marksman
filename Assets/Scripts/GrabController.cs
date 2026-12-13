
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class GrabController : MonoBehaviour
{
    [Header("Grab Settings")]
    [SerializeField] private float grabRadius = 0.25f;
    [SerializeField] private Key grabKey = Key.Q;

    private Rigidbody handRb;
    private GrabbableObject grabbedObject;

    private Vector3 previousPosition;
    private Vector3 handVelocity;

    private void Awake()
    {
        handRb = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        previousPosition = transform.position;
    }

    private void Update()
    {
        // Calculate hand velocity.
        handVelocity =
            (transform.position - previousPosition) / Time.deltaTime;

        previousPosition = transform.position;

        if (Keyboard.current == null)
            return;

        // Grab.
        if (Keyboard.current[grabKey].wasPressedThisFrame)
        {
            TryGrab();
        }

        // Release.
        if (Keyboard.current[grabKey].wasReleasedThisFrame)
        {
            ReleaseObject();
        }
    }

    private void TryGrab()
    {
        Collider[] nearbyObjects =
            Physics.OverlapSphere(transform.position, grabRadius);

        GrabbableObject closestObject = null;
        float closestDistance = float.MaxValue;

        foreach (Collider col in nearbyObjects)
        {
            GrabbableObject grabbable =
                col.GetComponentInParent<GrabbableObject>();

            if (grabbable == null || grabbable.IsGrabbed)
                continue;

            float distance =
                Vector3.Distance(transform.position, grabbable.transform.position);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestObject = grabbable;
            }
        }

        if (closestObject != null && closestObject.Grab(handRb))
        {
            grabbedObject = closestObject;
        }
    }

    private void ReleaseObject()
    {
        if (grabbedObject == null)
            return;

        grabbedObject.Release(handVelocity);
        grabbedObject = null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, grabRadius);
    }
}
