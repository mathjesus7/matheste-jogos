using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyController : MonoBehaviour
{
    [Header("Patrulha")]
    [Min(0f)] public float velocity = 2f;
    [SerializeField, Min(0f)] private float distanciaParaCadaLado = 3f;

    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 1;

    [Header("Death Animation")]
    [SerializeField] private Animator anim;
    [SerializeField] private string dieTriggerName = "Die";
    [SerializeField] private float deathAnimationDuration = 0.8f;
    [SerializeField] private bool destroyAfterDeath = false;

    private Rigidbody2D rb;
    private float centroX;
    private float baseScaleX;
    private int direcao = 1;
    private int currentHealth;

    public bool isDead { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        if (anim == null)
            anim = GetComponent<Animator>();

        currentHealth = maxHealth;
    }

    private void Start()
    {
        centroX = rb.position.x;
        baseScaleX = Mathf.Abs(transform.localScale.x);
    }

    private void FixedUpdate()
    {
        if (isDead)
            return;

        float limiteEsquerdo = centroX - distanciaParaCadaLado;
        float limiteDireito = centroX + distanciaParaCadaLado;
        float xAtual = rb.position.x;

        // Vira quando chega a um passo de física do limite.
        float margem = velocity * Time.fixedDeltaTime;

        if (direcao == 1 && xAtual >= limiteDireito - margem)
            direcao = -1;
        else if (direcao == -1 && xAtual <= limiteEsquerdo + margem)
            direcao = 1;

        rb.linearVelocity = new Vector2(direcao * velocity, rb.linearVelocity.y);

        Vector3 escala = transform.localScale;
        escala.x = baseScaleX * direcao;
        transform.localScale = escala;
    }

    public void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - damage);
        Debug.Log($"{name} recebeu {damage} de dano. Vida restante: {currentHealth}");

        if (currentHealth == 0)
            Die();
    }

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;
        StopMovement();

        foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
        {
            col.enabled = false;
        }

        if (anim != null)
            anim.Play("Base Layer.die", 0, 0f);
    }

    private void StopMovement()
    {
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;
    }

    private IEnumerator FreezeLastSpriteRoutine()
    {
        yield return new WaitForSeconds(deathAnimationDuration);

        if (anim != null)
            anim.enabled = false;

        if (destroyAfterDeath)
            Destroy(gameObject);
    }
}