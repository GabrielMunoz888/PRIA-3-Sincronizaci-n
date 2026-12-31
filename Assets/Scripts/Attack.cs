using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class Attack : NetworkBehaviour
{
    [Header("Attack")]
    [Tooltip("Distancia máxima del ataque.")]
    [SerializeField] private float attackRange = 2f;

    [Tooltip("Fuerza del empujón.")]
    [SerializeField] private float pushForce = 6f;

    [Tooltip("Tiempo entre ataques.")]
    [SerializeField] private float cooldown = 0.5f;

    [Tooltip("Vida que quita cada ataque.")]
    [SerializeField] private int damage = 10;

    private float lastAttackTime;
    private CharacterMotorCC _cm;

    private void Awake()
    {
        _cm = GetComponent<CharacterMotorCC>();
    }

    // Player Input lo llama al pulsar el botón de ataque.
    public void OnAttack(InputValue value)
    {
        if (!IsOwner) return;
        if (!value.isPressed) return;
        if (Time.time - lastAttackTime < cooldown) return;

        lastAttackTime = Time.time;

        AttackServerRpc(transform.position, transform.forward);
    }

    [Rpc(SendTo.Server)]
    private void AttackServerRpc(Vector3 pos, Vector3 forward)
    {
        // Busca todo lo que haya dentro del alcance.
        Collider[] hits = Physics.OverlapSphere(pos + forward, attackRange);

        foreach (Collider c in hits)
        {
            CharacterMotorCC motor = c.GetComponent<CharacterMotorCC>();

            // Ignora lo que no sea un jugador y a uno mismo.
            if (motor == null || motor == _cm) continue;

            Vector3 dir = (motor.transform.position - pos).normalized;
            motor.ApplyExternalForce(dir * pushForce);

            // El jugador tiene dos colliders: solo cuento uno para no restar el doble.
            if (c is CapsuleCollider)
            {
                PlayerStats stats = motor.GetComponent<PlayerStats>();
                int newHealth = stats.Health - damage;

                stats.ServerSetHealth(newHealth);

                // Si se queda sin vida, vuelve a 100.
                if (newHealth <= 0)
                    stats.ServerResetHealth();
            }
        }
    }
}
