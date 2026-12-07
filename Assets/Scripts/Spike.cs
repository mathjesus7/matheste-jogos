
using System.Collections.Generic;
using UnityEngine;

public class Spike : MonoBehaviour
{
    // Evita retirar várias vidas enquanto o jogador
    // permanece dentro do mesmo perigo.
    private HashSet<PlatformController> jogadoresDentro =
        new HashSet<PlatformController>();

    private void OnCollisionEnter2D(Collision2D collision)
    {
        VerificarJogador(collision.gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        VerificarJogador(other.gameObject);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        RemoverJogador(collision.gameObject);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        RemoverJogador(other.gameObject);
    }

    private void VerificarJogador(GameObject objeto)
    {
        PlatformController player =
            objeto.GetComponentInParent<PlatformController>();

        if (player == null)
            return;

        if (!jogadoresDentro.Add(player))
            return;

        Debug.Log(
            "Perigo atingiu o jogador: " + gameObject.name
        );

        player.ReceberDano(1);
    }

    private void RemoverJogador(GameObject objeto)
    {
        PlatformController player =
            objeto.GetComponentInParent<PlatformController>();

        if (player != null)
            jogadoresDentro.Remove(player);
    }
}
