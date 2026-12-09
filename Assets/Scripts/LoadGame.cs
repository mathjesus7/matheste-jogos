
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LoadGame : MonoBehaviour
{
    [Header("Cena do jogo")]
    public string sceneName;

    [Header("Tela de comandos")]
    public GameObject telaComandos;
    public CanvasGroup grupoComandos;

    [Header("Transição")]
    public float tempoNaTela = 15f;
    public float tempoDesaparecimento = 1f;

    private bool iniciandoJogo;

    private void Start()
    {
        telaComandos.SetActive(false);
    }

    public void LoadSceneByName()
    {
        if (iniciandoJogo)
            return;

        iniciandoJogo = true;
        StartCoroutine(IniciarJogo());
    }

    private IEnumerator IniciarJogo()
    {
        telaComandos.SetActive(true);

        grupoComandos.alpha = 1f;
        grupoComandos.blocksRaycasts = true;

        yield return new WaitForSecondsRealtime(tempoNaTela);

        float tempo = 0f;

        while (tempo < tempoDesaparecimento)
        {
            tempo += Time.unscaledDeltaTime;

            grupoComandos.alpha = Mathf.Lerp(
                1f, 0f,
                tempo / tempoDesaparecimento
            );

            yield return null;
        }

        SceneManager.LoadSceneAsync(sceneName);
    }
}
