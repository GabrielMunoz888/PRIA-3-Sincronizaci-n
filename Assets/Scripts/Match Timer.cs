using Unity.Netcode;
using UnityEngine;
using TMPro;

public class MatchTimer : NetworkBehaviour
{
    [SerializeField] private TMP_Text timerText;

    // Segundos de partida: los leen todos, solo los cambia el servidor.
    private NetworkVariable<int> seconds =
        new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private float counter;

    public override void OnNetworkSpawn()
    {
        seconds.OnValueChanged += OnSecondsChanged;

        // Quien entra tarde muestra directamente el tiempo del servidor.
        UpdateText(seconds.Value);
    }

    public override void OnNetworkDespawn()
    {
        seconds.OnValueChanged -= OnSecondsChanged;
    }

    private void Update()
    {
        // Solo cuenta el servidor.
        if (!IsSpawned || !IsServer) return;

        counter += Time.deltaTime;

        if (counter >= 1f)
        {
            counter -= 1f;
            seconds.Value++;
        }
    }

    private void OnSecondsChanged(int oldValue, int newValue)
    {
        UpdateText(newValue);
    }

    private void UpdateText(int value)
    {
        timerText.text = "Tiempo: " + value + " s";
    }
}