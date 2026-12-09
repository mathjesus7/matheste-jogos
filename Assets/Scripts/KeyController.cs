
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class KeyController : MonoBehaviour
{
    [SerializeField] private GameObject portao;
    [SerializeField] private AvisoPorta mensagemPorta;

    private static readonly HashSet<string> chavesColetadas = new();

    private Vector3 posicaoInicial;
    private Quaternion rotacaoInicial;
    private string identificador;
    private bool coletada;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void LimparChaves()
    {
        chavesColetadas.Clear();
    }

    private void Awake()
    {
        posicaoInicial = transform.position;
        rotacaoInicial = transform.rotation;

        identificador = GerarIdentificador();

        if (chavesColetadas.Contains(identificador))
        {
            coletada = true;
            gameObject.SetActive(false);
        }
    }

    private string GerarIdentificador()
    {
        string caminho = gameObject.scene.path;
        Transform atual = transform;

        string hierarquia = "";

        while (atual != null)
        {
            hierarquia =
                atual.name + "[" + atual.GetSiblingIndex() + "]/" +
                hierarquia;

            atual = atual.parent;
        }

        return caminho + "|" + hierarquia;
    }

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (coletada || !outro.CompareTag("Player"))
            return;

        if (portao == null)
        {
            Debug.LogWarning("Arraste o portão para o campo Portao da chave.", this);
            return;
        }

        PortaController portaController =
            portao.GetComponent<PortaController>();

        if (portaController == null)
        {
            Debug.LogWarning("O objeto Portao não possui PortaController.", this);
            return;
        }

        PlatformController personagem =
            outro.GetComponentInParent<PlatformController>();

        if (personagem == null)
            return;

        portaController.Abrir(outro);

        chavesColetadas.Add(identificador);
        coletada = true;

        if (mensagemPorta != null)
            mensagemPorta.Mostrar();

        gameObject.SetActive(false);

        // Salva o checkpoint na posição do jogador.
        PortaController.SalvarCheckpointNaPosicao(
            personagem.transform.position
        );

        Debug.Log("Chave coletada e checkpoint salvo: " + name);
    }

    public void Restaurar()
    {
        if (chavesColetadas.Contains(identificador))
        {
            coletada = true;
            gameObject.SetActive(false);
            return;
        }

        transform.position = posicaoInicial;
        transform.rotation = rotacaoInicial;

        coletada = false;
        gameObject.SetActive(true);

        Debug.Log("Chave restaurada: " + name);
    }
}
