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

    [SerializeField, HideInInspector] private string caminhoDaCena;

    private static readonly HashSet<string> ligacoesAbertas = new();
    private static string chegadaPendente;
    private static bool trocandoCena;

    private static readonly HashSet<string> portasNoCheckpoint = new();
    private static string portaDoCheckpoint;
    private static int cenaDoCheckpoint = -1;

    public bool EstaAberta => aberta;

    private BoxCollider2D area;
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

        if (ligacoesAbertas.Contains(ligacao))
            MostrarPortaAberta();
    }

    private void Start()
    {
        if (string.IsNullOrWhiteSpace(ligacao) || chegadaPendente != ligacao)
            return;

        chegadaPendente = null;
        trocandoCena = false;
        aguardarSoltarEspaco = true;

        var personagem = FindFirstObjectByType<PlatformController>();

        if (personagem == null || pontoDeChegada == null)
        {
            Debug.LogWarning("Confira o personagem e o Ponto De Chegada nesta sala.", this);
            return;
        }

        var corpo = personagem.GetComponent<Rigidbody2D>();
        corpo.position = pontoDeChegada.position;
        corpo.linearVelocity = Vector2.zero;

        cenaDoCheckpoint = gameObject.scene.buildIndex;
        portaDoCheckpoint = ligacao;

        portasNoCheckpoint.Clear();
        portasNoCheckpoint.UnionWith(ligacoesAbertas);
    }

    public static void ReiniciarDoCheckpoint()
    {
        if (trocandoCena)
            return;

        ligacoesAbertas.Clear();
        ligacoesAbertas.UnionWith(portasNoCheckpoint);

        chegadaPendente = portaDoCheckpoint;

        int indice = cenaDoCheckpoint >= 0
            ? cenaDoCheckpoint
            : SceneManager.GetActiveScene().buildIndex;

        SceneManager.LoadSceneAsync(indice);
    }

    public void Abrir(Collider2D personagem)
    {
        if (string.IsNullOrWhiteSpace(ligacao))
        {
            Debug.LogWarning("Preencha o campo Ligacao do portão.", this);
            return;
        }

        ligacoesAbertas.Add(ligacao);
        MostrarPortaAberta();
    }

    private void MostrarPortaAberta()
    {
        aberta = true;
        GetComponent<SpriteRenderer>().sprite = spriteAberto;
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
        if (teclado == null) return;

        if (teclado.spaceKey.wasPressedThisFrame)
        {
            Debug.Log($"Porta {name} | Aberta: {aberta} | Na área: {jogador != null} | Destino: {caminhoDaCena}", this);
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
        int indice = SceneUtility.GetBuildIndexByScenePath(caminhoCompleto);

        if (indice < 0)
        {
            Debug.LogError($"Porta: a cena '{caminhoCompleto}' não foi encontrada na Scene List.", this);
            return;
        }

        Debug.Log($"Porta: saindo de '{gameObject.scene.name}' para '{caminhoCompleto}'.", this);
        trocandoCena = true;
        chegadaPendente = ligacao;
        SceneManager.LoadSceneAsync(indice);
    }
}