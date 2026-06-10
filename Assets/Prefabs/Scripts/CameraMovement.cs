using System.Collections;
using UnityEngine;
using Unity.Netcode;

public class CameraMovement : NetworkBehaviour
{
    [Header("Player Settings")]
    public Transform player;

    [Header("Follow Settings")]
    private Vector3 followOffset = new Vector3(-3.5f, 14.42f, 0); // Стартовый отступ
    public float followSpeed = 5f;

    [Header("Zoom Settings")]
    public float zoomSensitivity = 2f;
    public float minY = 8f;
    public float maxY = 14f;

    private void Start()
    {
        // Установка начального положения и угла
        transform.position = player.position + followOffset;
        transform.rotation = Quaternion.Euler(80f, 90f, 0f);
    }

    private void LateUpdate()
    {
        // Цель — позиция игрока + смещение (с текущим Y)
        Vector3 targetPos = player.position + followOffset;
        targetPos.y = transform.position.y; // оставляем текущую высоту камеры

        // Плавное перемещение камеры к цели
        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * followSpeed);

        // Зум колесом мыши (изменение Y камеры)
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.01f)
        {
            float newY = Mathf.Clamp(transform.position.y - scroll * zoomSensitivity * 5f, minY, maxY);
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);

            // Обновляем offset.y чтобы при следовании сохранялся нужный уровень
            followOffset.y = newY - player.position.y;
        }
    }
}
