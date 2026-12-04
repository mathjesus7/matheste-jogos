using System.Collections;
using UnityEngine;

public class EnemyController : MonoBehaviour
{
    public Transform position1;
    public Transform position2;

    public float velocity;

    private bool seguindoPos1 = true;
    private Rigidbody2D rb;

    public float minimumDistance;
    private float targetX;

    private float baseScaleX;

    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 19;
    private int currentHealth;
    public bool isDead { get; private set; } = false;

    [Header("Death Animation")]
    [SerializeField] private Animator anim;
    [SerializeField] private string dieTriggerName = "Die";
    [SerializeField] private float deathAnimationDuration = 0.8f;
    [SerializeField] private bool destroyAfterDeath = false;

    void Start()
    {
        rb = gameObject.GetComponent<Rigidbody2D>();
        if (anim == null)
            anim = GetComponent<Animator>();

        targetX = position1 != null ? position1.position.x : transform.position.x;
        baseScaleX = Mathf.Abs(transform.localScale.x);
        currentHealth = maxHealth;
    }

    void Update()
    {
        if (isDead)
        {
            StopMovement();
            return;
        }

        float personagemX = this.gameObject.transform.position.x;
        float distance = Mathf.Abs(personagemX - targetX);

        if (distance < minimumDistance)
        {
            if (seguindoPos1 && position2 != null)
            {
                targetX = position2.position.x;
            }
            else if (!seguindoPos1 && position1 != null)
            {
                targetX = position1.position.x;
            }
            seguindoPos1 = !seguindoPos1;
        }

        if (personagemX > targetX)
        {
            rb.linearVelocity = new Vector2(-velocity, rb.linearVelocity.y);
            transform.localScale = new Vector3(-baseScaleX, transform.localScale.y, transform.localScale.z);
        }
        else
        {
            rb.linearVelocity = new Vector2(velocity, rb.linearVelocity.y);
            transform.localScale = new Vector3(baseScaleX, transform.localScale.y, transform.localScale.z);
        }
    }

    public void TakeDamage(int damage)
    {
        if (isDead) return;

        currentHealth -= damage;
        Debug.Log($"{gameObject.name} recebeu {damage} de dano. Vida restante: {currentHealth}");

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        StopMovement();

        // Desativa colliders (físicos e triggers) para não causar mais dano ao jogador
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
        {
            col.enabled = false;
        }

        if (anim != null && !string.IsNullOrEmpty(dieTriggerName))
        {
            anim.SetTrigger(dieTriggerName);
        }

        StartCoroutine(FreezeLastSpriteRoutine());
    }

    private IEnumerator FreezeLastSpriteRoutine()
    {
        yield return new WaitForSeconds(deathAnimationDuration);

        // Congela o Animator no último frame da animação de morte
        if (anim != null)
        {
            anim.enabled = false;
        }

        if (destroyAfterDeath)
        {
            Destroy(gameObject);
        }
    }

    private void StopMovement()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
    }
}