using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D))]
public class PlatformController : MonoBehaviour
{
    [SerializeField] private Slider healthSlider;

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

    [Header("Player Lives")]
    [SerializeField] private int maxLives = 5;
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private Image[] lifeIcons;

    [Header("Death Settings")]
    [SerializeField] private string deathTriggerName = "";

    [Header("References")]
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private BoxCollider2D boxCollider;

    [Header("Coin Settings")]
    private static int coinCounter = 0;
    private static int moedasNoCheckpoint = 0;

    [SerializeField] private TextMeshProUGUI coinText;

    [Header("Animation Settings")]
    [SerializeField] private Animator anim;

    // Input Actions
    private PlayerActionMap inputActions;
    private InputAction moveAction;
    private InputAction jumpAction;

    // Movement states
    private Vector2 moveInput;
    private bool isJumping;
    private bool isGrounded;
    private bool canAirDash;
    private bool isDead;

    // Dash states
    private float verticalDashTimer;
    private float originalGravityScale;

    // Player Lives
    public int CurrentLives { get; private set; }
    public int CurrentHealth { get; private set; }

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

        // Começa cada fase com 5 vidas.
        CurrentLives = maxLives;
        CurrentHealth = CurrentLives;

        UpdateHealthText();
        UpdateCoinText();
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
        if (isDead)
            return;

        moveInput = moveAction.ReadValue<Vector2>();

        CheckGrounded();
        CheckVerticalDashInput();
        UpdateVerticalDashState();

