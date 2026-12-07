using UnityEngine;

// Coloque no objeto "throne room_0" (o sprite da sala do boss).
// 1) Ajusta a imagem sem distorcer, cobrindo SEMPRE a câmera inteira.
// 2) Detecta a entrada do jogador pela posição (sem collider, para não atrapalhar o GroundCheck).
// 3) Ao entrar: fecha paredes invisíveis, trava a câmera e MANTÉM o jogador dentro da tela
//    (inclusive durante dash vertical) até o boss morrer.
[RequireComponent(typeof(SpriteRenderer))]
public class ArenaBoss : MonoBehaviour
{
    [Header("Referências (se vazias, o script acha sozinho)")]
    public Camera cameraPrincipal;
    public CameraController cameraController;
    public Transform jogador;                 // se vazio, procura o objeto com a tag Player

    [Header("Boss")]
    [Tooltip("Arraste o boss final. Quando ele for destruído ou desativado, a arena abre.")]
    public GameObject boss;
    public bool destravarCameraAoLiberar = true;

    public enum Enquadramento { Caber, Cobrir }

    [Header("Enquadramento")]
    [Tooltip("Caber: a imagem INTEIRA aparece e a arena é exatamente a imagem. Cobrir: preenche a tela e pode cortar as pontas.")]
    public Enquadramento modo = Enquadramento.Caber;
    [Tooltip("Só vale em Cobrir. 1.02 = imagem 2% maior que a tela.")]
    public float folga = 1.02f;

    [Header("Entrada")]
    public float margemEntrada = 3f;          // o jogador precisa andar isso para dentro da sala

    [Header("Teto")]
    [Tooltip("Sem parede no teto: o jogador desacelera suavemente antes de encostar (nada de bater a cabeça).")]
    public bool tetoSuave = true;
    [Tooltip("Distância do teto em que a subida começa a frear.")]
    public float zonaSuave = 1.5f;
    [Tooltip("Espaço mínimo que sobra entre a cabeça e o topo da tela.")]
    public float folgaTeto = 0.1f;

    [Header("Paredes invisíveis")]
    public float espessura = 2f;
    public bool criarChao = false;            // ligue só se a sala não tiver chão próprio
    [Range(0f, 0.5f)] public float alturaDoChao = 0.15f;

    [Header("Ao entrar na luta")]
    public GameObject[] ativarAoEntrar;       // barra de vida etc. (o boss já é ativado pelo campo acima)

