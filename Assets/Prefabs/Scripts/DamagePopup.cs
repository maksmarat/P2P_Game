using UnityEngine;
using TMPro;

public class DamagePopup : MonoBehaviour
{
    public TextMeshPro textMesh;

    private float disappearTimer;
    private Color textColor;

    private int currentDamage;
    private const float maxLifetime = 1f;
    private const float refreshThreshold = 0.2f;

    public void Setup(float damage)
    {
        currentDamage = (int)(damage * 10);
        if (currentDamage < 1) currentDamage = 1;

        textMesh.text = currentDamage.ToString();
        textColor = textMesh.color;
        disappearTimer = maxLifetime;
    }

    public void AddDamage(float damage)
    {
        currentDamage += (int)(damage * 10);
        if (currentDamage < 1) currentDamage = 1;

        textMesh.text = currentDamage.ToString();
        disappearTimer = maxLifetime; // сбрасываем таймер исчезновения
    }

    private void Update()
    {
        float moveSpeed = 1f;
        transform.position += Vector3.up * moveSpeed * Time.deltaTime;

        disappearTimer -= Time.deltaTime;
        if (disappearTimer < 0)
        {
            float fadeSpeed = 3f;
            textColor.a -= fadeSpeed * Time.deltaTime;
            textMesh.color = textColor;
            if (textColor.a <= 0f)
                Destroy(gameObject);
        }
    }
}