        ApplyJumpPhysics();
        CheckAttackInput();
    }

    private void FixedUpdate()
    {
        if (!isDead)
            MovePlayer();
    }

    // =========================
    // PLAYER LIVES
    // =========================

    public void ReceberDano(int quantidade)
    {
        if (isDead || quantidade <= 0)
            return;

        // Cada golpe válido remove exatamente uma vida.
        CurrentLives--;

        CurrentLives = Mathf.Clamp(CurrentLives, 0, maxLives);
        CurrentHealth = CurrentLives;

        UpdateHealthText();

        Debug.Log("Vidas restantes: " + CurrentLives);

        if (CurrentLives <= 0)
        {
            Die();
        }
    }

    public void Curar(int quantidade)
    {
        if (isDead || quantidade <= 0)
            return;

        CurrentLives += quantidade;
        CurrentLives = Mathf.Clamp(CurrentLives, 0, maxLives);

        CurrentHealth = CurrentLives;

        UpdateHealthText();
    }

    private void UpdateHealthText()
    {
        if (healthText != null)
        {
            healthText.text = "Vidas: " +
                CurrentLives + "/" + maxLives;
        }

        if (healthSlider != null)
        {
            healthSlider.maxValue = maxLives;
            healthSlider.value = CurrentLives;
        }

        if (lifeIcons != null)
        {
            for (int i = 0; i < lifeIcons.Length; i++)
            {
                if (lifeIcons[i] != null)
                {
                    lifeIcons[i].enabled = i < CurrentLives;
                }
            }
        }
    }

    // =========================
    // ATTACK
    // =========================

    private void CheckAttackInput()
    {
        if (Keyboard.current != null &&
            Keyboard.current.qKey.wasPressedThisFrame)
        {
            PerformAttack();
        }
    }

    private void PerformAttack()
    {
        if (anim != null && !string.IsNullOrEmpty(attackTriggerName))
            anim.SetTrigger(attackTriggerName);

        Vector2 origin = GetAttackOrigin();
        Vector2 size = GetAttackBoxSize();

        Collider2D[] hitEnemies = Physics2D.OverlapBoxAll(
            origin, size, 0f, enemyLayer
        );

        // Cada inimigo recebe dano apenas uma vez por golpe.
        var atingidos = new System.Collections.Generic.HashSet<MonoBehaviour>();

        foreach (Collider2D enemy in hitEnemies)
        {
            EnemyController patrulheiro =
                enemy.GetComponentInParent<EnemyController>();

            if (patrulheiro != null && atingidos.Add(patrulheiro))
                patrulheiro.TakeDamage(attackDamage);

            EnemyAttacker perseguidor =
                enemy.GetComponentInParent<EnemyAttacker>();

            if (perseguidor != null && atingidos.Add(perseguidor))
                perseguidor.TakeDamage(attackDamage);

            BossController boss =
                enemy.GetComponentInParent<BossController>();

            if (boss != null && atingidos.Add(boss))
                boss.TakeDamage(attackDamage);
        }

        // BossPerseguidor: procurado em todas as Layers.
        foreach (Collider2D col in Physics2D.OverlapBoxAll(origin, size, 0f))
        {
            BossPerseguidor perseguidorBoss =
                col.GetComponentInParent<BossPerseguidor>();

            if (perseguidorBoss != null && atingidos.Add(perseguidorBoss))
                perseguidorBoss.TakeDamage(attackDamage);
        }
    }

    // =========================
    // VERTICAL DASH
    // =========================

    private void CheckVerticalDashInput()
    {
        if (Keyboard.current == null)
            return;

        bool dashPressed =
            Keyboard.current.leftShiftKey.wasPressedThisFrame ||
            Keyboard.current.rightShiftKey.wasPressedThisFrame;

        if (dashPressed && !isGrounded && canAirDash &&
            verticalDashTimer <= 0f)
        {
            PerformVerticalDash();
        }
    }

    private void PerformVerticalDash()
    {
        canAirDash = false;
        isJumping = false;

        verticalDashTimer = verticalDashDuration;

        rb.gravityScale = 0f;

        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            verticalDashForce
        );

        if (anim != null && !string.IsNullOrEmpty(dashTriggerName))
        {
            anim.ResetTrigger(dashTriggerName);
            anim.SetTrigger(dashTriggerName);
        }

        Debug.Log("Vertical Dash ativado!");
    }

    private void UpdateVerticalDashState()
    {
        if (verticalDashTimer <= 0f)
            return;

        verticalDashTimer -= Time.deltaTime;

        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            verticalDashForce
        );

        if (verticalDashTimer <= 0f)
        {
            FinalizarDash();
        }
    }

    private void FinalizarDash()
    {
        verticalDashTimer = 0f;
        rb.gravityScale = originalGravityScale;

        Debug.Log("Dash finalizado!");
    }

    // =========================
    // GROUND CHECK
    // =========================

    private void CheckGrounded()
    {
        isGrounded = false;

        if (groundCheckPoint != null)
        {
            // Detecta qualquer Collider2D abaixo dos pés,
            // independentemente da Layer ou Tag.
            Collider2D[] colliders = Physics2D.OverlapCircleAll(
                groundCheckPoint.position,
                groundCheckRadius
            );

            foreach (Collider2D col in colliders)
            {
                if (col == null || col.isTrigger)
                    continue;

                if (col.attachedRigidbody == rb)
                    continue;

                isGrounded = true;
                break;
            }
        }
        else
        {
            float origemY = boxCollider != null
                ? boxCollider.bounds.min.y + 0.03f
                : transform.position.y;

            Vector2 origem = new Vector2(
                transform.position.x,
                origemY
            );

            RaycastHit2D hit = Physics2D.Raycast(
                origem,
                Vector2.down,
                0.15f
            );

            if (hit.collider != null &&
                !hit.collider.isTrigger &&
                hit.rigidbody != rb)
            {
                isGrounded = true;
            }
        }

        if (isGrounded)
        {
            canAirDash = true;

            if (verticalDashTimer > 0f)
                FinalizarDash();

            if (anim != null)
                anim.SetBool("Isground", true);
        }
        else
        {
            if (anim != null)
                anim.SetBool("Isground", false);
        }
    }

    // =========================
    // MOVEMENT
    // =========================

    private void MovePlayer()
    {
        rb.linearVelocity = new Vector2(
            moveInput.x * moveSpeed,
            rb.linearVelocity.y
        );

        if (anim != null)
        {
            anim.SetBool(
                "IsWalking",
                Mathf.Abs(rb.linearVelocity.x) > 0.1f
            );
        }

        if (spriteRenderer != null)
        {
            if (rb.linearVelocity.x > 0.1f)
                spriteRenderer.flipX = false;

            else if (rb.linearVelocity.x < -0.1f)
                spriteRenderer.flipX = true;
        }
    }

    // =========================
    // JUMP
    // =========================

    private void ApplyJumpPhysics()
    {
        if (verticalDashTimer > 0f)
            return;

        if (rb.linearVelocity.y < 0)
        {
            rb.linearVelocity += Vector2.up *
                Physics2D.gravity.y *
                (fallMultiplier - 1) *
                Time.deltaTime;
        }
        else if (rb.linearVelocity.y > 0 && !isJumping)
        {
            rb.linearVelocity += Vector2.up *
                Physics2D.gravity.y *
                (lowJumpMultiplier - 1) *
                Time.deltaTime;
        }
    }

    private void OnJumpPerformed(InputAction.CallbackContext context)
    {
        if (isGrounded && !isDead && verticalDashTimer <= 0f)
        {
            rb.linearVelocity = new Vector2(
                rb.linearVelocity.x,
                jumpForce
            );

            isJumping = true;
            canAirDash = true;
        }
    }

    private void OnJumpCanceled(InputAction.CallbackContext context)
    {
        isJumping = false;
    }

    // =========================
    // ATTACK BOX
    // =========================

    private float GetCharacterHeight()
    {
        float scaleY = Mathf.Abs(transform.lossyScale.y);

        if (boxCollider != null)
            return Mathf.Max(0.1f, boxCollider.size.y * scaleY);

        if (spriteRenderer != null && spriteRenderer.sprite != null)
            return Mathf.Max(
                0.1f,
                spriteRenderer.sprite.bounds.size.y * scaleY
            );

        return 1f;
    }

    private Vector2 GetAttackBoxSize()
    {
        float height = GetCharacterHeight() * attackHeightMultiplier;

        return new Vector2(
            Mathf.Max(0.1f, attackWidth),
            Mathf.Max(0.1f, height)
        );
    }

    private Vector2 GetAttackOrigin()
    {
        bool facingLeft = spriteRenderer != null &&
                          spriteRenderer.flipX;

        float dir = facingLeft ? -1f : 1f;

        Vector2 size = GetAttackBoxSize();

        float scaleX = Mathf.Abs(transform.lossyScale.x);
        float scaleY = Mathf.Abs(transform.lossyScale.y);

        float centerX = boxCollider != null
            ? transform.position.x + boxCollider.offset.x * scaleX
            : transform.position.x;

        float centerY = boxCollider != null
            ? transform.position.y + boxCollider.offset.y * scaleY
            : transform.position.y;

        float halfBodyWidth = boxCollider != null
            ? boxCollider.size.x * scaleX * 0.5f
            : 0.3f;

        float originX = centerX + dir *
            (halfBodyWidth + forwardOffset + size.x * 0.5f);

        return new Vector2(originX, centerY);
    }

    // =========================
    // COINS
    // =========================

    public void ChangeTextCoin()
    {
        coinCounter++;

        UpdateCoinText();

        Debug.Log("Moedas atuais: " + coinCounter);
    }

    private void UpdateCoinText()
    {
        if (coinText != null)
            coinText.text = coinCounter + " Coins";
    }

    // Salva o total de moedas ao atravessar uma porta.

    public static void SalvarMoedasCheckpoint()
    {
        moedasNoCheckpoint = coinCounter;

        CoinController.ConfirmarMoedasCheckpoint();

        Debug.Log("Checkpoint de moedas salvo: " + moedasNoCheckpoint);
    }


    // Recupera o total de moedas do último checkpoint.

    public static void RestaurarMoedasCheckpoint()
    {
        coinCounter = moedasNoCheckpoint;

        CoinController.RestaurarMoedasCheckpoint();

        Debug.Log("Moedas restauradas: " + coinCounter);
    }


    // =========================
    // DEATH
    // =========================

    public void Die()
    {
        if (isDead)
            return;

        isDead = true;

        Debug.Log("Jogador morreu!");

        // Se morrer no meio do dash, devolve a gravidade
        if (verticalDashTimer > 0f)
            FinalizarDash();

        rb.linearVelocity = Vector2.zero;

        if (anim != null)
        {
            anim.SetBool("IsWalking", false);

            if (!string.IsNullOrEmpty(deathTriggerName))
                anim.SetTrigger(deathTriggerName);
        }

        if (MortoScene.Instance == null)
        {
            Debug.LogWarning("Não havia MortoScene na cena. Criando um agora.");
            new GameObject("TelaMorto").AddComponent<MortoScene>();
        }

        MortoScene.Instance.Morrer();
    }

    public void ReloadCurrentScene()
    {
        PortaController.ReiniciarDoCheckpoint();
    }

    // =========================
    // GIZMOS
    // =========================

    private void OnDrawGizmosSelected()
    {
        if (groundCheckPoint != null)
        {
            Gizmos.color = isGrounded ? Color.green : Color.red;

            Gizmos.DrawWireSphere(
                groundCheckPoint.position,
                groundCheckRadius
            );
        }
        else
        {
            Gizmos.color = isGrounded ? Color.green : Color.red;

            Gizmos.DrawRay(
                transform.position,
                Vector2.down * 1.1f
            );
        }

        Gizmos.color = Color.yellow;

        Vector3 origin = GetAttackOrigin();
        Vector2 size = GetAttackBoxSize();

        Gizmos.DrawWireCube(
            origin,
            new Vector3(size.x, size.y, 0.1f)
        );
    }
    public void TakeDamage(int dano)
    {
        ReceberDano(dano);
    }
}