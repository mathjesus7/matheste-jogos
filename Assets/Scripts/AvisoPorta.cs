using UnityEngine;

public class AvisoPorta : MonoBehaviour
{
    public void Mostrar()
    {
        gameObject.SetActive(true);
        CancelInvoke(nameof(Esconder));
        Invoke(nameof(Esconder), 3f);
    }

    private void Esconder()
    {
        gameObject.SetActive(false);
    }
}