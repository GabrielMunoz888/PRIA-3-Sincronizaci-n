using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerInput))]
public sealed class CharacterMotorCC : MonoBehaviour
{
    [Header("Spawn")]
    [SerializeField] private Transform spawnRoot;
    [SerializeField] private Vector3 fallbackSpawnOffset = new Vector3(0f, 0.25f, 0f);

    [Header("Movement (Horizontal)")]
    [SerializeField] private float speed = 6.0f;
    [SerializeField] private float deadZone = 0.12f;

    [Header("Movement (Vertical)")]
    [SerializeField] private float gravity = -25f;
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float maxFallSpeed = 35f;
    [SerializeField] private float groundedStickDown = 2f;

    private CharacterController _cc;
    private Vector3 externalVelocity;   // empujones recibidos
    private float _velY;                // velocidad vertical
    private Transform[] spawnPoints;

    public Vector3 Position => transform.position;

    public float VelocityY
    {
        get => _velY;
        set => _velY = value;
    }

    public bool IsGrounded => _cc != null && _cc.enabled && _cc.isGrounded;

    private void Awake()
    {
        _cc = GetComponent<CharacterController>();
        CacheSpawnPoints();
    }

    // Guarda los hijos del suelo que tengan el tag "Spawn".
    private void CacheSpawnPoints()
    {
        if (spawnRoot == null) return;

        List<Transform> list = new List<Transform>();

        for (int i = 0; i < spawnRoot.childCount; i++)
        {
            Transform child = spawnRoot.GetChild(i);

            if (child.CompareTag("Spawn"))
                list.Add(child);
        }

        spawnPoints = list.ToArray();
    }

    // Calcula un paso de movimiento.
    public Vector3 SimulateTick(Vector2 move, bool jump, float dt)
    {
        Vector2 m = NormalizeInput(move);
        Vector3 dir = new Vector3(m.x, 0f, m.y);
        bool grounded = IsGrounded;

        // En el suelo, una pequeña fuerza hacia abajo para no despegarse.
        if (grounded && _velY < 0f)
            _velY = -groundedStickDown;

        // Salto
        if (jump && grounded)
        {
            float g = Mathf.Abs(gravity);
            _velY = Mathf.Sqrt(2f * g * Mathf.Max(0.01f, jumpHeight));
        }

        // Gravedad
        _velY += gravity * dt;
        _velY = Mathf.Max(_velY, -maxFallSpeed);

        // Movimiento final: andar + salto o caída + empujones
        Vector3 delta = (dir * speed + Vector3.up * _velY + externalVelocity) * dt;

        if (_cc != null && _cc.enabled)
            _cc.Move(delta);
        else
            transform.position += delta;

        // El empujón se va apagando poco a poco.
        externalVelocity = Vector3.Lerp(externalVelocity, Vector3.zero, 10f * dt);

        return transform.position;
    }

    // Mueve al jugador de golpe a una posición.
    public void Teleport(Vector3 pos)
    {
        bool wasEnabled = _cc != null && _cc.enabled;
        if (_cc != null) _cc.enabled = false;
        transform.position = pos;
        if (_cc != null) _cc.enabled = wasEnabled;
    }

    // Elige un punto de aparición al azar.
    // Devuelve el punto de aparición que le toca a cada jugador.
    public Vector3 ChooseSpawnPosition(int index)
    {
        if (spawnPoints != null && spawnPoints.Length > 0)
            return spawnPoints[index % spawnPoints.Length].position;

        return transform.position + fallbackSpawnOffset;
    }

    // Ignora movimientos mínimos y evita correr más en diagonal.
    private Vector2 NormalizeInput(Vector2 m)
    {
        if (m.sqrMagnitude < deadZone * deadZone) return Vector2.zero;
        if (m.sqrMagnitude > 1f) m.Normalize();
        return m;
    }

    public void ApplyExternalForce(Vector3 force)
    {
        externalVelocity += force;
    }
}
