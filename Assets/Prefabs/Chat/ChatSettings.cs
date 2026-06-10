using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class ChatSettings : MonoBehaviour
{
    private bool x = true;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void CloseChat()
    {
        StartCoroutine(OpenChat());
    }

    private IEnumerator OpenChat()
    {
        x = false;

        GetComponent<TextMeshProUGUI>().color = new Vector4(1, 1, 1, 0.4f);

        yield return new WaitForSeconds(2f);

        x = true;

        for (float i = 0.4f; i > 0; i -= 0.01f)
        {
            if (!x) { break; }
            GetComponent<TextMeshProUGUI>().color = new Vector4(1, 1, 1, i);
            yield return new WaitForSeconds(0.01f);
        }
    }
}
