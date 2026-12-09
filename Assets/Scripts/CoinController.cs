
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CoinController : MonoBehaviour
{
    private static HashSet<string> moedasConfirmadas = new HashSet<string>();
    private static HashSet<string> moedasPendentes = new HashSet<string>();

    private string identificador;
    private bool coletada;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReiniciarDados()
    {
        moedasConfirmadas.Clear();
        moedasPendentes.Clear();
    }

    private void Awake()
    {
        identificador = GerarIdentificador();

        if (moedasConfirmadas.Contains(identificador))
        {
            coletada = true;
            gameObject.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlatformController jogador =
            other.GetComponentInParent<PlatformController>();

        if (jogador == null || coletada)
            return;

        coletada = true;
        moedasPendentes.Add(identificador);

        jogador.ChangeTextCoin();

        gameObject.SetActive(false);

        Debug.Log("Moeda coletada: " + identificador);
    }

    private string GerarIdentificador()
    {
        string caminho = gameObject.scene.path;
        Transform atual = transform;

        while (atual != null)
        {
            caminho = atual.name + "[" + atual.GetSiblingIndex() + "]/" + caminho;
            atual = atual.parent;
        }

        return caminho;
    }

    public static void ConfirmarMoedasCheckpoint()
    {
        foreach (string moeda in moedasPendentes)
            moedasConfirmadas.Add(moeda);

        moedasPendentes.Clear();

        Debug.Log("Moedas confirmadas no checkpoint.");
    }

    public static void RestaurarMoedasCheckpoint()
    {
        moedasPendentes.Clear();

        Debug.Log("Moedas posteriores ao checkpoint restauradas.");
    }
}
