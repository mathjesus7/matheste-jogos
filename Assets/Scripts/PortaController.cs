
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class PortaController : MonoBehaviour
{
    [SerializeField] private string ligacao;
    [SerializeField] private Sprite spriteAberto;
    [SerializeField] private Transform pontoDeChegada;

#if UNITY_EDITOR
    [SerializeField] private UnityEditor.SceneAsset cenaDestino;

    private void OnValidate()
    {
        if (cenaDestino == null)
        {
            caminhoDaCena = "";
            return;
        }

        string caminho = UnityEditor.AssetDatabase.GetAssetPath(cenaDestino);

        caminhoDaCena = caminho.EndsWith(".unity")
            ? caminho.Substring(0, caminho.Length - ".unity".Length)
            : "";
    }
#endif

    [SerializeField, HideInInspector]
    private string caminhoDaCena;

    private static readonly HashSet<string> ligacoesAbertas = new();

    private static string chegadaPendente;
    private static bool trocandoCena;

    private static readonly HashSet<string> portasNoCheckpoint = new();

    private static string portaDoCheckpoint;
    private static int cenaDoCheckpoint = -1;

    public bool EstaAberta => aberta;

    private BoxCollider2D area;
    private SpriteRenderer visual;
    private Sprite spriteFechado;

    private Collider2D jogador;

    private bool aberta;
    private bool aguardarSoltarEspaco;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void IniciarPartida()
    {
        ligacoesAbertas.Clear();

        chegadaPendente = null;
        trocandoCena = false;

        portasNoCheckpoint.Clear();

        portaDoCheckpoint = null;
        cenaDoCheckpoint = -1;
    }

    private void Awake()
    {
        area = GetComponent<BoxCollider2D>();
        area.isTrigger = true;

        visual = GetComponent<SpriteRenderer>();
        spriteFechado = visual.sprite;

        if (!string.IsNullOrWhiteSpace(ligacao) &&
            ligacoesAbertas.Contains(ligacao))
        {
            MostrarPortaAberta();
        }
    }

    private void Start()
    {
        trocandoCena = false;

        Debug.Log(
            $"Porta carregada: {name} | Ligação: {ligacao} | Aberta: {aberta}",
            this
        );

        if (string.IsNullOrWhiteSpace(ligacao) ||
            chegadaPendente != ligacao)
        {
            return;
        }

        chegadaPendente = null;
        aguardarSoltarEspaco = true;

        PlatformController personagem =
            FindAnyObjectByType<PlatformController>();

        if (personagem == null)
        {
            Debug.LogError("Jogador não encontrado na cena!", this);
            return;
        }

        if (pontoDeChegada == null)
        {
            Debug.LogError(
                "Ponto De Chegada não foi configurado nesta porta!",
                this
            );
            return;
        }

        Rigidbody2D corpo = personagem.GetComponent<Rigidbody2D>();

        if (corpo != null)
        {
            corpo.position = pontoDeChegada.position;
            corpo.linearVelocity = Vector2.zero;
            corpo.angularVelocity = 0f;
        }
        else
        {
            personagem.transform.position = pontoDeChegada.position;
        }

        // Salva o checkpoint desta fase.
        cenaDoCheckpoint = gameObject.scene.buildIndex;
        portaDoCheckpoint = ligacao;

        portasNoCheckpoint.Clear();
        portasNoCheckpoint.UnionWith(ligacoesAbertas);

        PlatformController.SalvarMoedasCheckpoint();

        Debug.Log(
            "Checkpoint salvo na fase: " + gameObject.scene.name
        );
    }

    public static void ReiniciarDoCheckpoint()
    {
        ligacoesAbertas.Clear();
        ligacoesAbertas.UnionWith(portasNoCheckpoint);

        chegadaPendente = portaDoCheckpoint;

        PlatformController.RestaurarMoedasCheckpoint();

        int indice = cenaDoCheckpoint >= 0
            ? cenaDoCheckpoint
            : SceneManager.GetActiveScene().buildIndex;

        Debug.Log("Retornando ao checkpoint. Cena: " + indice);

        trocandoCena = true;

        SceneManager.LoadSceneAsync(indice);
    }

    public static void LimparEstadoParaReiniciarFase()
    {
        ligacoesAbertas.Clear();
        portasNoCheckpoint.Clear();

        chegadaPendente = null;
        portaDoCheckpoint = null;
        cenaDoCheckpoint = -1;

        trocandoCena = false;

        Debug.Log("Estado das portas e checkpoints reiniciado.");
    }

    public void Abrir(Collider2D personagem)
    {
        if (string.IsNullOrWhiteSpace(ligacao))
        {
            Debug.LogWarning(
                "Preencha o campo Ligacao do portão.",
                this
            );
            return;
        }

        // Abre esta porta e a correspondente na outra cena.
        ligacoesAbertas.Add(ligacao);

        MostrarPortaAberta();

        Debug.Log(
            "Porta aberta! Ligação liberada: " + ligacao,
            this
        );
    }

    private void MostrarPortaAberta()
    {
        aberta = true;

        if (visual != null && spriteAberto != null)
            visual.sprite = spriteAberto;
    }

    public void Fechar()
    {
        aberta = false;

        if (visual != null)
            visual.sprite = spriteFechado;

        if (!string.IsNullOrWhiteSpace(ligacao))
            ligacoesAbertas.Remove(ligacao);
    }

    public static void RestaurarChavesEPortoesDaCena()
    {
        Scene cenaAtual = SceneManager.GetActiveScene();

        PortaController[] portas =
            FindObjectsOfType<PortaController>(true);

        foreach (PortaController porta in portas)
        {
            if (porta.gameObject.scene == cenaAtual)
                porta.Fechar();
        }

        KeyController[] chaves =
            FindObjectsOfType<KeyController>(true);

        foreach (KeyController chave in chaves)
        {
            if (chave.gameObject.scene == cenaAtual)
                chave.Restaurar();
        }

        Debug.Log("Chaves e portões da sala foram restaurados.");
    }

    private void RegistrarJogador(Collider2D outro)
    {
        if (outro.GetComponentInParent<PlatformController>() != null)
        {
            jogador = outro;
        }
    }

    private void OnTriggerEnter2D(Collider2D outro)
    {
        RegistrarJogador(outro);
    }

    private void OnTriggerStay2D(Collider2D outro)
    {
        RegistrarJogador(outro);
    }

    private void OnTriggerExit2D(Collider2D outro)
    {
        if (outro == jogador)
            jogador = null;
    }

    private void Update()
    {
        Keyboard teclado = Keyboard.current;

        if (teclado == null)
            return;

        if (teclado.spaceKey.wasPressedThisFrame)
        {
            Debug.Log(
                $"ESPAÇO | Porta: {name} | " +
                $"Aberta: {aberta} | " +
                $"Jogador na área: {jogador != null} | " +
                $"Ligação: {ligacao} | " +
                $"Destino: {caminhoDaCena}",
                this
            );
        }

        if (aguardarSoltarEspaco)
        {
            if (!teclado.spaceKey.isPressed)
                aguardarSoltarEspaco = false;

            return;
        }

        if (!aberta || jogador == null || trocandoCena)
            return;

        if (!teclado.spaceKey.wasPressedThisFrame)
            return;

        if (string.IsNullOrWhiteSpace(caminhoDaCena))
        {
            Debug.LogError(
                "A porta não tem uma Cena Destino configurada!",
                this
            );
            return;
        }

        string caminhoCompleto = caminhoDaCena + ".unity";

        int indice = SceneUtility.GetBuildIndexByScenePath(
            caminhoCompleto
        );

        if (indice < 0)
        {
            Debug.LogError(
                $"A cena '{caminhoCompleto}' não foi encontrada na Scene List.",
                this
            );
            return;
        }

        Debug.Log(
            $"Saindo de '{gameObject.scene.name}' para '{caminhoCompleto}'.",
            this
        );

        trocandoCena = true;
        chegadaPendente = ligacao;

        SceneManager.LoadSceneAsync(indice);
    }
}
