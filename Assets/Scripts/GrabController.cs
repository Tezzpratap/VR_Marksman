using UnityEngine;
using UnityEngine.InputSystem;

public class GrabController : MonoBehaviour
{
    [Header("Hands")]
    [SerializeField] private Rigidbody leftHandRb;
    [SerializeField] private Rigidbody rightHandRb;
    [SerializeField] private float grabRadius = 0.25f;

    private GrabbableObject leftGrabbed;
    private GrabbableObject rightGrabbed;

    private Vector3 prevLeftPos;
    private Vector3 prevRightPos;
    private Vector3 leftVel;
    private Vector3 rightVel;

    private InputAction leftGrabAction;
    private InputAction rightGrabAction;

    private void Awake()
    {
        leftGrabAction = new InputAction("LeftGrab", InputActionType.Button);
        leftGrabAction.AddBinding("<Keyboard>/q");
        leftGrabAction.AddBinding("<XRController>{LeftHand}/gripPressed");

        rightGrabAction = new InputAction("RightGrab", InputActionType.Button);
        rightGrabAction.AddBinding("<Keyboard>/e");
        rightGrabAction.AddBinding("<XRController>{RightHand}/gripPressed");
    }

    private void OnEnable()
    {
        leftGrabAction.Enable();
        rightGrabAction.Enable();
    }

    private void OnDisable()
    {
        leftGrabAction.Disable();
        rightGrabAction.Disable();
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
            GrabbableObject closest = FindClosestGrabbable(handRb.position);
            if (closest != null && closest.Grab(handRb))
                held = closest;
        }
        else if (action.WasReleasedThisFrame() && held != null)
        {
            held.Release(handVelocity);
            held = null;
        }
    }

    private GrabbableObject FindClosestGrabbable(Vector3 origin)
    {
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

        return closest;
    }
}