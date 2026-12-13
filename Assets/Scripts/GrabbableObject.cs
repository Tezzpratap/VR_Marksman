
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class GrabbableObject : MonoBehaviour
{
    private Rigidbody rb;
    private FixedJoint grabJoint;

    [SerializeField] private Transform gripPoint;
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform muzzlePoint;

    public bool IsGrabbed { get; private set; }
    public GameObject BulletPrefab => bulletPrefab;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        transform.SetParent(null, true);
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        Animator[] animators = GetComponentsInChildren<Animator>(true);
        for (int i = 0; i < animators.Length; i++)
            animators[i].enabled = false;

        MeshCollider[] meshColliders = GetComponentsInChildren<MeshCollider>(true);
        for (int i = 0; i < meshColliders.Length; i++)
        {
            if (meshColliders[i].sharedMesh == null)
            {
                meshColliders[i].enabled = false;
                continue;
            }
            meshColliders[i].convex = true;
        }

        AddFittedColliderIfMissing();
    }

    private void AddFittedColliderIfMissing()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i].enabled && !colliders[i].isTrigger)
                return;
        }

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogError($"Grabbable weapon '{name}' has no renderers to fit a collider to.", this);
            return;
        }

        Bounds worldBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            worldBounds.Encapsulate(renderers[i].bounds);

        Vector3 center = worldBounds.center;
        Vector3 size = worldBounds.size;
        BoxCollider box = gameObject.AddComponent<BoxCollider>();
        box.center = transform.InverseTransformPoint(center);
        box.size = new Vector3(
            Mathf.Max(0.05f, size.x),
            Mathf.Max(0.05f, size.y),
            Mathf.Max(0.05f, size.z));
    }

    public bool Grab(Rigidbody hand)
    {
        if (IsGrabbed || hand == null)
            return false;

        IsGrabbed = true;
        transform.SetParent(null, true);

        Vector3 localGripPosition = gripPoint != null
            ? transform.InverseTransformPoint(gripPoint.position)
            : Vector3.zero;
        Quaternion gripRotationOffset = gripPoint != null
            ? Quaternion.Inverse(transform.rotation) * gripPoint.rotation
            : Quaternion.identity;
        Quaternion targetRotation = hand.rotation * Quaternion.Inverse(gripRotationOffset);

        transform.rotation = targetRotation;
        transform.position = hand.position - transform.TransformVector(localGripPosition);

        rb.position = transform.position;
        rb.rotation = transform.rotation;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        grabJoint = gameObject.AddComponent<FixedJoint>();
        grabJoint.autoConfigureConnectedAnchor = false;
        grabJoint.anchor = gripPoint != null ? localGripPosition : Vector3.zero;
        grabJoint.connectedAnchor = Vector3.zero;
        grabJoint.connectedBody = hand;

        return true;
    }

    public void Fire(BulletPoolManager bulletPool, float muzzleVelocity, float damage)
    {
        if (bulletPool == null)
        {
            Debug.LogError("Cannot fire: no BulletPoolManager exists in the scene.", this);
            return;
        }

        Transform muzzle = muzzlePoint != null ? muzzlePoint : transform;
        Vector3 direction = muzzle.forward;
        Vector3 origin;
        if (muzzlePoint != null)
        {
            origin = muzzle.position + direction * 0.05f;
        }
        else
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            Vector3 extents = bounds.extents;
            float forwardExtent = Mathf.Abs(direction.x) * extents.x +
                                  Mathf.Abs(direction.y) * extents.y +
                                  Mathf.Abs(direction.z) * extents.z;
            origin = bounds.center + direction * (forwardExtent + 0.05f);
        }

        bulletPool.Spawn(origin, direction * muzzleVelocity, damage);
    }

    public void Release(Vector3 handVelocity)
    {
        if (!IsGrabbed)
            return;

        Destroy(grabJoint);
        grabJoint = null;

        rb.linearVelocity = handVelocity;
        IsGrabbed = false;
    }
}
