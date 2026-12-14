using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private Transform playerCamera;
    [SerializeField] private Transform leftHand;
    [SerializeField] private Transform rightHand;
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float mouseSensitivity = 0.15f;

    private CharacterController controller;
    private float cameraPitch;
    private float verticalVelocity;

    private InputAction moveAction;
    private InputAction lookAction;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");

        lookAction = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
    }

    private void OnEnable()
    {
        moveAction.Enable();
        lookAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable();
        lookAction.Disable();
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
    }

    private void Update()
    {
        HandleCursorLock();
        Move();
        Look();
        UpdateHands();
    }

    private void HandleCursorLock()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (kb != null && kb.escapeKey.wasPressedThisFrame)
            Cursor.lockState = CursorLockMode.None;

        if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            Cursor.lockState = CursorLockMode.Locked;
    }

    private void Move()
    {
        Vector2 input = moveAction.ReadValue<Vector2>();

        Vector3 forward = playerCamera != null ? playerCamera.forward : transform.forward;
        Vector3 right = playerCamera != null ? playerCamera.right : transform.right;
        forward.y = 0f;
        right.y = 0f;

        Vector3 move = (forward.normalized * input.y + right.normalized * input.x).normalized;

        if (controller.isGrounded)
            verticalVelocity = -1f;
        else
            verticalVelocity += Physics.gravity.y * Time.deltaTime;

        move.y = verticalVelocity;
        controller.Move(move * moveSpeed * Time.deltaTime);
    }

    private void Look()
    {
        Mouse mouse = Mouse.current;
        if (Cursor.lockState != CursorLockMode.Locked || mouse == null)
            return;

        Vector2 delta = lookAction.ReadValue<Vector2>() * mouseSensitivity;
        transform.Rotate(Vector3.up * delta.x);

        if (playerCamera != null)
        {
            cameraPitch = Mathf.Clamp(cameraPitch - delta.y, -80f, 80f);
            playerCamera.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }
    }

    private void UpdateHands()
    {
        if (leftHand != null)
            leftHand.localPosition = new Vector3(-0.25f, -0.2f, 0.5f);
        if (rightHand != null)
            rightHand.localPosition = new Vector3(0.25f, -0.2f, 0.5f);
    }
}