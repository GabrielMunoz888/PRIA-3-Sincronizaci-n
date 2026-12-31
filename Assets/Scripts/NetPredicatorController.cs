using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterMotorCC))]
public class NetPredictedController : NetworkBehaviour
{
    // Un movimiento que el cliente ya ha hecho y el servidor aún no ha confirmado.
    private class PendingMove
    {
        public int Tick;
        public Vector2 Move;
        public bool Jump;
        public Vector3 Position;
    }

    [SerializeField] private float maxError = 0.16f;      // error permitido antes de corregir
    [SerializeField] private float smoothSpeed = 15f;     // suavizado de los demás jugadores

    private CharacterMotorCC motor;
    private PlayerInput playerInput;

    private Vector2 moveInput;
    private bool jumpPressed;

    private int tick;
    private float tickTime;
    private Vector3 targetPosition;
    private readonly List<PendingMove> pendingMoves = new List<PendingMove>();

    private void Awake()
    {
        motor = GetComponent<CharacterMotorCC>();
        playerInput = GetComponent<PlayerInput>();
    }

    public override void OnNetworkSpawn()
    {
        tickTime = 1f / NetworkManager.NetworkConfig.TickRate;

        // Solo el dueño del personaje lee el teclado.
        playerInput.enabled = IsOwner;

        // El servidor decide dónde aparece cada jugador.
        if (IsServer)
            motor.Teleport(motor.ChooseSpawnPosition(IsOwner ? 0 : 1));

        targetPosition = transform.position;
        NetworkManager.NetworkTickSystem.Tick += OnTick;
    }

    public override void OnNetworkDespawn()
    {
        NetworkManager.NetworkTickSystem.Tick -= OnTick;
    }

    // Player Input llama a estos dos métodos.
    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
    }

    public void OnJump(InputValue value)
    {
        if (value.isPressed) jumpPressed = true;
    }

    // Se ejecuta en cada tick de red.
    private void OnTick()
    {
        if (!IsOwner) return;

        tick++;
        bool jump = jumpPressed;
        jumpPressed = false;

        // Predicción: me muevo ya, sin esperar al servidor.
        motor.SimulateTick(moveInput, jump, tickTime);

        if (IsServer)
        {
            // Soy el host: mi posición ya es la buena, solo la comunico.
            SendStateRpc(tick, motor.Position, motor.VelocityY);
        }
        else
        {
            // Soy un cliente: guardo el movimiento y se lo envío al servidor.
            pendingMoves.Add(new PendingMove
            {
                Tick = tick,
                Move = moveInput,
                Jump = jump,
                Position = motor.Position
            });

            SendInputRpc(tick, moveInput, jump);
        }
    }

    // El servidor repite el movimiento y responde con la posición real.
    [Rpc(SendTo.Server)]
    private void SendInputRpc(int moveTick, Vector2 move, bool jump)
    {
        motor.SimulateTick(move, jump, tickTime);
        SendStateRpc(moveTick, motor.Position, motor.VelocityY);
    }

    // Los clientes reciben la posición real.
    [Rpc(SendTo.NotServer)]
    private void SendStateRpc(int moveTick, Vector3 position, float velocityY)
    {
        if (IsOwner)
            Reconcile(moveTick, position, velocityY);
        else
            targetPosition = position;
    }

    // Reconciliación: si me equivoqué, vuelvo a la posición del servidor
    // y repito los movimientos que aún no me ha confirmado.
    private void Reconcile(int moveTick, Vector3 position, float velocityY)
    {
        int index = pendingMoves.FindIndex(m => m.Tick == moveTick);
        if (index < 0) return;

        Vector3 predicted = pendingMoves[index].Position;
        pendingMoves.RemoveRange(0, index + 1);

        if (Vector3.Distance(predicted, position) <= maxError) return;

        motor.Teleport(position);
        motor.VelocityY = velocityY;

        foreach (PendingMove m in pendingMoves)
        {
            motor.SimulateTick(m.Move, m.Jump, tickTime);
            m.Position = motor.Position;
        }
    }

    private void Update()
    {
        // Suaviza el movimiento de los jugadores que no controlo.
        if (!IsSpawned || IsOwner || IsServer) return;

        transform.position = Vector3.Lerp(transform.position, targetPosition, smoothSpeed * Time.deltaTime);
    }
}