using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class SimpleBoss : MonoBehaviour
{
    [Header("Area (Limites Esquerda e Direita)")]
    public float pontoEsquerda = -5f;
    public float pontoDireita = 5f;
    public float velocidade = 3f;

    [Header("Flip / Direcao do Sprite")]
    [Tooltip("Marque se o desenho original do sprite olha para a esquerda (padrao do Demon Slime).")]
    public bool spriteOlhaParaEsquerda = true;
    [Tooltip("Se marcado, vira usando localScale.x (vira filhos/hitboxes juntos) em vez de SpriteRenderer.flipX.")]
    public bool fliparUsandoScale = false;

    [Header("Vida")]
    public int vidaMaxima = 100;
    private int vidaAtual;

    [Header("Ataque")]
    public Transform jogador;
    public float distanciaAtaque = 1.8f;
    public float tempoEntreAtaques = 2f;
    public int dano = 20;
    public LayerMask camadaJogador;

    [Header("Componentes")]
    public Rigidbody2D rb;
    public SpriteRenderer spriteRenderer;
    public Animator anim;

    private int direcaoPatrulha = 1;
    private float timerAtaque = 0f;
    private Vector3 escalaInicial;

    void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (anim == null) anim = GetComponent<Animator>();

        escalaInicial = transform.localScale;

        if (jogador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jogador = p.transform;
        }

        vidaAtual = vidaMaxima;
    }

    void Update()
    {
        if (timerAtaque > 0f)
            timerAtaque -= Time.deltaTime;
    }

    void FixedUpdate()
    {
        bool jogadorNaArea = jogador != null &&
                             jogador.position.x >= pontoEsquerda &&
                             jogador.position.x <= pontoDireita;

        if (jogadorNaArea)
        {
            float distanciaX = jogador.position.x - transform.position.x;

            if (Mathf.Abs(distanciaX) <= distanciaAtaque)
            {
                Parar();
                VirarPara(distanciaX);

                if (timerAtaque <= 0f)
                {
                    Atacar();
                }
            }
            else
            {
                float dir = Mathf.Sign(distanciaX);
                float proximoX = rb.position.x + dir * velocidade * Time.fixedDeltaTime;

                if (proximoX >= pontoEsquerda && proximoX <= pontoDireita)
                {
                    Mover(dir);
                }
                else
                {
                    Parar();
                }
            }
        }
        else
        {
            Patrulhar();
        }
    }

    void Patrulhar()
    {
        if (transform.position.x >= pontoDireita)
            direcaoPatrulha = -1;
        else if (transform.position.x <= pontoEsquerda)
            direcaoPatrulha = 1;

        Mover(direcaoPatrulha);
    }

    void Mover(float dir)
    {
        rb.linearVelocity = new Vector2(dir * velocidade, rb.linearVelocity.y);
        VirarPara(dir);
        if (anim != null) anim.SetBool("IsWalking", true);
    }

    void Parar()
    {
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        if (anim != null) anim.SetBool("IsWalking", false);
    }

    void VirarPara(float dir)
    {
        if (Mathf.Abs(dir) <= 0.05f) return;

        bool indoParaDireita = dir > 0f;
        bool deveFlipar = spriteOlhaParaEsquerda ? indoParaDireita : !indoParaDireita;

        if (fliparUsandoScale)
        {
            float sinal = deveFlipar ? -1f : 1f;
            transform.localScale = new Vector3(Mathf.Abs(escalaInicial.x) * sinal, escalaInicial.y, escalaInicial.z);
        }
        else if (spriteRenderer != null)
        {
            spriteRenderer.flipX = deveFlipar;
        }
    }

    void Atacar()
    {
        timerAtaque = tempoEntreAtaques;
        if (anim != null) anim.SetTrigger("Attack");

        Collider2D[] alvos = Physics2D.OverlapCircleAll(transform.position, distanciaAtaque, camadaJogador);
        foreach (Collider2D alvo in alvos)
        {
            // alvo.GetComponent<PlatformController>()?.TakeDamage(dano);
        }
    }

    public void ReceberDano(int quantidade)
    {
        vidaAtual -= quantidade;
        if (vidaAtual <= 0)
        {
            Destroy(gameObject);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(new Vector3(pontoEsquerda, transform.position.y, 0f),
                        new Vector3(pontoDireita, transform.position.y, 0f));

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, distanciaAtaque);
    }
}