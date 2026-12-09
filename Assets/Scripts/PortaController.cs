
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

    // Checkpoint
    private static int cenaDoCheckpoint = -1;
    private static Vector3 posicaoCheckpoint;
    private static bool possuiCheckpoint;
    private static bool retornarAoCheckpoint;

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

        cenaDoCheckpoint = -1;
        posicaoCheckpoint = Vector3.zero;
        possuiCheckpoint = false;
        retornarAoCheckpoint = false;
    }

    private void Awake()
    {
        area = GetComponent<BoxCollider2D>();
        area.isTrigger = true;

        visual = GetComponent<SpriteRenderer>();
        spriteFechado = visual.sprite;

        AtualizarVisual();
    }

    private void Start()
    {
        trocandoCena = false;

        // Chegou pela porta correspondente em outra fase.
        if (!string.IsNullOrWhiteSpace(ligacao) &&
            chegadaPendente == ligacao)
        {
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

            Teleportar(personagem, pontoDeChegada.position);

            SalvarCheckpointNaPosicao(pontoDeChegada.position);

            Debug.Log("Checkpoint salvo na chegada da porta: " + ligacao);
            return;
        }

        // Retorna à posição exata do último checkpoint após morrer.
        if (retornarAoCheckpoint)
        {
            PlatformController personagem =
                FindAnyObjectByType<PlatformController>();

            if (personagem != null)
            {
                Teleportar(personagem, posicaoCheckpoint);
                retornarAoCheckpoint = false;

                Debug.Log("Jogador retornou ao checkpoint salvo.");
            }
        }
    }

    private static void Teleportar(
        PlatformController personagem,
        Vector3 posicao)
    {
        Rigidbody2D corpo = personagem.GetComponent<Rigidbody2D>();

        if (corpo != null)
        {
            corpo.position = posicao;
            corpo.linearVelocity = Vector2.zero;
            corpo.angularVelocity = 0f;
        }
        else
        {
            personagem.transform.position = posicao;
        }
    }

    // Chamado quando o jogador coleta uma chave.
    public static void SalvarCheckpointNaPosicao(Vector3 posicao)
    {
        cenaDoCheckpoint = SceneManager.GetActiveScene().buildIndex;
        posicaoCheckpoint = posicao;
        possuiCheckpoint = true;

        PlatformController.SalvarMoedasCheckpoint();

        Debug.Log(
            "Checkpoint salvo na posição da chave: " + posicao
        );
    }

    public static void ReiniciarDoCheckpoint()
    {
        if (cenaDoCheckpoint < 0)
        {
            cenaDoCheckpoint =
                SceneManager.GetActiveScene().buildIndex;
        }

        PlatformController.RestaurarMoedasCheckpoint();

        retornarAoCheckpoint = possuiCheckpoint;
        chegadaPendente = null;

        Debug.Log(
            "Retornando ao checkpoint. Cena: " + cenaDoCheckpoint
        );

        trocandoCena = true;

        SceneManager.LoadSceneAsync(cenaDoCheckpoint);
    }

    public static void LimparEstadoParaReiniciarFase()
    {
        ligacoesAbertas.Clear();

        chegadaPendente = null;
        trocandoCena = false;

        cenaDoCheckpoint = -1;
        posicaoCheckpoint = Vector3.zero;
        possuiCheckpoint = false;
        retornarAoCheckpoint = false;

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

        Debug.Log("Porta aberta! Ligação liberada: " + ligacao);
    }

    private void MostrarPortaAberta()
    {
        aberta = true;

        if (visual != null && spriteAberto != null)
            visual.sprite = spriteAberto;
    }

    private void AtualizarVisual()
    {
        if (!string.IsNullOrWhiteSpace(ligacao) &&
            ligacoesAbertas.Contains(ligacao))
        {
            MostrarPortaAberta();
        }
        else
        {
            FecharVisual();
        }
    }

    private void FecharVisual()
    {
        aberta = false;

        if (visual != null)
            visual.sprite = spriteFechado;
    }

    // Não remove mais uma ligação que já foi desbloqueada.
    public void Fechar()
    {
        AtualizarVisual();
    }

    // Atualiza os portões sem apagar chaves ou progresso.
    public static void RestaurarChavesEPortoesDaCena()
    {
        PortaController[] portas =
            FindObjectsOfType<PortaController>(true);

        foreach (PortaController porta in portas)
        {
            if (porta.gameObject.scene == SceneManager.GetActiveScene())
                porta.AtualizarVisual();
        }

        Debug.Log("Estado permanente dos portões reaplicado.");
    }

    private void RegistrarJogador(Collider2D outro)
    {
        if (outro.GetComponentInParent<PlatformController>() != null)
            jogador = outro;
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

        trocandoCena = true;
        chegadaPendente = ligacao;

        Debug.Log(
            $"Saindo de '{gameObject.scene.name}' para '{caminhoCompleto}'."
        );

        SceneManager.LoadSceneAsync(indice);
    }
}