    SpriteRenderer sr;
    GameObject paredes;
    Transform centroArena;
    BoxCollider2D esq, dir, teto, chao;
    Collider2D colJogador;
    SpriteRenderer srJogador;
    Rigidbody2D rbJogador;
    bool ativada, liberada, temBoss;
    float viewW, viewH, arenaW, arenaH, ultimaProporcao;
    Rect zonaEntrada;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (cameraPrincipal == null) cameraPrincipal = Camera.main;
        if (cameraController == null) cameraController = FindFirstObjectByType<CameraController>();
        if (jogador == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) jogador = p.transform;
        }
        if (jogador != null)
        {
            colJogador = jogador.GetComponent<Collider2D>();
            srJogador = jogador.GetComponentInChildren<SpriteRenderer>();
            rbJogador = jogador.GetComponent<Rigidbody2D>();
        }

        // Versão antiga criava um collider de gatilho aqui. Ele pode ser lido como "chão" pelo GroundCheck.
        foreach (var c in GetComponents<Collider2D>()) c.enabled = false;

        CriarParedes();
        Reconfigurar();
        paredes.SetActive(false);
    }

    void Update()
    {
        // Se a janela mudar de proporção, a sala se reajusta sozinha.
        if (Mathf.Abs(cameraPrincipal.aspect - ultimaProporcao) > 0.001f) Reconfigurar();

        if (!ativada && !liberada && jogador != null && zonaEntrada.Contains(jogador.position))
            Ativar();

        // Boss morreu (destruído ou desativado): abre a arena.
        if (ativada && !liberada && temBoss && (boss == null || !boss.activeInHierarchy))
            Liberar();
    }

    // Depois de toda a física e dos scripts do jogador: garante que ele nunca saia da tela,
    // não importa como o dash mova o personagem.
    void LateUpdate()
    {
        if (!ativada || liberada || jogador == null) return;

        Bounds b;
        if (colJogador != null && colJogador.enabled) b = colJogador.bounds;
        else if (srJogador != null) b = srJogador.bounds;
        else return;

        Vector3 c = centroArena.position;
        float l = c.x - arenaW / 2f, r = c.x + arenaW / 2f;
        float bt = c.y - arenaH / 2f, tp = c.y + arenaH / 2f;

        // Teto suave: perto do topo da tela a subida (pulo ou dash) vai freando até quase parar,
        // sem colisão. A velocidade é ajustada depois do seu PlayerController, então o dash dele
        // não precisa mudar.
        if (tetoSuave && rbJogador != null && rbJogador.linearVelocity.y > 0f)
        {
            float livre = tp - b.max.y - folgaTeto;           // espaço livre até o teto
            if (livre < zonaSuave)
            {
                float fator = Mathf.Clamp01(livre / zonaSuave);
                Vector2 vel = rbJogador.linearVelocity;
                vel.y *= fator;
                rbJogador.linearVelocity = vel;
            }
        }

        Vector3 delta = Vector3.zero;
        if (b.min.x < l) delta.x = l - b.min.x;
        else if (b.max.x > r) delta.x = r - b.max.x;
        if (b.min.y < bt) delta.y = bt - b.min.y;
        else if (b.max.y > tp) delta.y = tp - b.max.y;

        if (delta == Vector3.zero) return;

        jogador.position += delta;

        // Anula só a velocidade que empurrava para fora (evita "grudar" na borda).
        if (rbJogador != null)
        {
            Vector2 v = rbJogador.linearVelocity;
            if (delta.x > 0f && v.x < 0f) v.x = 0f;
            if (delta.x < 0f && v.x > 0f) v.x = 0f;
            if (delta.y > 0f && v.y < 0f) v.y = 0f;
            if (delta.y < 0f && v.y > 0f) v.y = 0f;
            rbJogador.linearVelocity = v;
        }
    }

    void CriarParedes()
    {
        centroArena = new GameObject("CentroArena").transform;

        paredes = new GameObject("ParedesArena");
        // "Ignore Raycast": as paredes ainda bloqueiam o corpo, mas ficam fora de
        // Raycasts/Overlaps comuns, então não contam como chão.
        paredes.layer = LayerMask.NameToLayer("Ignore Raycast");

        var mat = new PhysicsMaterial2D("SemAtrito") { friction = 0f, bounciness = 0f };
        esq = AddParede("Esquerda", mat);
        dir = AddParede("Direita", mat);
        if (!tetoSuave) teto = AddParede("Teto", mat);
        if (criarChao) chao = AddParede("Chao", mat);
    }

    BoxCollider2D AddParede(string nome, PhysicsMaterial2D mat)
    {
        var go = new GameObject(nome);
        go.layer = paredes.layer;
        go.transform.SetParent(paredes.transform, false);
        var b = go.AddComponent<BoxCollider2D>();
        b.sharedMaterial = mat;
        return b;
    }

    static void Posicionar(BoxCollider2D b, Vector2 pos, Vector2 tam)
    {
        b.transform.localPosition = pos;
        b.size = tam;
    }

    // Escala UNIFORME usando a proporção REAL da câmera: a imagem sempre cobre a tela.
    void Reconfigurar()
    {
        viewH = cameraPrincipal.orthographicSize * 2f;
        viewW = viewH * cameraPrincipal.aspect;
        ultimaProporcao = cameraPrincipal.aspect;

        Vector2 tam = sr.sprite.bounds.size;
        float s = CalcularEscala(viewW, viewH, tam);
        transform.localScale = new Vector3(s, s, 1f);

        Vector3 c = sr.bounds.center;
        centroArena.position = new Vector3(c.x, c.y, 0f);
        paredes.transform.position = c;

        // A arena é a parte da imagem que aparece na tela (em Caber, a imagem inteira).
        arenaW = Mathf.Min(viewW, sr.bounds.size.x);
        arenaH = Mathf.Min(viewH, sr.bounds.size.y);

        float hw = arenaW / 2f, hh = arenaH / 2f;
        Posicionar(esq, new Vector2(-hw - espessura / 2f, 0f), new Vector2(espessura, arenaH + espessura * 2f));
        Posicionar(dir, new Vector2(hw + espessura / 2f, 0f), new Vector2(espessura, arenaH + espessura * 2f));
        if (teto != null)
            Posicionar(teto, new Vector2(0f, hh + espessura / 2f), new Vector2(arenaW + espessura * 2f, espessura));
        if (chao != null)
            Posicionar(chao, new Vector2(0f, -hh + arenaH * alturaDoChao - espessura / 2f), new Vector2(arenaW + espessura * 2f, espessura));

        // Zona onde a luta começa: arena inteira menos a faixa da entrada.
        zonaEntrada = new Rect(c.x - hw + margemEntrada, c.y - hh, arenaW - margemEntrada, arenaH);
    }

    public void Ativar()
    {
        ativada = true;
        paredes.SetActive(true);

        if (cameraController != null)
        {
            cameraController.centroArena = centroArena;
            cameraController.travadoNaArena = true;
        }

        temBoss = boss != null;
        if (temBoss) boss.SetActive(true);

        foreach (var go in ativarAoEntrar)
            if (go != null) go.SetActive(true);
    }

    // Abre a arena (chamada automaticamente quando o boss morre; também pode ser chamada por outro script).
    public void Liberar()
    {
        liberada = true;
        paredes.SetActive(false);
        if (destravarCameraAoLiberar && cameraController != null) cameraController.travadoNaArena = false;
    }

    public void Desativar()
    {
        ativada = false;
        liberada = false;
        paredes.SetActive(false);
        if (cameraController != null) cameraController.travadoNaArena = false;
    }

    // Caber: a imagem inteira dentro da tela (sem cortar). Cobrir: preenche a tela (pode cortar).
    float CalcularEscala(float vw, float vh, Vector2 tam)
    {
        if (modo == Enquadramento.Caber)
            return Mathf.Min(vw / tam.x, vh / tam.y);
        return Mathf.Max(vw / tam.x, vh / tam.y) * folga;
    }

    // Aplica o ajuste no editor, para você ver a imagem sem apertar Play.
    // (clique com o botão direito no nome do componente > "Ajustar imagem agora")
    [ContextMenu("Ajustar imagem agora")]
    void AjustarNoEditor()
    {
        var cam = cameraPrincipal != null ? cameraPrincipal : Camera.main;
        var r = GetComponent<SpriteRenderer>();
        if (cam == null || r == null || r.sprite == null) return;

        float vh = cam.orthographicSize * 2f, vw = vh * cam.aspect;
        float s = CalcularEscala(vw, vh, r.sprite.bounds.size);
        transform.localScale = new Vector3(s, s, 1f);
    }

    // Vermelho: o que a câmera enquadra. Verde: a arena (a imagem). Amarelo: onde a luta começa.
    void OnDrawGizmosSelected()
    {
        var cam = cameraPrincipal != null ? cameraPrincipal : Camera.main;
        var r = GetComponent<SpriteRenderer>();
        if (cam == null || r == null || r.sprite == null) return;

        float vh = cam.orthographicSize * 2f, vw = vh * cam.aspect;
        Vector2 tam = r.sprite.bounds.size;
        float s = CalcularEscala(vw, vh, tam);
        float aw = Mathf.Min(vw, tam.x * s), ah = Mathf.Min(vh, tam.y * s);
        Vector3 c = r.bounds.center;

        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(c, new Vector3(vw, vh, 0f));
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(c, new Vector3(aw, ah, 0f));
        Gizmos.color = Color.yellow;
        float xe = c.x - aw / 2f + margemEntrada;
        Gizmos.DrawLine(new Vector3(xe, c.y - ah / 2f, 0f), new Vector3(xe, c.y + ah / 2f, 0f));
    }
}