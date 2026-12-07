using UnityEngine;

public class EntradaArena : MonoBehaviour
{
    public CameraController cameraPrincipal;
    public GameObject portaoFechar; // opcional

    void OnTriggerEnter2D(Collider2D col)
    {
        if (!col.CompareTag("Player")) return;
        cameraPrincipal.travadoNaArena = true;
        if (portaoFechar) portaoFechar.SetActive(true);
    }
}