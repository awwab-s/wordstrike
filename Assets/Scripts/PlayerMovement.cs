using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float gravity = -9.81f;
    [SerializeField] private float gravityMultiplier = 2f;
    [SerializeField] private Transform playerCamera;
    [SerializeField] private InputActionProperty moveAction; 

    private CharacterController controller;
    private Vector3 velocity;
    private Vector3 moveDirection;
    private bool isGrounded;
    

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        moveAction.action.Enable();
    }

        private void OnEnable()
    {
        moveAction.action.Enable();
    }

    private void OnDisable()
    {
        moveAction.action.Disable();
    }

    private void Update()
    {
        isGrounded = controller.isGrounded;

        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }

        // Get input from new Input System
        Vector2 input = moveAction.action.ReadValue<Vector2>();
        
        // Movement direction relative to camera
        Vector3 right = playerCamera.right;
        Vector3 forward = Vector3.Scale(playerCamera.forward, new Vector3(1, 0, 1)).normalized;
        moveDirection = (right * input.x + forward * input.y).normalized;

        Vector3 move = moveDirection * moveSpeed;

        // Apply gravity
        velocity.y += gravity * gravityMultiplier * Time.deltaTime;

        // Combine movement and gravity
        controller.Move((move + velocity) * Time.deltaTime);
    }

    public void SetMovementEnabled(bool isEnabled)
    {
        if (isEnabled)
            moveAction.action.Enable();
        else
            moveAction.action.Disable();
    }
}
