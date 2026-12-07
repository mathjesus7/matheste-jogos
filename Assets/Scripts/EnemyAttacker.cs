
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyAttacker : MonoBehaviour
{
    [Header("Vida do Boss")]
    public int vidaMaxima = 500;
    public int vidaAtual;
    public Slider barraDeVida;
    public float tempoParaDestruir = 2f;

    [Header("Deteccao")]
    public Transform player;
    public float distanciaDeteccao = 12f;
    public float distanciaAtaque = 2f;
    public float toleranciaAltura = 2f;

    [Header("Perseguicao")]
    public float velocidade = 3f;

    [Header("Ataque e Investida")]
    public int dano = 20;
    public float tempoPreparacao = 0.5f;
    public float velocidadeInvestida = 10f;
    public float duracaoInvestida = 0.35f;
    public float distanciaMaximaDano = 2.5f;

    [Header("Recuo")]
    public float velocidadeRecuo = 7f;
    public float duracaoRecuo = 0.3f;
    public float pausaDepoisDoGolpe = 0.2f;
    public float tempoEntreAtaques = 2f;

    [Header("Animacoes")]
    public Animator animator;
    public string animacaoAndando = "IsWalking";
    public string triggerAtaque = "Atacar";
    public string triggerMorte = "Morrer";

    [Header("Sprite")]
    public SpriteRenderer spriteRenderer;
    public bool imagemComecaViradaParaDireita = true;

    [Header("Referencias")]
    public Rigidbody2D rb;
    public Collider2D colisor;

    private bool perseguindo;
    private bool atacando;
    private bool morreu;
    private bool danoAplicadoNesteAtaque;
    private bool diagnosticoDistanciaExibido;

    private float proximoDebug = 0f;

    private float proximoAtaque;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (colisor == null)
            colisor = GetComponent<Collider2D>();

        vidaAtual = vidaMaxima;

        AtualizarBarraVida();
    }

    private void Start()
    {
        Debug.Log("ENEMY ATTACKER INICIADO!");

            // Mantenha o restante do seu Start() aqui.
        if (player == null)
        {
            GameObject objetoPlayer =
                GameObject.FindGameObjectWithTag("Player");

            if (objetoPlayer != null)
            {
                player = objetoPlayer.transform;
                Debug.Log("Boss encontrou o jogador!");
            }
            else
            {
                Debug.LogWarning(
                    "Boss não encontrou nenhum objeto com a tag Player!"
                );
            }
        }
    }

    private void Update()
    {
        if (player == null)
        {
            Debug.LogError("BOSS: Player não foi encontrado!");
            return;
        }

        float distanciaX = Mathf.Abs(player.position.x - transform.position.x);
        float distanciaY = Mathf.Abs(player.position.y - transform.position.y);

        if (Time.time >= proximoDebug)
        {
            Debug.Log(
                "BOSS DEBUG | Distância X: " + distanciaX.ToString("F2") +
                " | Distância Y: " + distanciaY.ToString("F2") +
                " | Atacando: " + atacando
            );

            proximoDebug = Time.time + 1f;
        }

        if (morreu)
            return;

        perseguindo = distanciaX <= distanciaDeteccao;

        if (!perseguindo)
        {
            rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
            animator.SetBool(animacaoAndando, false);
            return;
        }

        VirarParaJogador();

        if (atacando)
            return;

        if (distanciaX <= distanciaAtaque && distanciaY <= toleranciaAltura)
        {
            if (Time.time >= proximoAtaque)
                StartCoroutine(ExecutarAtaque());
        }
        else
        {
            PerseguirJogador();
        }
    }


    // =========================
    // MOVIMENTO
    // =========================

    private void PerseguirPlayer()
    {
        float direcao = Mathf.Sign(
            player.position.x - transform.position.x
        );

        rb.linearVelocity = new Vector2(
            direcao * velocidade,
            rb.linearVelocity.y
        );

        if (animator != null)
            animator.SetBool(animacaoAndando, true);
    }

    private void PararMovimento()
    {
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );
        }

        if (animator != null)
            animator.SetBool(animacaoAndando, false);
    }

    private void VirarParaPlayer()
    {
        if (spriteRenderer == null || player == null)
            return;

        bool jogadorEstaADireita =
            player.position.x > transform.position.x;

        spriteRenderer.flipX =
            imagemComecaViradaParaDireita
            ? !jogadorEstaADireita
            : jogadorEstaADireita;
    }

    // =========================
    // ATAQUE E INVESTIDA
    // =========================

    private IEnumerator ExecutarAtaque()
    {
        atacando = true;
        danoAplicadoNesteAtaque = false;
        diagnosticoDistanciaExibido = false;

        PararMovimento();

        if (player == null)
        {
            atacando = false;
            yield break;
        }

        float direcao = Mathf.Sign(
            player.position.x - transform.position.x
        );

        Debug.Log("Boss está preparando uma investida!");

        // PREPARACAO
        yield return new WaitForSeconds(tempoPreparacao);

        if (morreu)
            yield break;

        // ANIMACAO DE ATAQUE
        if (animator != null)
        {
            animator.ResetTrigger(triggerAtaque);
            animator.SetTrigger(triggerAtaque);
        }

        Debug.Log("Boss está avançando!");

        // INVESTIDA E DANO
        yield return Investir(
            direcao,
            velocidadeInvestida,
            duracaoInvestida,
            true
        );

        if (morreu)
            yield break;

        // PAUSA DEPOIS DO GOLPE
        PararMovimento();

        yield return new WaitForSeconds(pausaDepoisDoGolpe);

        if (morreu)
            yield break;

        // RECUO
        Debug.Log("Boss está recuando!");

        yield return Investir(
            -direcao,
            velocidadeRecuo,
            duracaoRecuo,
            false
        );

        if (morreu)
            yield break;

        PararMovimento();

        atacando = false;

        proximoAtaque = Time.time + tempoEntreAtaques;

        Debug.Log("Boss terminou o ataque!");
    }

    private IEnumerator Investir(
        float direcao,
        float velocidadeMovimento,
        float duracao,
        bool aplicarDano)
    {
        float tempo = 0f;

        while (tempo < duracao)
        {
            if (morreu)
                yield break;

            rb.linearVelocity = new Vector2(
                direcao * velocidadeMovimento,
                rb.linearVelocity.y
            );

            tempo += Time.deltaTime;

            // VERIFICA O ACERTO DURANTE TODA A INVESTIDA
            if (aplicarDano && !danoAplicadoNesteAtaque)
            {
                AplicarDano();
            }

            yield return null;
        }

        if (aplicarDano && !danoAplicadoNesteAtaque)
            AplicarDano();

        PararMovimento();
    }

    // =========================
    // DANO AO JOGADOR
    // =========================

    public void AplicarDano()
    {
        if (!atacando || morreu || player == null ||
            danoAplicadoNesteAtaque)
            return;

        float distanciaX = Mathf.Abs(
            player.position.x - transform.position.x
        );

        float distanciaY = Mathf.Abs(
            player.position.y - transform.position.y
        );

        // PROCURA O CONTROLADOR DO JOGADOR
        PlatformController vida =
            player.GetComponent<PlatformController>();

        if (vida == null)
            vida = player.GetComponentInParent<PlatformController>();

        if (vida == null)
            vida = player.GetComponentInChildren<PlatformController>();

        if (vida == null)
        {
            Debug.LogError(
                "Boss não encontrou o PlatformController do jogador!"
            );
            return;
        }

        // VERIFICA A DISTANCIA DO GOLPE
        if (distanciaX <= distanciaMaximaDano &&
            distanciaY <= toleranciaAltura)
        {
            danoAplicadoNesteAtaque = true;

            Debug.Log(
                "BOSS ACERTOU! Distância X: " + distanciaX +
                " | Distância Y: " + distanciaY +
                " | Dano: " + dano
            );

            vida.ReceberDano(dano);
        }
        else if (!diagnosticoDistanciaExibido)
        {
            diagnosticoDistanciaExibido = true;

            Debug.LogWarning(
                "Boss tentou atacar, mas o jogador estava fora do alcance. " +
                "Distância X: " + distanciaX +
                " | Distância Y: " + distanciaY +
                " | Alcance X: " + distanciaMaximaDano +
                " | Alcance Y: " + toleranciaAltura
            );
        }
    }

    // =========================
    // RECEBER DANO
    // =========================

    public void TakeDamage(int quantidade)
    {
        if (morreu || quantidade <= 0)
            return;

        vidaAtual -= quantidade;

        vidaAtual = Mathf.Clamp(
            vidaAtual,
            0,
            vidaMaxima
        );

        AtualizarBarraVida();

        Debug.Log("Vida do Boss: " + vidaAtual);

        if (vidaAtual <= 0)
            Morrer();
    }

    private void AtualizarBarraVida()
    {
        if (barraDeVida != null)
        {
            barraDeVida.maxValue = vidaMaxima;
            barraDeVida.value = vidaAtual;
        }
    }

    // =========================
    // MORTE
    // =========================

    private void Morrer()
    {
        if (morreu)
            return;

        morreu = true;
        atacando = false;

        StopAllCoroutines();

        PararMovimento();

        if (rb != null)
            rb.simulated = false;

        if (colisor != null)
            colisor.enabled = false;

        if (animator != null)
            animator.SetTrigger(triggerMorte);

        Debug.Log("Boss derrotado!");

        Destroy(gameObject, tempoParaDestruir);
    }


    void VirarParaJogador()
    {
        if (player == null || spriteRenderer == null)
            return;

        spriteRenderer.flipX = player.position.x > transform.position.x;
    }

    void PerseguirJogador()
    {
        if (player == null || rb == null)
            return;

        float direcao = Mathf.Sign(player.position.x - transform.position.x);

        rb.linearVelocity = new Vector2(
            direcao * velocidade,
            rb.linearVelocity.y
        );

        if (animator != null)
            animator.SetBool(animacaoAndando, true);
    }

}
