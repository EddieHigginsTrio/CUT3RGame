using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Handles player combat input
/// Press attack button to damage nearest enemy
/// </summary>
public class PlayerCombatController : MonoBehaviour
{
    [Header("Combat Settings")]
    [Tooltip("Damage dealt per attack")]
    public float attackDamage = 25f;

    [Tooltip("Attack range (distance to nearest enemy)")]
    public float attackRange = 10f;

    [Tooltip("Cooldown between attacks (seconds)")]
    public float attackCooldown = 0.5f;

    [Header("Input")]
    [Tooltip("Attack button (default: Space or Left Mouse)")]
    public Key attackKey = Key.Space;

    [Tooltip("Also allow mouse click to attack")]
    public bool allowMouseAttack = true;

    [Header("Debug")]
    public bool showDebugInfo = true;

    private float lastAttackTime = 0f;

    void Update()
    {
        // Check attack input
        bool attackPressed = false;

        if (Keyboard.current != null && Keyboard.current[attackKey].wasPressedThisFrame)
        {
            attackPressed = true;
        }

        if (allowMouseAttack && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            attackPressed = true;
        }

        // Process attack
        if (attackPressed && CanAttack())
        {
            PerformAttack();
        }
    }

    /// <summary>
    /// Check if can attack (cooldown)
    /// </summary>
    bool CanAttack()
    {
        return Time.time >= lastAttackTime + attackCooldown;
    }

    /// <summary>
    /// Perform attack on nearest enemy
    /// </summary>
    void PerformAttack()
    {
        lastAttackTime = Time.time;

        // Find nearest enemy
        SimpleEnemy nearestEnemy = FindNearestEnemy();

        if (nearestEnemy != null)
        {
            float distance = Vector3.Distance(transform.position, nearestEnemy.transform.position);

            if (distance <= attackRange)
            {
                // Deal damage
                nearestEnemy.TakeDamage(attackDamage);

                if (showDebugInfo)
                {
                    Debug.Log($"Player attacked {nearestEnemy.name} for {attackDamage} damage! (Distance: {distance:F1}m)");
                }
            }
            else
            {
                if (showDebugInfo)
                {
                    Debug.Log($"Enemy too far! Distance: {distance:F1}m (Max: {attackRange}m)");
                }
            }
        }
        else
        {
            if (showDebugInfo)
            {
                Debug.Log("No enemies found to attack!");
            }
        }
    }

    /// <summary>
    /// Find nearest enemy with SimpleEnemy component
    /// </summary>
    SimpleEnemy FindNearestEnemy()
    {
        SimpleEnemy[] enemies = FindObjectsOfType<SimpleEnemy>();

        if (enemies.Length == 0)
            return null;

        SimpleEnemy nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (SimpleEnemy enemy in enemies)
        {
            float distance = Vector3.Distance(transform.position, enemy.transform.position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = enemy;
            }
        }

        return nearest;
    }

    /// <summary>
    /// Draw attack range in Scene view
    /// </summary>
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
