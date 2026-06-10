using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class PingManager : NetworkBehaviour
{
    [Header("Ping")]
    public float currentPing = 5f;
    public Text pingText;
    private float pingInterval = 0.2f;
    private float lastPingTime;
    private float measuredPing;

    [Header("FPS")]
    public float updateInterval = 0.5f;
    float accum = 0.0f;
    int frames = 0;
    float timeleft;
    float fps;

    private void Start()
    {
        if (IsClient)
        {
            timeleft = updateInterval;
            StartCoroutine(PingServerRoutine());
        }
    }

    void Update()
    {
        timeleft -= Time.deltaTime;
        accum += Time.timeScale / Time.deltaTime;
        ++frames;

        if (timeleft <= 0.0f)
        {
            fps = accum / frames;
            timeleft = updateInterval;
            accum = 0.0f;
            frames = 0;
        }

        pingText.text = $"{currentPing:F1} ms   {fps:F1} fps";
    }

    private IEnumerator PingServerRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(pingInterval);
            SendPing();
        }
    }

    private void SendPing()
    {
        lastPingTime = Time.time;
        PingServerRpc();
    }

    [ServerRpc(Delivery = RpcDelivery.Unreliable)]
    private void PingServerRpc(ServerRpcParams rpcParams = default)
    {
        PingResponseClientRpc(rpcParams.Receive.SenderClientId);
    }

    [ClientRpc]
    private void PingResponseClientRpc(ulong clientId, ClientRpcParams clientRpcParams = default)
    {
        if (IsOwner)
        {
            measuredPing = (Time.time - lastPingTime) * 1000f; // в миллисекундах
            currentPing = Mathf.Lerp(currentPing, measuredPing, 0.2f); // сглаживание
        }
    }
}
