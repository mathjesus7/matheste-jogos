using UnityEngine;

public class KeyController : MonoBehaviour
{
    [SerializeField] private GameObject portao;

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (!outro.CompareTag("Player"))
            return;

        if (portao == null)
        {
            Debug.LogWarning("Arraste o portão para o campo Portao da chave.", this);
            return;
        }

        portao.SetActive(false);
        Destroy(gameObject);
    }
}
