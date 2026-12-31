using Unity.Netcode;
using UnityEngine;
using TMPro;

public class PlayerStats : NetworkBehaviour
{
    [SerializeField] private TMP_Text healthText;

    // Vida sincronizada: la leen todos, solo la cambia el servidor.
    private NetworkVariable<int> health =
        new NetworkVariable<int>(
            100,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    public int Health => health.Value;

    private void Awake()
    {
        // Busca el texto dentro del propio jugador.
        healthText = GetComponentInChildren<TMP_Text>();
    }

    public override void OnNetworkSpawn()
    {
        ServerSetHealth(health.Value);

        // El texto de los demás jugadores se ve en gris.
        if (!IsOwner && healthText != null)
            healthText.color = Color.gray;

        // Avisa cuando cambie la vida y muestra el valor inicial.
        health.OnValueChanged += OnHealthChanged;
        UpdateText(health.Value);
    }

    private void OnHealthChanged(int oldValue, int newValue)
    {
        Debug.Log($"[{name}] Vida: {oldValue} -> {newValue}");
        UpdateText(newValue);
    }

    public override void OnNetworkDespawn()
    {
        health.OnValueChanged -= OnHealthChanged;
    }

    public void ServerSetHealth(int value)
    {
        if (!IsServer) return;

        // La vida nunca baja de 0 ni pasa de 100.
        health.Value = Mathf.Clamp(value, 0, 100);
    }

    public void ServerResetHealth()
    {
        if (!IsServer) return;
        health.Value = 100;
    }

    private void UpdateText(int value)
    {
        if (healthText != null)
            healthText.text = value.ToString();
    }
}