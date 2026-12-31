using UnityEngine;

// Hace que el Canvas mire siempre hacia la cámara.
public class CanvasHealth : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;

    private void Awake()
    {
        // Si no se asigna una cámara a mano, usa la principal.
        if (targetCamera == null)
            targetCamera = Camera.main;
    }

    private void LateUpdate()
    {
        if (targetCamera == null) return;

        // Mira hacia la cámara y gira 180 grados para que el texto no salga al revés.
        transform.LookAt(targetCamera.transform);
        transform.Rotate(0f, 180f, 0f);
    }
}