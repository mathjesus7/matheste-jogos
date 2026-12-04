using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlatformController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private float groundCheckRadius = 0.2f;
    [SerializeField] private float fallMultiplier = 2.5f;
    [SerializeField] private float lowJumpMultiplier = 2f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheckPoint;
    [SerializeField] private LayerMask groundLayer;

    [Header("Attack Settings")]
    [SerializeField] private int attackDamage = 20;
    [SerializeField] private float attackRange = 1.2f;
    [SerializeField] private float attackCooldown = 0.4f;
    [SerializeField] private Transform attackPoint;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private string attackTriggerName = "Attack";

    [Header("References")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Coin Settings")]
    private int coinCounter = 0;
    [SerializeField] private TextMeshProUGUI coinText;

    [Header("Animation Settings")]
    [SerializeField] private Animator anim;

    // Input Actions - using your PlayerActionMap asset
    private PlayerActionMap inputActions;
    private InputAction moveAction;
    private InputAction jumpAction;

    // Movement & Attack state
    private Vector2 moveInput;
    private bool isJumping;
    private bool isGrounded;
    private float nextAttackTime = 0f;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (anim == null)
            anim = GetComponent<Animator>();

        inputActions = new PlayerActionMap();
        moveAction = inputActions.Player.Move;
        jumpAction = inputActions.Player.Jump;
    }

    private void OnEnable()
    {
        moveAction.Enable();
        jumpAction.Enable();

        jumpAction.performed += OnJumpPerformed;
        jumpAction.canceled += OnJumpCanceled;
    }

    private void OnDisable()
    {
        jumpAction.performed -= OnJumpPerformed;
        jumpAction.canceled -= OnJumpCanceled;

        moveAction.Disable();
        jumpAction.Disable();
    }

    private void Update()
    {
        moveInput = moveAction.ReadValue<Vector2>();

        CheckGrounded();
        ApplyJumpPhysics();
        CheckAttackInput();
    }

    private void FixedUpdate()
    {
        MovePlayer();
    }

    private void CheckAttackInput()
    {
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame && Time.time >= nextAttackTime)
        {
            PerformAttack();
        }
    }

    private void PerformAttack()
    {
        nextAttackTime = Time.time + attackCooldown;

        if (anim != null && !string.IsNullOrEmpty(attackTriggerName))
        {
            anim.SetTrigger(attackTriggerName);
        }

        Vector2 origin = attackPoint != null
            ? (Vector2)attackPoint.position
            : (Vector2)transform.position + new Vector2(spriteRenderer != null && spriteRenderer.flipX ? -0.8f : 0.8f, 0f);

        Collider2D[] hitEnemies = Physics2D.OverlapCircleAll(origin, attackRange, enemyLayer);

        foreach (Collider2D enemy in hitEnemies)
        {
            EnemyController enemyController = enemy.GetComponent<EnemyController>();
            if (enemyController == null)
                enemyController = enemy.GetComponentInParent<EnemyController>();

            if (enemyController != null)
            {
                enemyController.TakeDamage(attackDamage);
            }
        }
    }

    private void CheckGrounded()
    {
        if (groundCheckPoint != null)
        {
            Collider2D[] colliders = Physics2D.OverlapCircleAll(
                groundCheckPoint.position,
                groundCheckRadius,
                groundLayer
            );
            isGrounded = colliders.Length > 0;
        }
        else
        {
            RaycastHit2D hit = Physics2D.Raycast(
                transform.position,
                Vector2.down,
                1.1f,
                groundLayer
            );
            isGrounded = hit.collider != null;
        }
    }

    private void MovePlayer()
    {
        rb.linearVelocity = new Vector2(
            moveInput.x * moveSpeed,
            rb.linearVelocity.y
        );

        if (anim != null)
        {
            anim.SetBool("IsWalking", Mathf.Abs(rb.linearVelocity.x) > 0.1f);
        }

        if (spriteRenderer != null)
        {
            if (rb.linearVelocity.x > 0.1f)
            {
                spriteRenderer.flipX = false; // Facing right
            }
            else if (rb.linearVelocity.x < -0.1f)
            {
                spriteRenderer.flipX = true; // Facing left
            }
        }
    }

    private void ApplyJumpPhysics()
    {
        if (rb.linearVelocity.y < 0)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1) * Time.deltaTime;
        }
        else if (rb.linearVelocity.y > 0 && !isJumping)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (lowJumpMultiplier - 1) * Time.deltaTime;
        }
    }

    private void OnJumpPerformed(InputAction.CallbackContext context)
    {
        if (isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            isJumping = true;
        }
    }

    private void OnJumpCanceled(InputAction.CallbackContext context)
    {
        isJumping = false;
    }

    private void OnDrawGizmosSelected()
    {
        // Ground check gizmo
        if (groundCheckPoint != null)
        {
            Gizmos.color = isGrounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(groundCheckPoint.position, groundCheckRadius);
        }
        else
        {
            Gizmos.color = isGrounded ? Color.green : Color.red;
            Gizmos.DrawRay(transform.position, Vector2.down * 1.1f);
        }

        // Attack range gizmo
        Gizmos.color = Color.yellow;
        Vector3 origin = attackPoint != null
            ? attackPoint.position
            : transform.position + new Vector3((spriteRenderer != null && spriteRenderer.flipX ? -0.8f : 0.8f), 0f, 0f);
        Gizmos.DrawWireSphere(origin, attackRange);
    }

    public void ChangeTextCoin()
    {
        coinCounter += 1;
        coinText.text = coinCounter.ToString() + " Coins";
    }

    public void Die()
    {
        Destroy(gameObject);
        ReloadCurrentScene();
    }

    public void ReloadCurrentScene()
    {
        string currentSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadSceneAsync(currentSceneName);
    }
}