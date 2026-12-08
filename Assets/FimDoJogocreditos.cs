using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Coloque este script em um objeto vazio na cena "Fim". Ele monta a tela sozinho.
public class TelaFinal : MonoBehaviour
{
    [Header("Textos")]
    public string titulo = "FIM";
    [TextArea(8, 20)]
    public string creditos =
        "CRÉDITOS\n\n" +
        "Criação do jogo\nSeu Nome\n\n" +
        "Programação\nSeu Nome\n\n" +
        "Arte\nSeu Nome\n\n" +
        "Música e sons\nSeu Nome\n\n" +
        "Obrigado por jogar!";
    public float velocidadeCreditos = 12f;

    [Header("Cena do menu (nome igual ao do Build Settings)")]
    public string menu = "Menu";

    [Header("Animação")]
    [Tooltip("Arraste aqui todas as imagens da sua animação")]
    public Texture2D[] imagensDoFundo;
    public float fpsFundo = 8f;
    public float fpsPersonagem = 8f;
    public float duracaoFade = 1.5f;

    Texture2D[] quadrosFundo, quadrosPersonagem;
    RawImage fundo, personagem;
    CanvasGroup conteudo;
    Font fonte;

    void Start()
    {
        Time.timeScale = 1f; // caso o jogo tenha sido pausado antes
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (imagensDoFundo != null && imagensDoFundo.Length > 0)
        {
            // usa as imagens do Inspector (o personagem já está desenhado nelas)
            quadrosFundo = imagensDoFundo.Where(t => t != null).OrderBy(t => t.name).ToArray();
            foreach (var t in quadrosFundo) t.filterMode = FilterMode.Point;
            quadrosPersonagem = new Texture2D[0];
        }
        else
        {
            quadrosFundo = Carregar("Fim/Fundo");
            quadrosPersonagem = Carregar("Fim/Personagem");
        }
#if UNITY_2022_2_OR_NEWER
        fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
        fonte = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
        MontarTela();
        CriarEventSystem();
        StartCoroutine(FadeIn());
    }

    void Update()
    {
        Animar(fundo, quadrosFundo, fpsFundo);
        Animar(personagem, quadrosPersonagem, fpsPersonagem);
        RolarCreditos();
    }

    static Texture2D[] Carregar(string pasta)
    {
        var quadros = Resources.LoadAll<Texture2D>(pasta).OrderBy(t => t.name).ToArray();
        foreach (var t in quadros) t.filterMode = FilterMode.Point;
        return quadros;
    }

    static void Animar(RawImage alvo, Texture2D[] quadros, float fps)
    {
        if (alvo == null || quadros.Length == 0) return;
        alvo.texture = quadros[(int)(Time.unscaledTime * fps) % quadros.Length];
    }

    void MontarTela()
    {
        var go = new GameObject("CanvasFim", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var escala = go.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(320, 180);
        escala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        // faixas escuras caso a tela não seja 16:9
        var preto = Novo<Image>("Preto", go.transform, Vector2.zero, Vector2.zero);
        preto.color = new Color32(7, 4, 15, 255);
        preto.rectTransform.anchorMin = Vector2.zero;
        preto.rectTransform.anchorMax = Vector2.one;

        var raiz = Novo<CanvasGroup>("Conteudo", go.transform, Vector2.zero, new Vector2(320, 180));
        conteudo = raiz;
        Esticar((RectTransform)raiz.transform); // ocupa a tela inteira
        var pai = raiz.transform;

        // o fundo cobre a tela toda sem distorcer (corta um pouco das bordas se precisar)
        fundo = Novo<RawImage>("Fundo", pai, Vector2.zero, Vector2.zero);
        var ajuste = fundo.gameObject.AddComponent<AspectRatioFitter>();
        ajuste.aspectRatio = 320f / 180f;
        ajuste.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

        // o personagem é filho do fundo: cresce junto e continua com os pés no chão
        personagem = Novo<RawImage>("Personagem", fundo.transform, Vector2.zero, Vector2.zero);
        var rtp = personagem.rectTransform;
        rtp.anchorMin = new Vector2(26f / 320f, 13f / 180f);
        rtp.anchorMax = new Vector2(154f / 320f, 141f / 180f);
        rtp.offsetMin = rtp.offsetMax = Vector2.zero;

        // sem imagens na pasta: esconde a camada para a sua própria animação aparecer atrás
        if (quadrosFundo.Length == 0)
        {
            preto.enabled = false;
            fundo.enabled = false;
        }
        if (quadrosPersonagem.Length == 0) personagem.enabled = false;

        var textoTitulo = Texto(pai, titulo, Vector2.zero, 30, new Color32(243, 228, 255, 255));
        Fixar(textoTitulo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -28)); // preso no topo

        // área onde os créditos sobem; o que passa dela fica escondido
        var area = Novo<RectMask2D>("AreaCreditos", pai, new Vector2(55, -15), new Vector2(170, 70));
        var texto = Texto(area.transform, creditos, Vector2.zero, 9, new Color32(233, 201, 255, 255));
        texto.verticalOverflow = VerticalWrapMode.Overflow;
        rolagem = texto.rectTransform;
        rolagem.sizeDelta = new Vector2(170, 0); // define a largura antes de medir a altura
        rolagem.sizeDelta = new Vector2(170, texto.preferredHeight);
        posicaoY = -(70 + rolagem.sizeDelta.y) / 2f; // começa logo abaixo da área
        rolagem.anchoredPosition = new Vector2(0, posicaoY);

        var botaoMenu = Botao(pai, "Voltar ao menu", 0, () => AbrirCena(menu));
        Fixar((RectTransform)botaoMenu.transform, new Vector2(0.5f, 0f), new Vector2(0, 15)); // preso embaixo
        botaoInicial = botaoMenu.gameObject;
    }

