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

    [Header("Vertical Air Dash Settings")]
    [SerializeField] private float verticalDashForce = 15f;
    [SerializeField] private float verticalDashDuration = 0.15f;
    [SerializeField] private string dashTriggerName = "Dash";

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheckPoint;
    [SerializeField] private LayerMask groundLayer;

    [Header("Attack Settings")]
    [SerializeField] private int attackDamage = 20;
    [SerializeField] private float attackWidth = 1.5f;
    [SerializeField] private float attackHeightMultiplier = 1f;
    [SerializeField] private float forwardOffset = 0.35f;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField] private string attackTriggerName = "Attack";

    [Header("References")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private BoxCollider2D boxCollider;

    [Header("Coin Settings")]
    private int coinCounter = 0;
    [SerializeField] private TextMeshProUGUI coinText;

    [Header("Animation Settings")]
    [SerializeField] private Animator anim;

    // Input Actions - using your PlayerActionMap asset
    private PlayerActionMap inputActions;
    private InputAction moveAction;
    private InputAction jumpAction;

    // Movement, Dash & Attack state
    private Vector2 moveInput;
    private bool isJumping;
    private bool isGrounded;
    private bool canAirDash;
    private float verticalDashTimer;
    private float originalGravityScale;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (boxCollider == null)
            boxCollider = GetComponent<BoxCollider2D>();

        if (anim == null)
            anim = GetComponent<Animator>();

        originalGravityScale = rb.gravityScale;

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

        UpdateVerticalDashState();
        CheckGrounded();
        ApplyJumpPhysics();
        CheckAttackInput();
        CheckVerticalDashInput();
    }

    private void FixedUpdate()
    {
        MovePlayer();
    }

    private void CheckAttackInput()
    {
        if (Keyboard.current != null &&
           (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame))
        {
            PerformAttack();
        }
    }

    private void CheckVerticalDashInput()
    {
        if (Keyboard.current != null &&
           (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame))
        {
            if (!isGrounded && canAirDash)
            {
                PerformVerticalDash();
            }
        }
    }

    private void PerformVerticalDash()
    {
        canAirDash = false;
        isJumping = true;
        verticalDashTimer = verticalDashDuration;

        // Corta a gravidade temporariamente e aplica o impulso vertical de forma instantânea
        rb.gravityScale = 0f;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, verticalDashForce);

        if (anim != null && !string.IsNullOrEmpty(dashTriggerName))
        {
            anim.ResetTrigger(dashTriggerName);
            anim.SetTrigger(dashTriggerName);
        }
    }

    private void UpdateVerticalDashState()
    {
        if (verticalDashTimer > 0f)
        {
            verticalDashTimer -= Time.deltaTime;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, verticalDashForce);

            if (verticalDashTimer <= 0f)
            {
                rb.gravityScale = originalGravityScale;
            }
        }
    }

    private void PerformAttack()
    {
        if (anim != null && !string.IsNullOrEmpty(attackTriggerName))
        {
            anim.SetTrigger(attackTriggerName);
        }

        Vector2 origin = GetAttackOrigin();
        Vector2 size = GetAttackBoxSize();
        Collider2D[] hitEnemies = Physics2D.OverlapBoxAll(origin, size, 0f, enemyLayer);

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

    private float GetCharacterHeight()
    {
        float scaleY = Mathf.Abs(transform.lossyScale.y);

        if (boxCollider != null)
            return Mathf.Max(0.1f, boxCollider.size.y * scaleY);

        if (spriteRenderer != null && spriteRenderer.sprite != null)
            return Mathf.Max(0.1f, spriteRenderer.sprite.bounds.size.y * scaleY);

        return 1f;
    }

    private Vector2 GetAttackBoxSize()
    {
        float height = GetCharacterHeight() * attackHeightMultiplier;
        return new Vector2(Mathf.Max(0.1f, attackWidth), Mathf.Max(0.1f, height));
    }

    private Vector2 GetAttackOrigin()
    {
        bool facingLeft = spriteRenderer != null && spriteRenderer.flipX;
        float dir = facingLeft ? -1f : 1f;
        Vector2 size = GetAttackBoxSize();

        float scaleX = Mathf.Abs(transform.lossyScale.x);
        float scaleY = Mathf.Abs(transform.lossyScale.y);

        float centerX = boxCollider != null
            ? transform.position.x + (boxCollider.offset.x * scaleX)
            : transform.position.x;

        float centerY = boxCollider != null
            ? transform.position.y + (boxCollider.offset.y * scaleY)
            : transform.position.y;

        float halfBodyWidth = boxCollider != null
            ? (boxCollider.size.x * scaleX) * 0.5f
            : 0.3f;

        float originX = centerX + dir * (halfBodyWidth + forwardOffset + (size.x * 0.5f));
        return new Vector2(originX, centerY);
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

        if (isGrounded)
        {
            canAirDash = true;
            if (verticalDashTimer <= 0f)
            {
                rb.gravityScale = originalGravityScale;
            }
        }

        if (anim != null)
        {
            anim.SetBool("Isground", isGrounded);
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
        // Não aplica modificadores de queda/salto curto durante o dash vertical
        if (verticalDashTimer > 0f)
            return;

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
            canAirDash = true;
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

        // Front attack rectangle with character height and wider horizontal reach
        Gizmos.color = Color.yellow;
        Vector3 origin = GetAttackOrigin();
        Vector2 size = GetAttackBoxSize();
        Gizmos.DrawWireCube(origin, new Vector3(size.x, size.y, 0.1f));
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