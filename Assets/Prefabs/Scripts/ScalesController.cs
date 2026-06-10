using UnityEngine;
using TMPro;
using Unity.Netcode;
using UnityEngine.SceneManagement;

public class ScalesController : NetworkBehaviour
{
    public Transform lever; 
    public Transform leftBowl; 
    public Transform rightBowl;
    public TextMeshProUGUI leftText;
    public TextMeshProUGUI rightText;
    private TimeOfDayControl tdc;

    public float maxAngle = 15f;
    public float tiltSpeed = 2f;
    public float maxWeight = 100f;

    public float leftWeight = 0f;
    public float rightWeight = 0f;

    private float targetAngle = 0f;

    private void Start()
    {
        if (!IsHost) { return; }

        SceneManager.sceneLoaded += OnSceneLoaded;
        tdc = FindAnyObjectByType<TimeOfDayControl>();
        UpdateWeight();
    }

    protected new void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.buildIndex == 2)
        {
            tdc = FindAnyObjectByType<TimeOfDayControl>();
        }
    }

    public void AddWeightLeft(float weight)
    {
        leftWeight += weight;
        UpdateWeight();
    }

    public void AddWeightRight(float weight)
    {
        rightWeight += weight;
        UpdateWeight();
    }

    public void UpdateWeight()
    {
        leftText.text = ((int)leftWeight).ToString();
        rightText.text = ((int)rightWeight).ToString();
        // Разница весов
        float weightDiff = (rightWeight - leftWeight) / maxWeight;

        // Целевой угол рычага
        targetAngle = Mathf.Clamp(weightDiff, -1f, 1f) * maxAngle;

        // Текущее значение угла Z (в диапазоне от -180 до 180)
        float currentZ = lever.localEulerAngles.z;
        if (currentZ > 180) currentZ -= 360;

        // Интерполяция угла
        float newZ = Mathf.Lerp(currentZ, targetAngle, tiltSpeed);
        lever.localEulerAngles = new Vector3(0, 0, newZ);

        leftBowl.localEulerAngles = new Vector3(0, 0, -newZ);
        rightBowl.localEulerAngles = new Vector3(0, 0, -newZ);

        if (Mathf.Abs(rightWeight - leftWeight) > maxWeight)
        {
            Debug.Log(leftWeight);
            ResetWeights();
            if (IsServer) { tdc.FullMoonTime(); }
        }
    }

    public void ResetWeights()
    {
        leftWeight = 0f;
        rightWeight = 0f;
        leftText.text = "0";
        rightText.text = "0";
    }
}