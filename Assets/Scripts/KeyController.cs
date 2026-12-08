
using UnityEngine;

public class KeyController : MonoBehaviour
{
    [SerializeField] private GameObject portao;
    [SerializeField] private AvisoPorta mensagemPorta;

    private Vector3 posicaoInicial;
    private Quaternion rotacaoInicial;
    private bool coletada;

    private void Awake()
    {
        posicaoInicial = transform.position;
        rotacaoInicial = transform.rotation;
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

        portaController.Abrir(outro);

        if (mensagemPorta != null)
            mensagemPorta.Mostrar();

        coletada = true;
        gameObject.SetActive(false);

        Debug.Log("Chave coletada: " + name);
    }

    public void Restaurar()
    {
        transform.position = posicaoInicial;
        transform.rotation = rotacaoInicial;

        coletada = false;
        gameObject.SetActive(true);

        Debug.Log("Chave restaurada: " + name);
    }
}
