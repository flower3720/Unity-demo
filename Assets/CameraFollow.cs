using UnityEngine;

[DefaultExecutionOrder(-10)]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float offsetX = 0.6f;
    [SerializeField] private float smoothTime = 0.18f;
    [SerializeField] private float minX = -8f;
    [SerializeField] private float maxX = 8f;

    private float velocity;

    private void Start()
    {
        if (target == null)
            return;

        Vector3 position = transform.position;
        position.x = Mathf.Clamp(target.position.x + offsetX, minX, maxX);
        transform.position = position;
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        float targetX = Mathf.Clamp(target.position.x + offsetX, minX, maxX);
        Vector3 position = transform.position;
        position.x = Mathf.SmoothDamp(position.x, targetX, ref velocity, smoothTime);
        transform.position = position;
    }
}
