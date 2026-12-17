using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class GrabbableObject : MonoBehaviour
{
	[Header("Weapon References")]
	[SerializeField] private Transform gripPoint;
	[SerializeField] private Transform muzzlePoint;

	[Header("Hand Rotation Offsets")]
	[Tooltip("Adjust these values so the weapon points forward when held in each hand.")]
	[SerializeField] private Vector3 rightHandRotationOffset;
	[SerializeField] private Vector3 leftHandRotationOffset;

	[Header("Firing")]
	[Tooltip("How long (seconds) the gun stays pointed at the camera direction after a shot.")]
	[SerializeField] private float alignAfterShotTime = 0.3f;

	private Rigidbody rb;
	private Collider[] ownColliders;
	private Transform heldHand;

	private Vector3 handLocalPosition;
	private Quaternion handLocalRotation;
	private Quaternion muzzleLocalRotation;

	private Vector3 originalWorldScale;
	private bool originalIsKinematic;
	private bool originalUseGravity;

	// Aiming / camera alignment
	private Transform aimCamera;
	private Transform aimPosition;
	private bool wantsAim;
	private float alignUntil;
	private float aimBlend;    // 0 = at hand, 1 = at aim position
	private float alignBlend;  // 0 = hand rotation, 1 = muzzle points along camera forward
	private float aimFollowSpeed = 15f;

	public bool IsGrabbed { get; private set; }

	private void Awake()
	{
		rb = GetComponent<Rigidbody>();
		ownColliders = GetComponentsInChildren<Collider>();

		originalWorldScale = transform.lossyScale;
		originalIsKinematic = rb.isKinematic;
		originalUseGravity = rb.useGravity;

		rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
		rb.interpolation = RigidbodyInterpolation.Interpolate;
	}

	public bool Grab(Rigidbody handRb, bool isLeftHand = false)
	{
		if (IsGrabbed || handRb == null)
			return false;

		IsGrabbed = true;
		heldHand = handRb.transform;

		// Use the transform (always up to date) instead of rb.position (can lag a physics step).
		Vector3 handPos = heldHand.position;
		Quaternion handRot = heldHand.rotation;

		Vector3 localGripPosition = gripPoint != null
			? transform.InverseTransformPoint(gripPoint.position)
			: Vector3.zero;

		Quaternion localGripRotation = gripPoint != null
			? Quaternion.Inverse(transform.rotation) * gripPoint.rotation
			: Quaternion.identity;

		transform.SetParent(null, true);
		transform.localScale = originalWorldScale;

		Vector3 handOffset = isLeftHand ? leftHandRotationOffset : rightHandRotationOffset;

		transform.rotation = handRot * Quaternion.Euler(handOffset) * Quaternion.Inverse(localGripRotation);
		transform.position = handPos - transform.TransformVector(localGripPosition);

		handLocalPosition = heldHand.InverseTransformPoint(transform.position);
		handLocalRotation = Quaternion.Inverse(handRot) * transform.rotation;

		muzzleLocalRotation = muzzlePoint != null
			? Quaternion.Inverse(transform.rotation) * muzzlePoint.rotation
			: Quaternion.identity;

		rb.linearVelocity = Vector3.zero;
		rb.angularVelocity = Vector3.zero;
		rb.useGravity = false;
		rb.isKinematic = true;

		rb.position = transform.position;
		rb.rotation = transform.rotation;

		ResetAimState();
		return true;
	}

	/// <summary>
	/// Called every frame by WeaponManager while the gun is held.
	/// aimPos is a Transform (child of the camera) that marks where the gun goes while aiming.
	/// </summary>
	public void SetAiming(bool aiming, Transform cameraTransform, Transform aimPos, float followSpeed)
	{
		aimCamera = cameraTransform;
		aimPosition = aimPos;
		wantsAim = aiming && cameraTransform != null && aimPos != null;
		aimFollowSpeed = Mathf.Max(0.1f, followSpeed);
	}

	private void FixedUpdate()
	{
		if (!IsGrabbed || heldHand == null)
			return;

		Vector3 targetPos = heldHand.TransformPoint(handLocalPosition);
		Quaternion targetRot = heldHand.rotation * handLocalRotation;

		bool hasCamera = aimCamera != null;
		bool aiming = wantsAim && hasCamera && aimPosition != null;
		bool aligning = hasCamera && (aiming || Time.time < alignUntil);

		float step = aimFollowSpeed * Time.fixedDeltaTime;
		aimBlend = Mathf.MoveTowards(aimBlend, aiming ? 1f : 0f, step);
		alignBlend = Mathf.MoveTowards(alignBlend, aligning ? 1f : 0f, step);

		// Move to the aim position transform (right mouse button).
		if (aimBlend > 0f && aimPosition != null)
			targetPos = Vector3.Lerp(targetPos, aimPosition.position, Mathf.SmoothStep(0f, 1f, aimBlend));

		// Make the muzzle point exactly along the camera's forward direction (aiming or just fired).
		if (alignBlend > 0f && hasCamera)
		{
			Quaternion camRot = aimCamera.rotation * Quaternion.Inverse(muzzleLocalRotation);
			targetRot = Quaternion.Slerp(targetRot, camRot, Mathf.SmoothStep(0f, 1f, alignBlend));
		}

		transform.localScale = originalWorldScale;

		rb.MovePosition(targetPos);
		rb.MoveRotation(targetRot);
	}

	public void Release(Vector3 throwVelocity)
	{
		if (!IsGrabbed)
			return;

		IsGrabbed = false;
		heldHand = null;
		ResetAimState();

		transform.localScale = originalWorldScale;

		rb.isKinematic = originalIsKinematic;
		rb.useGravity = originalUseGravity;

		if (!rb.isKinematic)
		{
			rb.linearVelocity = throwVelocity;
			rb.angularVelocity = Vector3.zero;
		}
	}

	private void ResetAimState()
	{
		wantsAim = false;
		aimCamera = null;
		aimPosition = null;
		aimBlend = 0f;
		alignBlend = 0f;
		alignUntil = 0f;
	}

	/// <summary>
	/// Spawns a bullet at the muzzle and sends it toward where the camera is looking.
	/// </summary>
	public bool FireBullet(
		GameObject bulletPrefab,
		float speed,
		float damage,
		Transform cameraTransform,
		float convergeDistance,
		Collider[] ignoreColliders)
	{
		if (bulletPrefab == null)
		{
			Debug.LogError($"Cannot fire {name}: bullet prefab is not assigned.", this);
			return false;
		}

		Transform muzzle = muzzlePoint != null ? muzzlePoint : transform;

		Vector3 dir;
		if (cameraTransform != null)
		{
			// Aim at the point the camera is looking at, so the bullet lands where the crosshair is.
			Vector3 target = cameraTransform.position + cameraTransform.forward * convergeDistance;
			dir = (target - muzzle.position).normalized;

			aimCamera = cameraTransform;
			alignUntil = Time.time + alignAfterShotTime; // gun swings to camera direction
		}
		else
		{
			dir = muzzle.forward;
		}

		Vector3 spawnPos = muzzle.position + dir * 0.05f;

		GameObject bulletObj = Instantiate(bulletPrefab, spawnPos, Quaternion.LookRotation(dir));

		Collider[] bulletColliders = bulletObj.GetComponentsInChildren<Collider>();
		foreach (Collider bc in bulletColliders)
		{
			foreach (Collider oc in ownColliders)
				if (oc != null) Physics.IgnoreCollision(bc, oc);

			if (ignoreColliders == null)
				continue;

			foreach (Collider ignoreCollider in ignoreColliders)
				if (ignoreCollider != null) Physics.IgnoreCollision(bc, ignoreCollider);
		}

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

		return true;
	}
}
