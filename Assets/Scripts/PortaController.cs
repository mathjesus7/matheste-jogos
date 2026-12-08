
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

        if (ligacoesAbertas.Contains(ligacao))
            MostrarPortaAberta();
    }

    private void Start()
    {
        // A cena terminou de carregar.
        // Libera novas transições de portas.
        trocandoCena = false;

        if (string.IsNullOrWhiteSpace(ligacao) ||
            chegadaPendente != ligacao)
        {
            return;
        }

        chegadaPendente = null;
        aguardarSoltarEspaco = true;

        var personagem = FindAnyObjectByType<PlatformController>();

        if (personagem == null || pontoDeChegada == null)
        {
            Debug.LogWarning(
                "Confira o personagem e o Ponto De Chegada nesta sala.",
                this
            );

            return;
        }

        var corpo = personagem.GetComponent<Rigidbody2D>();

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

        // Salva também as moedas acumuladas.
        PlatformController.SalvarMoedasCheckpoint();

        Debug.Log(
            "Checkpoint salvo na fase: " +
            gameObject.scene.name
        );
    }

    public static void ReiniciarDoCheckpoint()
    {
        // Recupera as portas abertas no checkpoint.
        ligacoesAbertas.Clear();
        ligacoesAbertas.UnionWith(portasNoCheckpoint);

        // Recupera a porta de chegada.
        chegadaPendente = portaDoCheckpoint;

        // Recupera as moedas do checkpoint.
        PlatformController.RestaurarMoedasCheckpoint();

        int indice = cenaDoCheckpoint >= 0
            ? cenaDoCheckpoint
            : SceneManager.GetActiveScene().buildIndex;

        Debug.Log("Retornando ao checkpoint. Cena: " + indice);

        // Impede novas transições durante o carregamento.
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

        ligacoesAbertas.Add(ligacao);

        MostrarPortaAberta();
    }

    private void MostrarPortaAberta()
    {
        aberta = true;

        if (visual != null)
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
        var cenaAtual = SceneManager.GetActiveScene();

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

    private void OnTriggerStay2D(Collider2D outro)
    {
        if (outro.GetComponentInParent<PlatformController>() != null)
            jogador = outro;
    }

    private void OnTriggerExit2D(Collider2D outro)
    {
        if (outro == jogador)
            jogador = null;
    }

    private void Update()
    {
        var teclado = Keyboard.current;

        if (teclado == null)
            return;

        if (teclado.spaceKey.wasPressedThisFrame)
        {
            Debug.Log(
                $"Porta {name} | Aberta: {aberta} | " +
                $"Na área: {jogador != null} | " +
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

        string caminhoCompleto = caminhoDaCena + ".unity";

        int indice = SceneUtility.GetBuildIndexByScenePath(
            caminhoCompleto
        );

        if (indice < 0)
        {
            Debug.LogError(
                $"Porta: a cena '{caminhoCompleto}' " +
                "não foi encontrada na Scene List.",
                this
            );

            return;
        }

        Debug.Log(
            $"Porta: saindo de '{gameObject.scene.name}' " +
            $"para '{caminhoCompleto}'.",
            this
        );

        trocandoCena = true;
        chegadaPendente = ligacao;

        SceneManager.LoadSceneAsync(indice);
    }
}
