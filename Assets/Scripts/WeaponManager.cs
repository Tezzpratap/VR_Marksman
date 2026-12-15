using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponManager : MonoBehaviour
{
	[Serializable]
	public class WeaponConfig
	{
		public string gunName = "Pistol";
		public GrabbableObject gunObject;
		public GameObject bulletPrefab;
		public float damage = 25f;
		public int magazineSize = 15;
		public float muzzleSpeed = 40f;
		public float fireCooldown = 0.2f;

		[HideInInspector] public int currentAmmo;
		[HideInInspector] public float nextFireTime;
	}

	[Header("Hands & Grab")]
	[SerializeField] private Rigidbody leftHandRb;
	[SerializeField] private Rigidbody rightHandRb;
	[SerializeField] private float grabRadius = 0.25f;

	[Header("Weapons")]
	[SerializeField] private List<WeaponConfig> weapons = new List<WeaponConfig>();

	[Header("Aiming")]
	[SerializeField] private Transform playerCamera;
	[Tooltip("Empty child of the camera. While the right mouse button is held, the gun moves to this transform.")]
	[SerializeField] private Transform aimPosition;
	[SerializeField] private float aimFollowSpeed = 15f;
	[Tooltip("Bullets are aimed at the point this far in front of the camera.")]
	[SerializeField] private float convergeDistance = 30f;

	private GrabbableObject leftGrabbed;
	private GrabbableObject rightGrabbed;
	private Collider[] playerColliders;

	private Vector3 prevLeftPos;
	private Vector3 prevRightPos;
	private Vector3 leftVel;
	private Vector3 rightVel;

	private InputAction leftGrabAction;
	private InputAction rightGrabAction;
	private InputAction fireAction;
	private InputAction reloadAction;
	private InputAction aimAction;

	private void Awake()
	{
		foreach (WeaponConfig w in weapons)
			w.currentAmmo = w.magazineSize;

		leftGrabAction = new InputAction("LeftGrab", InputActionType.Button);
		leftGrabAction.AddBinding("<Keyboard>/q");
		leftGrabAction.AddBinding("<XRController>{LeftHand}/gripPressed");

		rightGrabAction = new InputAction("RightGrab", InputActionType.Button);
		rightGrabAction.AddBinding("<Keyboard>/e");
		rightGrabAction.AddBinding("<XRController>{RightHand}/gripPressed");

		fireAction = new InputAction("Fire", InputActionType.Button);
		fireAction.AddBinding("<Mouse>/leftButton");
		fireAction.AddBinding("<XRController>{RightHand}/triggerPressed");
		fireAction.AddBinding("<XRController>{LeftHand}/triggerPressed");

		reloadAction = new InputAction("Reload", InputActionType.Button, "<Keyboard>/r");

		// Hold the right mouse button to aim.
		aimAction = new InputAction("Aim", InputActionType.Button, "<Mouse>/rightButton");
	}

	private void OnEnable()
	{
		leftGrabAction.Enable();
		rightGrabAction.Enable();
		fireAction.Enable();
		reloadAction.Enable();
		aimAction.Enable();
	}

	private void OnDisable()
	{
		leftGrabAction.Disable();
		rightGrabAction.Disable();
		fireAction.Disable();
		reloadAction.Disable();
		aimAction.Disable();
	}

	private void Start()
	{
		if (playerCamera == null && Camera.main != null)
			playerCamera = Camera.main.transform;

		List<Collider> colliders = new List<Collider>();
		if (leftHandRb != null)
			colliders.AddRange(leftHandRb.GetComponentsInChildren<Collider>());
		if (rightHandRb != null)
			colliders.AddRange(rightHandRb.GetComponentsInChildren<Collider>());

		CharacterController characterController = playerCamera != null
			? playerCamera.GetComponentInParent<CharacterController>()
			: null;
		if (characterController != null)
			colliders.AddRange(characterController.GetComponentsInChildren<Collider>());

		playerColliders = colliders.FindAll(collider => collider != null).ToArray();

		if (leftHandRb != null)
			prevLeftPos = leftHandRb.transform.position;

		if (rightHandRb != null)
			prevRightPos = rightHandRb.transform.position;
	}

	private void Update()
	{
		UpdateHandVelocities();

		HandleGrab(leftHandRb, ref leftGrabbed, leftGrabAction, leftVel, true);
		HandleGrab(rightHandRb, ref rightGrabbed, rightGrabAction, rightVel, false);

		UpdateAiming();

		if (reloadAction.WasPressedThisFrame())
			ReloadActiveWeapons();

		if (fireAction.IsPressed())
			TryFireActiveWeapons();
	}

	private void UpdateAiming()
	{
		bool aiming = aimAction.IsPressed() && playerCamera != null && aimPosition != null;

		foreach (WeaponConfig w in weapons)
		{
			if (w.gunObject == null || !w.gunObject.IsGrabbed)
				continue;

			w.gunObject.SetAiming(aiming, playerCamera, aimPosition, aimFollowSpeed);
		}
	}

	private void UpdateHandVelocities()
	{
		float dt = Mathf.Max(Time.deltaTime, 0.0001f);

		if (leftHandRb != null)
		{
			Vector3 p = leftHandRb.transform.position;
			leftVel = (p - prevLeftPos) / dt;
			prevLeftPos = p;
		}

		if (rightHandRb != null)
		{
			Vector3 p = rightHandRb.transform.position;
			rightVel = (p - prevRightPos) / dt;
			prevRightPos = p;
		}
	}

	private void HandleGrab(
		Rigidbody handRb,
		ref GrabbableObject held,
		InputAction action,
		Vector3 handVelocity,
		bool isLeftHand)
	{
		if (handRb == null)
			return;

		if (!action.WasPressedThisFrame())
			return;

		if (held != null)
		{
			held.Release(handVelocity);
			held = null;
			return;
		}

		Vector3 origin = handRb.transform.position;
		Collider[] hits = Physics.OverlapSphere(origin, grabRadius);
		GrabbableObject closest = null;
		float bestDist = float.MaxValue;

		foreach (Collider col in hits)
		{
			GrabbableObject item = col.GetComponentInParent<GrabbableObject>();

			if (item == null || item.IsGrabbed)
				continue;

			float d = Vector3.Distance(origin, item.transform.position);

			if (d < bestDist)
			{
				bestDist = d;
				closest = item;
			}
		}

		if (closest != null && closest.Grab(handRb, isLeftHand))
			held = closest;
	}

	private void TryFireActiveWeapons()
	{
		foreach (WeaponConfig w in weapons)
		{
			if (w.gunObject == null || !w.gunObject.IsGrabbed)
				continue;

			if (Time.time < w.nextFireTime || w.currentAmmo <= 0)
				continue;

			if (!w.gunObject.FireBullet(
				w.bulletPrefab,
				w.muzzleSpeed,
				w.damage,
				playerCamera,
				convergeDistance,
				playerColliders))
				continue;

			w.currentAmmo--;
			w.nextFireTime = Time.time + w.fireCooldown;
		}
	}

	private void ReloadActiveWeapons()
	{
		foreach (WeaponConfig w in weapons)
		{
			if (w.gunObject == null || !w.gunObject.IsGrabbed)
				continue;

			w.currentAmmo = w.magazineSize;
		}
	}
}