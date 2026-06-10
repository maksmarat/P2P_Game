using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NullScene : MonoBehaviour
{
    void Start()
    {
        StartCoroutine(Delay());
    }

    IEnumerator Delay()
    {
        yield return new WaitForSeconds(0.5f);

        SceneManager.LoadScene(0);
    }
}
