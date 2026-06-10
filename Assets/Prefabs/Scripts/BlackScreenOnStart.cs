using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class BlackScreenOnStart : MonoBehaviour
{
    public float timer = 1f;

    private Image blackScreen;

    public IEnumerator IsBlackScreen()
    {
        yield return new WaitForSeconds(timer);

        blackScreen = GetComponent<Image>();

        for (int i = 0; i < 100f; i++)
        {
            blackScreen.color = new Vector4(0, 0, 0, (100 - i) / 100f);
            yield return new WaitForSeconds(0.015f);
        }

        Destroy(gameObject);
    }
}
