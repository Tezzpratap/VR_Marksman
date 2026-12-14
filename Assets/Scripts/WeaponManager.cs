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

    private GrabbableObject leftGrabbed;
    private GrabbableObject rightGrabbed;

    private Vector3 prevLeftPos;
    private Vector3 prevRightPos;
    private Vector3 leftVel;
    private Vector3 rightVel;

    private InputAction leftGrabAction;
    private InputAction rightGrabAction;
    private InputAction fireAction;
    private InputAction reloadAction;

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
    }

    private void OnEnable()
    {
        leftGrabAction.Enable();
        rightGrabAction.Enable();
        fireAction.Enable();
        reloadAction.Enable();
    }

    private void OnDisable()
    {
        leftGrabAction.Disable();
        rightGrabAction.Disable();
        fireAction.Disable();
        reloadAction.Disable();
    }

    private void Start()
    {
        if (leftHandRb != null) prevLeftPos = leftHandRb.position;
        if (rightHandRb != null) prevRightPos = rightHandRb.position;
    }

    private void Update()
    {
        UpdateHandVelocities();
        HandleGrab(leftHandRb, ref leftGrabbed, leftGrabAction, leftVel);
        HandleGrab(rightHandRb, ref rightGrabbed, rightGrabAction, rightVel);

        if (reloadAction.WasPressedThisFrame())
            ReloadActiveWeapons();

        if (fireAction.WasPressedThisFrame())
            TryFireActiveWeapons();
    }

    private void UpdateHandVelocities()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);

        if (leftHandRb != null)
        {
            leftVel = (leftHandRb.position - prevLeftPos) / dt;
            prevLeftPos = leftHandRb.position;
        }

        if (rightHandRb != null)
        {
            rightVel = (rightHandRb.position - prevRightPos) / dt;
            prevRightPos = rightHandRb.position;
        }
    }

    private void HandleGrab(Rigidbody handRb, ref GrabbableObject held, InputAction action, Vector3 handVelocity)
    {
        if (handRb == null) return;

        if (action.WasPressedThisFrame() && held == null)
        {
            Collider[] hits = Physics.OverlapSphere(handRb.position, grabRadius);
            GrabbableObject closest = null;
            float bestDist = float.MaxValue;

            foreach (Collider col in hits)
            {
                GrabbableObject item = col.GetComponentInParent<GrabbableObject>();
                if (item == null || item.IsGrabbed)
                    continue;

                float d = Vector3.Distance(handRb.position, item.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    closest = item;
                }
            }

            if (closest != null && closest.Grab(handRb))
                held = closest;
        }
        else if (action.WasReleasedThisFrame() && held != null)
        {
            held.Release(handVelocity);
            held = null;
        }
    }

    private void TryFireActiveWeapons()
    {
        foreach (WeaponConfig w in weapons)
        {
            if (w.gunObject == null || !w.gunObject.IsGrabbed)
                continue;
            if (Time.time < w.nextFireTime || w.currentAmmo <= 0)
                continue;

            w.currentAmmo--;
            w.nextFireTime = Time.time + w.fireCooldown;
            w.gunObject.FireBullet(w.bulletPrefab, w.muzzleSpeed, w.damage);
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