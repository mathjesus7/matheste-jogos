using UnityEngine;

public class KeyController : MonoBehaviour
{
    [SerializeField] private GameObject portao;
    [SerializeField] private AvisoPorta mensagemPorta;

    private void Start()
    {
        if (portao != null &&
            portao.TryGetComponent<PortaController>(out var porta) &&
            porta.EstaAberta)
        {
            gameObject.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (!outro.CompareTag("Player"))
            return;

        if (portao == null)
        {
            Debug.LogWarning("Arraste o portão para o campo Portao da chave.", this);
            return;
        }

        portao.GetComponent<PortaController>().Abrir(outro);
        mensagemPorta.Mostrar();
        Destroy(gameObject);
    }
}