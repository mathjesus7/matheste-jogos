
using UnityEngine;

public class VoidZone : MonoBehaviour
{
    [Header("Retorno")]
    [SerializeField] private Transform pontoInicial;

    private bool jogadorAtingido;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (jogadorAtingido)
            return;

        PlatformController player =
            collision.GetComponentInParent<PlatformController>();

        if (player == null)
            return;

        jogadorAtingido = true;

        Debug.Log("Jogador caiu no vácuo!");

        player.ReceberDano(1);

        // Se morreu, o sistema de morte cuidará do checkpoint.
        if (player.CurrentLives > 0)
        {
            // Restaura as chaves e fecha os portões desta sala.
            PortaController.RestaurarChavesEPortoesDaCena();

            if (pontoInicial != null)
            {
                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();

                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.angularVelocity = 0f;
                    rb.position = pontoInicial.position;
                }
                else
                {
                    player.transform.position = pontoInicial.position;
                }

                Debug.Log("Jogador retornou ao início da fase!");
            }
            else
            {
                Debug.LogError("Ponto inicial não foi configurado!", this);
            }
        }

        jogadorAtingido = false;
    }
}
