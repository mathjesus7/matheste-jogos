
using UnityEngine;

public class VoidZone : MonoBehaviour
{
    [Header("Retorno")]
    [SerializeField] private Transform pontoInicial;

    private bool jogadorAtingido = false;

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

        // Remove uma vida
        player.ReceberDano(1);

        // Se ainda estiver vivo, retorna ao início
        if (player.CurrentLives > 0)
        {
            if (pontoInicial != null)
            {
                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();

                player.transform.position = pontoInicial.position;

                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.angularVelocity = 0f;
                }

                Debug.Log("Jogador retornou ao início da fase!");
            }
            else
            {
                Debug.LogError("Ponto inicial não foi configurado!");
            }
        }

        jogadorAtingido = false;
    }
}
