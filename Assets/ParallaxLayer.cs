using UnityEngine;

[DefaultExecutionOrder(100)]
public class ParallaxLayer : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float horizontalFactor = 1f;

    private void LateUpdate()
    {
        if (cameraTransform == null)
            return;

        Vector3 position = transform.position;
        position.x = cameraTransform.position.x * horizontalFactor;
        transform.position = position;
    }
}
