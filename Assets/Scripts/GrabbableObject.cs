using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class GrabbableObject : MonoBehaviour
{
    [SerializeField] private Transform gripPoint;
    [SerializeField] private Transform muzzlePoint;

    private Rigidbody rb;
    private FixedJoint joint;

    public bool IsGrabbed { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    public bool Grab(Rigidbody handRb)
    {
        if (IsGrabbed || handRb == null)
            return false;

        IsGrabbed = true;

        Vector3 localGrip = gripPoint != null
            ? transform.InverseTransformPoint(gripPoint.position)
            : Vector3.zero;
        Quaternion gripOffset = gripPoint != null
            ? Quaternion.Inverse(transform.rotation) * gripPoint.rotation
            : Quaternion.identity;

        transform.rotation = handRb.rotation * Quaternion.Inverse(gripOffset);
        transform.position = handRb.position - transform.TransformVector(localGrip);

        rb.position = transform.position;
        rb.rotation = transform.rotation;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        joint = gameObject.AddComponent<FixedJoint>();
        joint.autoConfigureConnectedAnchor = false;
        joint.anchor = gripPoint != null ? localGrip : Vector3.zero;
        joint.connectedAnchor = Vector3.zero;
        joint.connectedBody = handRb;

        return true;
    }

    public void Release(Vector3 throwVelocity)
    {
        if (!IsGrabbed)
            return;

        if (joint != null)
            Destroy(joint);

        rb.linearVelocity = throwVelocity;
        IsGrabbed = false;
    }

    public void FireBullet(GameObject bulletPrefab, float speed, float damage)
    {
        if (bulletPrefab == null)
            return;

        Transform muzzle = muzzlePoint != null ? muzzlePoint : transform;
        Vector3 dir = muzzle.forward.normalized;
        Vector3 spawnPos = muzzle.position + dir * 0.05f;

        GameObject bulletObj = Instantiate(bulletPrefab, spawnPos, Quaternion.LookRotation(dir));

        PhysicsBullet bullet = bulletObj.GetComponent<PhysicsBullet>();
        if (bullet != null)
            bullet.SetDamage(damage);

        Rigidbody bulletRb = bulletObj.GetComponent<Rigidbody>();
        if (bulletRb != null)
        {
            bulletRb.useGravity = true;
            bulletRb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            bulletRb.linearVelocity = dir * speed;
        }
    }
}