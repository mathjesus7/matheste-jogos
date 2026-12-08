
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
    [SerializeField] private bool destroyAfterDeath = false;

    private Rigidbody2D rb;
    private float centroX;
    private float baseScaleX;
    private int direcao = 1;
    private int currentHealth;

    private bool playerDentro;
    private bool podeDarDano = true;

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

        float margem = velocity * Time.fixedDeltaTime;

        if (direcao == 1 && xAtual >= limiteDireito - margem)
            direcao = -1;
        else if (direcao == -1 && xAtual <= limiteEsquerdo + margem)
            direcao = 1;

        rb.linearVelocity = new Vector2(
            direcao * velocity,
            rb.linearVelocity.y
        );

        Vector3 escala = transform.localScale;
        escala.x = baseScaleX * direcao;
        transform.localScale = escala;
    }

    // =========================
    // DANO AO JOGADOR
    // =========================

    private void OnCollisionEnter2D(Collision2D collision)
    {
        VerificarContatoComJogador(collision.gameObject);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
            podeDarDano = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        VerificarContatoComJogador(other.gameObject);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            podeDarDano = true;
    }

    private void VerificarContatoComJogador(GameObject objeto)
    {
        if (isDead || !podeDarDano)
            return;

        PlatformController player =
            objeto.GetComponentInParent<PlatformController>();

        if (player == null)
            return;

        podeDarDano = false;

        Debug.Log(name + " atingiu o jogador! Causando 1 coração de dano.");

        player.ReceberDano(1);
    }

    // =========================
    // RECEBER DANO
    // =========================

    public void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - damage);

        Debug.Log(
            $"{name} recebeu {damage} de dano. Vida restante: {currentHealth}"
        );

        if (currentHealth == 0)
            Die();
    }

    // =========================
    // MORTE
    // =========================

    private void Die()
    {
        if (isDead)
            return;

        isDead = true;

        foreach (Collider2D col in GetComponentsInChildren<Collider2D>(true))
        {
            col.enabled = false;
        }

        StopMovement();

        if (anim != null)
            anim.Play("Base Layer.enemydie", 0, 0f);

        if (destroyAfterDeath)
            StartCoroutine(SumirAposMorte());
    }

    private void StopMovement()
    {
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.bodyType = RigidbodyType2D.Kinematic;
    }

    private IEnumerator SumirAposMorte()
    {
        yield return new WaitForSeconds(1f);

        if (anim != null)
        {
            var estado = anim.GetCurrentAnimatorStateInfo(0);

            while (estado.IsName("Base Layer.enemydie") &&
                estado.normalizedTime < 1f)
            {
                yield return null;
                estado = anim.GetCurrentAnimatorStateInfo(0);
            }
        }

        var sprite = GetComponentInChildren<SpriteRenderer>();

        if (sprite != null)
        {
            Color corInicial = sprite.color;
            float duracao = 0.5f;
            float tempo = 0f;

            while (tempo < duracao)
            {
                tempo += Time.deltaTime;

                Color cor = corInicial;
                cor.a = Mathf.Lerp(corInicial.a, 0f, tempo / duracao);
                sprite.color = cor;

                yield return null;
            }
        }

        Destroy(gameObject);
    }
}
