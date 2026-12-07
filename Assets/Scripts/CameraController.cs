using UnityEngine;

public class CameraController : MonoBehaviour
{
    public Transform playerTransform;

    [Header("Seguir jogador")]
    public bool seguirY = true;

    [Header("Limites (ligue só na cena do corredor)")]
    public bool limitarX = false;
    public float minX;
    public float maxX;
    public bool limitarY = false;
    public float minY;
    public float maxY;

    [Header("Arena do boss")]
    public Transform centroArena;
    public bool travadoNaArena;

    [Header("Suavização")]
    public float suavizacao = 5f;

    void Start()
    {
        if (playerTransform != null)
        {
            // Começa já na posição certa, sem "deslizar" ao carregar a cena
            transform.position = CalcularDestino();
        }
    }

    void LateUpdate()
    {
        if (playerTransform == null) return;

        Vector3 destino = CalcularDestino();
        transform.position = Vector3.Lerp(transform.position, destino, suavizacao * Time.deltaTime);
    }

    Vector3 CalcularDestino()
    {
        Vector3 destino = transform.position;

        if (travadoNaArena && centroArena != null)
        {
            destino.x = centroArena.position.x;
            destino.y = centroArena.position.y;
            return destino;
        }

        destino.x = playerTransform.position.x;
        if (limitarX)
            destino.x = Mathf.Clamp(destino.x, minX, maxX);

        if (seguirY)
        {
            destino.y = playerTransform.position.y;
            if (limitarY)
                destino.y = Mathf.Clamp(destino.y, minY, maxY);
        }

        return destino;
    }

    void OnDrawGizmosSelected()
    {
        if (!limitarX && !limitarY) return;

        Gizmos.color = Color.yellow;
        Vector3 centro = new Vector3((minX + maxX) / 2f, (minY + maxY) / 2f, 0);
        Vector3 tamanho = new Vector3(maxX - minX, maxY - minY, 0);
        Gizmos.DrawWireCube(centro, tamanho);
    }
}