using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class PortaController : MonoBehaviour
{
    [SerializeField] private Sprite spriteAberto;
    [SerializeField] private float distanciaParaEntrar = 1f;

#if UNITY_EDITOR
    [SerializeField] private UnityEditor.SceneAsset cenaDestino;

    private void OnValidate()
    {
        string caminho = UnityEditor.AssetDatabase.GetAssetPath(cenaDestino);
        caminhoDaCena = caminho.EndsWith(".unity")
            ? caminho.Substring(0, caminho.Length - ".unity".Length)
            : "";
    }
#endif

    [SerializeField, HideInInspector] private string caminhoDaCena;

    private BoxCollider2D caixaDaPorta;
    private Collider2D jogador;
    private bool aberta;
    private bool carregando;

    public void Abrir(Collider2D personagem)
    {
        jogador = personagem;
        caixaDaPorta = GetComponent<BoxCollider2D>();

        GetComponent<SpriteRenderer>().sprite = spriteAberto;
        caixaDaPorta.isTrigger = true;
        aberta = true;
    }

    private void Update()
    {
        if (!aberta || carregando || jogador == null)
            return;

        if (Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame)
            return;

        float distancia = caixaDaPorta.Distance(jogador).distance;
        if (distancia > distanciaParaEntrar)
            return;

        if (string.IsNullOrEmpty(caminhoDaCena) ||
            !Application.CanStreamedLevelBeLoaded(caminhoDaCena))
        {
            Debug.LogWarning("Escolha a Cena Destino e adicione-a à Scene List.", this);
            return;
        }

        carregando = true;
        SceneManager.LoadSceneAsync(caminhoDaCena);
    }
}