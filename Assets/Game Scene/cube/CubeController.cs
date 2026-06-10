using UnityEngine;
using Unity.Netcode;
using System.Collections;

public class CubeController : NetworkBehaviour
{
    public float rotationDuration = 1.0f;
    public int additionalSpins = 3;
    public Animator anim;

    private Vector3[] faceRotations = new Vector3[]
    {
        new Vector3(90, 0, 0),         // Грань 1 (вверх)
        new Vector3(0, 0, 0),       // Грань 2 (вниз)
        new Vector3(0, 0, -90),        // Грань 3 (влево)
        new Vector3(0, 0, 90),       // Грань 4 (вправо)
        new Vector3(180, 0, 0),        // Грань 5 (перед)
        new Vector3(-90, 0, 0)        // Грань 6 (зад)
    };

    [Rpc(SendTo.Everyone)]
    public void RotateCubeServerRpc(int number)
    {
        anim.enabled = true;
        anim.Play(number.ToString());
        StartCoroutine(Wait(number));
    }

    private IEnumerator Wait(int number)
    {
        yield return new WaitForSeconds(3f);
        anim.enabled = false;
        transform.eulerAngles = (faceRotations[number - 1]);
    }
}
