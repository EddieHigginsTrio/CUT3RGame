using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Simple enemy with health system
/// Press attack button to deal damage
/// </summary>
public class SimpleEnemy : MonoBehaviour
{

    [SerializeField] private AnimationClip deathClip;

    [Header("Enemy Stats")]
    [Tooltip("Current health")]
    public float health = 100f;

    [Tooltip("Maximum health")]
    public float maxHealth = 100f;

    [Tooltip("Damage taken per attack")]
    public float damagePerHit = 25f;

    [Header("Visual Feedback")]
    [Tooltip("Material to flash when damaged")]
    public Material damageMaterial;

    [Tooltip("Duration of damage flash (seconds)")]
    public float flashDuration = 0.1f;

    [Header("Debug")]
    public bool showDebugInfo = true;

    private Renderer enemyRenderer;
    private Material originalMaterial;
    private bool isFlashing = false;
    private float flashTimer = 0f;

    public Animator animator;
    private bool isDead = false;

    // Event for when enemy dies
    public System.Action<SimpleEnemy> OnEnemyDied;

    void Start()
    {
        enemyRenderer = GetComponent<Renderer>();
        if (enemyRenderer != null)
        {
            originalMaterial = enemyRenderer.material;
        }

        if (showDebugInfo)
        {
            Debug.Log($"Enemy spawned with {health} HP");
        }
    }

    void Update()
    {
        // 죽은 상태에서도 flash는 처리 (애니메이션 방해 안 함)
        // Handle damage flash
        if (isFlashing)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f)
            {
                EndFlash();
            }
        }
    }

    /// <summary>
    /// Take damage from player
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (isDead) return;

        health -= damage;

        if (showDebugInfo)
        {
            Debug.Log($"Enemy took {damage} damage! HP: {health}/{maxHealth}");
        }

        // Visual feedback
        StartFlash();

        // Check if dead
        if (health <= 0f)
        {
            Die();
        }
    }

    /// <summary>
    /// Start damage flash effect
    /// </summary>
    void StartFlash()
    {
        if (enemyRenderer != null && damageMaterial != null)
        {
            enemyRenderer.material = damageMaterial;
            isFlashing = true;
            flashTimer = flashDuration;
        }
    }

    /// <summary>
    /// End damage flash effect
    /// </summary>
    void EndFlash()
    {
        if (enemyRenderer != null && originalMaterial != null)
        {
            enemyRenderer.material = originalMaterial;
        }
        isFlashing = false;
    }

    void Die()
    {
        if (isDead) return;
        isDead = true;

        if (showDebugInfo)
        {
            Debug.Log($"Enemy dying! Playing death blink effect");
        }

        // Death 효과: 두 번 깜빡이고 죽기
        StartCoroutine(DeathBlinkRoutine());
    }

    IEnumerator DeathBlinkRoutine()
    {
        // 첫 번째 깜빡임
        if (enemyRenderer != null && damageMaterial != null)
        {
            enemyRenderer.material = damageMaterial;
        }
        yield return new WaitForSeconds(0.15f);

        if (enemyRenderer != null && originalMaterial != null)
        {
            enemyRenderer.material = originalMaterial;
        }
        yield return new WaitForSeconds(0.1f);

        // 두 번째 깜빡임
        if (enemyRenderer != null && damageMaterial != null)
        {
            enemyRenderer.material = damageMaterial;
        }
        yield return new WaitForSeconds(0.15f);

        if (enemyRenderer != null && originalMaterial != null)
        {
            enemyRenderer.material = originalMaterial;
        }
        yield return new WaitForSeconds(0.1f);

        if (showDebugInfo)
        {
            Debug.Log("Death blink complete, destroying enemy");
        }

        // 이벤트 호출
        OnEnemyDied?.Invoke(this);

        Destroy(gameObject);
    }

    /// <summary>
    /// Get health percentage (0-1)
    /// </summary>
    public float GetHealthPercent()
    {
        return Mathf.Clamp01(health / maxHealth);
    }

    /// <summary>
    /// Draw health bar in Scene view (for debugging)
    /// </summary>
    void OnDrawGizmos()
    {
        // Draw health bar above enemy
        Vector3 barPosition = transform.position + Vector3.up * 2f;
        float barWidth = 1f;
        float barHeight = 0.2f;

        // Background (red)
        Gizmos.color = Color.red;
        Gizmos.DrawCube(barPosition, new Vector3(barWidth, barHeight, 0.1f));

        // Foreground (green)
        float healthPercent = health / maxHealth;
        Gizmos.color = Color.green;
        Vector3 healthBarSize = new Vector3(barWidth * healthPercent, barHeight, 0.1f);
        Vector3 healthBarOffset = Vector3.left * (barWidth * (1f - healthPercent) * 0.5f);
        Gizmos.DrawCube(barPosition + healthBarOffset, healthBarSize);
    }
}
