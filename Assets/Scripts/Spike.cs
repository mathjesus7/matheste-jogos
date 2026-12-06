using UnityEngine;

public class Spike : MonoBehaviour
{
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if(collision.gameObject.CompareTag("Player"))
        {
            Debug.Log($"Colisão fatal causada por: {gameObject.name}", gameObject);
            collision.gameObject.SendMessage("Die");
        }
    }
}