    GameObject botaoInicial;
    RectTransform rolagem;
    float posicaoY;

    void RolarCreditos()
    {
        if (rolagem == null) return;
        float limite = (70 + rolagem.sizeDelta.y) / 2f;
        posicaoY += velocidadeCreditos * Time.unscaledDeltaTime;
        if (posicaoY > limite) posicaoY = -limite; // recomeça
        rolagem.anchoredPosition = new Vector2(0, posicaoY);
    }

    static void Esticar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void Fixar(RectTransform rt, Vector2 ancora, Vector2 pos)
    {
        rt.anchorMin = rt.anchorMax = ancora;
        rt.anchoredPosition = pos;
    }

    static T Novo<T>(string nome, Transform pai, Vector2 pos, Vector2 tamanho) where T : Component
    {
        var go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tamanho;
        return go.AddComponent<T>();
    }

    Text Texto(Transform pai, string conteudoTexto, Vector2 pos, int tamanho, Color cor)
    {
        var t = Novo<Text>("Texto", pai, pos, new Vector2(300, tamanho + 8));
        t.font = fonte;
        t.text = conteudoTexto;
        t.fontSize = tamanho;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = cor;
        t.raycastTarget = false;
        t.gameObject.AddComponent<Outline>().effectColor = new Color32(74, 26, 112, 255);
        return t;
    }

    Button Botao(Transform pai, string rotulo, float y, UnityEngine.Events.UnityAction acao)
    {
        var img = Novo<Image>(rotulo, pai, new Vector2(0, y), new Vector2(90, 16));
        var botao = img.gameObject.AddComponent<Button>();
        var cores = botao.colors;
        cores.normalColor = new Color32(42, 18, 66, 255);
        cores.highlightedColor = new Color32(112, 48, 168, 255);
        cores.selectedColor = cores.highlightedColor;
        cores.pressedColor = new Color32(165, 84, 224, 255);
        botao.colors = cores;
        botao.onClick.AddListener(acao);
        Texto(img.transform, rotulo, Vector2.zero, 9, Color.white);
        return botao;
    }

    void CriarEventSystem()
    {
        if (EventSystem.current == null)
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }
    }

    IEnumerator FadeIn()
    {
        conteudo.alpha = 0f;
        conteudo.interactable = false;
        for (float t = 0f; t < duracaoFade; t += Time.unscaledDeltaTime)
        {
            conteudo.alpha = t / duracaoFade;
            yield return null;
        }
        conteudo.alpha = 1f;
        conteudo.interactable = true;
        // permite navegar com teclado ou controle
        EventSystem.current.SetSelectedGameObject(botaoInicial);
    }

    void AbrirCena(string nome)
    {
        if (Application.CanStreamedLevelBeLoaded(nome)) SceneManager.LoadScene(nome);
        else Debug.LogError("Cena '" + nome + "' não está no Build Settings.");
    }
}