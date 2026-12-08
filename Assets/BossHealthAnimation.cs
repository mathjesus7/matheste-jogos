using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class BossPerseguidor : MonoBehaviour
{
    private enum Estado { Esperando, Perseguindo, Atacando, Morto }

    [Header("Referências")]
    [SerializeField] private PlatformController player; // se vazio, é procurado na cena
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator anim;
    [SerializeField] private Slider barraDeVida;        // opcional

    [Header("UI de Corações (opcional)")]
    [SerializeField] private Transform containerCoracoes;     // painel com Horizontal/Grid Layout Group
    [SerializeField] private Image prefabCoracao;            // Image com sprite do coração
    [SerializeField, Min(1)] private int vidaPorCoracao = 20; // ex.: 400 / 20 = 20 corações
    [SerializeField] private Color corFlashCoracao = Color.red;
    [SerializeField, Min(0.01f)] private float duracaoEfeitoCoracao = 0.18f;
    [SerializeField, Min(0f)] private float forcaTremorCoracao = 6f;

    [Header("Vida")]
    [SerializeField] private int vidaMaxima = 400;      // 20 golpes com dano 20

    [Header("Perseguição")]
    [SerializeField] private float velocidade = 3f;
    [SerializeField] private float distanciaAtivacao = 10f;
    [SerializeField] private bool spriteOlhaParaDireita = false;
    [SerializeField] private float distanciaParada = 1f; // espaço entre o boss e o player

    [Header("Limites da Arena (opcional)")]
    [SerializeField] private bool usarLimites = false;
    [SerializeField] private float limiteEsquerdo = -8f;
    [SerializeField] private float limiteDireito = 8f;

    [Header("Ataque")]
    [SerializeField, Min(1)] private int danoDoBoss = 1;     // vidas tiradas por golpe
    [SerializeField] private float alcanceAtaque = 2f;      // além da borda do boss
    [SerializeField] private float alturaAtaque = 1.5f;
    [SerializeField] private float ajusteAlturaAtaque = 0f; // sobe ou desce a área
    [SerializeField] private float tempoAviso = 0.6f;       // janela para o player reagir
    [SerializeField] private float tempoGolpe = 0.2f;       // área de dano ativa
    [SerializeField] private float tempoRecuperacao = 0.8f; // janela para o player bater
    [SerializeField] private float intervaloAtaque = 1f;

    [Header("Fase 2 (fúria)")]
    [SerializeField] private bool usarFase2 = true;
    [SerializeField, Range(0f, 1f)] private float vidaParaFase2 = 0.5f;
    [SerializeField] private float multiplicadorFase2 = 1.4f;

    [Header("Cores")]
    [SerializeField] private Color corAviso = Color.yellow;
    [SerializeField] private Color corDano = Color.red;

    [Header("Animações (nome do estado no Animator)")]
    [SerializeField] private string animParado = "bossfinal idle";
    [SerializeField] private string animAndando = "Walkfinalboss";
    [SerializeField] private string animAtaque = "atackfinalboss";
    [SerializeField] private string animMorte = "morrerfinalboss";

    [Header("Morte")]
    [SerializeField] private float tempoParaSumir = 1.5f;
    [SerializeField] private UnityEvent aoMorrer;           // ex.: abrir a porta
    [SerializeField] private string cenaAoMorrer = "Zerou"; // nome exato da cena

    private Rigidbody2D rb;
    private BoxCollider2D corpo;
    private Estado estado = Estado.Esperando;

    private int vidaAtual;
    private int direcao = 1;
    private float proximoAtaque;
    private float fimFlashDano;
    private bool avisando;
    private bool golpeando;
    private string animacaoAtual = "";
    private Color corOriginal = Color.white;

    private readonly List<Image> coracoesInstanciados = new List<Image>();
    private readonly List<Color> coresOriginaisCoracoes = new List<Color>();
    private readonly List<Vector2> posicoesOriginaisCoracoes = new List<Vector2>();
    private Coroutine rotinaEfeitoCoracoes;

    private bool EmFase2 => usarFase2 && vidaAtual <= vidaMaxima * vidaParaFase2;
    private float Ritmo => EmFase2 ? Mathf.Max(0.1f, multiplicadorFase2) : 1f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        corpo = GetComponent<BoxCollider2D>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (anim == null)
            anim = GetComponent<Animator>();

        // Kinematic + sólido: colide com o player, mas o player não o empurra.
        rb.bodyType = RigidbodyType2D.Kinematic;
        corpo.isTrigger = false;

        if (spriteRenderer != null)
            corOriginal = spriteRenderer.color;

        vidaAtual = vidaMaxima;

        if (barraDeVida != null)
            barraDeVida.maxValue = vidaMaxima;

        InicializarCoracoes();
        AtualizarUI();
        DefinirVisibilidadeUI(false);
    }

    private void Start()
    {
        // Garante que é o player da cena, e não um prefab arrastado no campo.
        if (player == null || !player.gameObject.scene.IsValid())
            player = FindAnyObjectByType<PlatformController>();

        if (player == null)
            Debug.LogError("BossPerseguidor: não achei o PlatformController na cena.");
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = Vector2.zero;
        bool andando = false;

        if (estado != Estado.Morto && player != null)
        {
            if (player.CurrentLives > 0)
            {
                // Usa o centro do collider: o pivô do sprite pode estar deslocado.
                Collider2D alvo = player.GetComponent<Collider2D>();
                float playerX = alvo != null
                    ? alvo.bounds.center.x
                    : player.transform.position.x;

                float dx = playerX - corpo.bounds.center.x;

                // Encara o player sempre, menos no instante do golpe.
                if (!golpeando && Mathf.Abs(dx) > 0.1f)
                    direcao = dx > 0f ? 1 : -1;

                if (estado == Estado.Esperando &&
                    Mathf.Abs(dx) <= distanciaAtivacao)
                {
                    Ativar();
                }

                if (estado == Estado.Perseguindo)
                    andando = Perseguir(dx);
            }
        }

        // Ataque e morte têm prioridade sobre andar e ficar parado.
        if (estado != Estado.Atacando && estado != Estado.Morto)
            Tocar(andando ? animAndando : animParado);
    }

    private void Ativar()
    {
        estado = Estado.Perseguindo;
        proximoAtaque = Time.time + intervaloAtaque;

        DefinirVisibilidadeUI(true);
        AtualizarUI();
        CapturarPosicoesOriginaisCoracoes();
    }

    // Retorna true se o boss andou neste passo da física.
    private bool Perseguir(float dx)
    {
        // Espaço livre entre a borda do boss e a borda do player.
        Collider2D corpoPlayer = player.GetComponent<Collider2D>();
        float metadePlayer = corpoPlayer != null ? corpoPlayer.bounds.extents.x : 0f;
        float espaco = Mathf.Abs(dx) - corpo.bounds.extents.x - metadePlayer;

        // Nunca para além do alcance do próprio ataque.
        float parada = Mathf.Min(distanciaParada, alcanceAtaque * 0.8f);

        // Perto o suficiente: para e ataca quando o intervalo acabar.
        int sentido = direcao;

        if (espaco <= parada)
        {
            if (Time.time >= proximoAtaque)
            {
                StartCoroutine(Atacar());
                return false;
            }

            // Se o player entrou no boss, ele recua. Senão, fica parado.
            if (espaco >= 0f)
                return false;

            sentido = -direcao;
        }

        float x = rb.position.x;
        float destino = x + sentido * velocidade * Ritmo * Time.fixedDeltaTime;

        if (usarLimites)
            destino = Mathf.Clamp(destino, limiteEsquerdo, limiteDireito);

        float velocidadeX = (destino - x) / Time.fixedDeltaTime;

        // Só o eixo X se move; a altura permanece a mesma.
        rb.linearVelocity = new Vector2(velocidadeX, 0f);

        return Mathf.Abs(velocidadeX) > 0.01f;
    }

    private void AtualizarFlip()
    {
        bool virar = (direcao > 0) != spriteOlhaParaDireita;

        // Scale X negativo já espelha o desenho, então compensa.
        if (transform.lossyScale.x < 0f)
            virar = !virar;

        spriteRenderer.flipX = virar;
    }

    private IEnumerator Atacar()
    {
        estado = Estado.Atacando;
        rb.linearVelocity = Vector2.zero;

        // 1) Aviso: a direção fica travada, então dá para desviar.
        avisando = true;
        Tocar(animAtaque); // começa junto com o aviso
        yield return new WaitForSeconds(tempoAviso / Ritmo);
        avisando = false;

        // 2) Golpe: acerta no máximo uma vez.
        golpeando = true;

        bool acertou = false;
        float tempo = 0f;

        while (tempo < tempoGolpe)
        {
            if (!acertou)
                acertou = TentarAcertar();

            tempo += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        golpeando = false;

        Debug.Log(acertou ? "Boss ACERTOU o player" : "Boss ERROU o golpe");

        // 3) Recuperação: o boss fica vulnerável e parado.
        yield return new WaitForSeconds(tempoRecuperacao / Ritmo * 0.5f);
        Tocar(animParado);
        yield return new WaitForSeconds(tempoRecuperacao / Ritmo * 0.5f);

        proximoAtaque = Time.time + intervaloAtaque / Ritmo;
        estado = Estado.Perseguindo;
    }

    private bool TentarAcertar()
    {
        GetAreaAtaque(out Vector2 centro, out Vector2 tamanho);

        foreach (Collider2D col in Physics2D.OverlapBoxAll(centro, tamanho, 0f))
        {
            PlatformController alvo =
                col.GetComponentInParent<PlatformController>();

            if (alvo != null)
            {
                // O player perde 1 vida por chamada, então repete.
                for (int i = 0; i < danoDoBoss; i++)
                    alvo.ReceberDano(1);

                return true;
            }
        }

        return false;
    }

    private void GetAreaAtaque(out Vector2 centro, out Vector2 tamanho)
    {
        BoxCollider2D box = corpo != null ? corpo : GetComponent<BoxCollider2D>();
        Bounds limites = box.bounds;

        // Vai do centro do boss até além da borda da frente.
        float largura = limites.extents.x + alcanceAtaque;

        // Cobre dos pés ao topo do boss, com folga abaixo dos pés.
        float baixo = limites.min.y - alturaAtaque * 0.5f + ajusteAlturaAtaque;
        float cima = limites.min.y +
            Mathf.Max(alturaAtaque, limites.size.y) + ajusteAlturaAtaque;

        tamanho = new Vector2(largura, cima - baixo);

        centro = new Vector2(
            limites.center.x + direcao * largura * 0.5f,
            (baixo + cima) * 0.5f
        );
    }

    // Chamado pelo ataque do PlatformController.
    public void TakeDamage(int dano)
    {
        Debug.Log("BossPerseguidor.TakeDamage chamado com dano: " + dano);

        if (estado == Estado.Morto || dano <= 0)
            return;

        if (estado == Estado.Esperando)
            Ativar();

        vidaAtual = Mathf.Max(0, vidaAtual - dano);
        fimFlashDano = Time.time + 0.1f;
        Debug.Log("Boss levou dano. Vida: " + vidaAtual + "/" + vidaMaxima);

        AtualizarUI();
        DispararEfeitoCoracoes();

        if (vidaAtual == 0)
            Morrer();
    }

    private void InicializarCoracoes()
    {
        if (containerCoracoes == null || prefabCoracao == null)
            return;

        foreach (Transform filho in containerCoracoes)
            Destroy(filho.gameObject);

        coracoesInstanciados.Clear();
        coresOriginaisCoracoes.Clear();
        posicoesOriginaisCoracoes.Clear();

        int quantidadeCoracoes = Mathf.Max(1, Mathf.CeilToInt((float)vidaMaxima / vidaPorCoracao));

        for (int i = 0; i < quantidadeCoracoes; i++)
        {
            Image coracao = Instantiate(prefabCoracao, containerCoracoes);
            coracoesInstanciados.Add(coracao);
            coresOriginaisCoracoes.Add(coracao.color);
            posicoesOriginaisCoracoes.Add(coracao.rectTransform.anchoredPosition);
        }

        Canvas.ForceUpdateCanvases();
        if (containerCoracoes is RectTransform rectContainer)
            LayoutRebuilder.ForceRebuildLayoutImmediate(rectContainer);

        CapturarPosicoesOriginaisCoracoes();
    }

    private void CapturarPosicoesOriginaisCoracoes()
    {
        for (int i = 0; i < coracoesInstanciados.Count; i++)
        {
            if (coracoesInstanciados[i] != null && i < posicoesOriginaisCoracoes.Count)
                posicoesOriginaisCoracoes[i] = coracoesInstanciados[i].rectTransform.anchoredPosition;
        }
    }

    private void DispararEfeitoCoracoes()
    {
        if (coracoesInstanciados.Count == 0 || !isActiveAndEnabled)
            return;

        if (containerCoracoes != null && !containerCoracoes.gameObject.activeInHierarchy)
            return;

        if (rotinaEfeitoCoracoes != null)
            StopCoroutine(rotinaEfeitoCoracoes);

        rotinaEfeitoCoracoes = StartCoroutine(AnimarFlashETremorCoracoes());
    }

    private IEnumerator AnimarFlashETremorCoracoes()
    {
        float tempoDecorrido = 0f;

        while (tempoDecorrido < duracaoEfeitoCoracao)
        {
            tempoDecorrido += Time.unscaledDeltaTime;
            float progresso = Mathf.Clamp01(tempoDecorrido / duracaoEfeitoCoracao);
            float decaimento = 1f - progresso;

            // Pulsa entre a cor de flash e a cor original durante a janela do efeito.
            float pulso = Mathf.Abs(Mathf.Sin(progresso * Mathf.PI * 3f));

            for (int i = 0; i < coracoesInstanciados.Count; i++)
            {
                Image img = coracoesInstanciados[i];
                if (img == null || !img.gameObject.activeInHierarchy)
                    continue;

                Color corBase = i < coresOriginaisCoracoes.Count ? coresOriginaisCoracoes[i] : Color.white;
                img.color = Color.Lerp(corBase, corFlashCoracao, pulso * decaimento);

                Vector2 posBase = i < posicoesOriginaisCoracoes.Count
                    ? posicoesOriginaisCoracoes[i]
                    : img.rectTransform.anchoredPosition;

                Vector2 offset = new Vector2(
                    Random.Range(-1f, 1f),
                    Random.Range(-1f, 1f)
                ) * (forcaTremorCoracao * decaimento);

                img.rectTransform.anchoredPosition = posBase + offset;
            }

            yield return null;
        }

        ResetarVisualCoracoes();
        rotinaEfeitoCoracoes = null;
    }

    private void ResetarVisualCoracoes()
    {
        for (int i = 0; i < coracoesInstanciados.Count; i++)
        {
            Image img = coracoesInstanciados[i];
            if (img == null)
                continue;

            if (i < coresOriginaisCoracoes.Count)
                img.color = coresOriginaisCoracoes[i];

            if (i < posicoesOriginaisCoracoes.Count)
                img.rectTransform.anchoredPosition = posicoesOriginaisCoracoes[i];
        }
    }

    private void AtualizarUI()
    {
        if (barraDeVida != null)
            barraDeVida.value = vidaAtual;

        if (coracoesInstanciados.Count == 0)
            return;

        for (int i = 0; i < coracoesInstanciados.Count; i++)
        {
            Image img = coracoesInstanciados[i];
            if (img == null)
                continue;

            int limiteVidaCoracao = i * vidaPorCoracao;
            bool coracaoAtivo = vidaAtual > limiteVidaCoracao;

            img.gameObject.SetActive(coracaoAtivo);
        }
    }

    private void DefinirVisibilidadeUI(bool visivel)
    {
        if (!visivel && rotinaEfeitoCoracoes != null)
        {
            StopCoroutine(rotinaEfeitoCoracoes);
            rotinaEfeitoCoracoes = null;
            ResetarVisualCoracoes();
        }

        if (barraDeVida != null)
            barraDeVida.gameObject.SetActive(visivel);

        if (containerCoracoes != null)
            containerCoracoes.gameObject.SetActive(visivel);
    }

    private void Morrer()
    {
        estado = Estado.Morto;
        StopAllCoroutines();
        rotinaEfeitoCoracoes = null;
        ResetarVisualCoracoes();

        avisando = false;
        fimFlashDano = 0f;
        rb.linearVelocity = Vector2.zero;
        corpo.enabled = false;

        if (spriteRenderer != null)
            spriteRenderer.color = corOriginal;

        DefinirVisibilidadeUI(false);

        Tocar(animMorte);
        aoMorrer?.Invoke();

        StartCoroutine(CarregarCenaFinal());
    }

    // Espera a animação de morte e depois troca de cena.
    private IEnumerator CarregarCenaFinal()
    {
        yield return new WaitForSecondsRealtime(tempoParaSumir);
        SceneManager.LoadScene(cenaAoMorrer);
    }

    // LateUpdate para a cor não ser sobrescrita pelo Animator.
    private void LateUpdate()
    {
        if (spriteRenderer == null || estado == Estado.Morto)
            return;

        // Aqui, depois do Animator, para o flip não ser desfeito.
        AtualizarFlip();

        if (Time.time < fimFlashDano)
            spriteRenderer.color = corDano;
        else if (avisando)
            spriteRenderer.color = corAviso;
        else
            spriteRenderer.color = corOriginal;
    }

    private void Tocar(string nome)
    {
        if (anim == null || string.IsNullOrEmpty(nome) || nome == animacaoAtual)
            return;

        animacaoAtual = nome;
        int hash = Animator.StringToHash(nome);

        if (anim.HasState(0, hash))
            anim.Play(hash, 0, 0f);
        else
            Debug.LogWarning("Boss: não existe o estado '" + nome + "' no Animator.");
    }

    private void OnDrawGizmosSelected()
    {
        if (GetComponent<BoxCollider2D>() == null)
            return;

        GetAreaAtaque(out Vector2 centro, out Vector2 tamanho);

        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(centro, tamanho);

        // Linha rosa: onde o boss acha que o player está.
        if (Application.isPlaying && player != null)
        {
            Collider2D alvo = player.GetComponent<Collider2D>();
            Vector3 ponto = alvo != null
                ? alvo.bounds.center
                : player.transform.position;

            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(corpo.bounds.center, ponto);
        }

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, distanciaAtivacao);
    }
}