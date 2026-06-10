using System.Collections;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.UI;

public class TimeOfDayControl : NetworkBehaviour
{
    [Header("Artifact")]
    public NetworkVariable<int> globalArtifactCount = new NetworkVariable<int>(
    0,
    NetworkVariableReadPermission.Everyone,
    NetworkVariableWritePermission.Server // Только владелец может изменять
    );

    public enum TimeState
    {
        Day,
        Night,
        FullMoon
    }

    [Header("Fog")]
    public Color dayFogColor = new Color(0.8f, 0.9f, 1f);
    public Color nightFogColor = new Color(0.05f, 0.05f, 0.1f);
    public Color fullMoonFogColor = new Color(0.1f, 0.1f, 0.2f);
    public float fogDensity = 0.05f;

    [Header("Reflection Probe")]
    public ReflectionProbe reflectionProbe;
    public Color dayReflectionColor = new Color(1f, 1f, 1f);
    public Color nightReflectionColor = new Color(0.1f, 0.1f, 0.2f);
    public Color fullMoonReflectionColor = new Color(0.3f, 0.3f, 0.4f);

    [Header("Durations")]
    public float fadeDuration = 5f;
    public float lengthOfDay = 300f;
    public float lengthOfNight = 300f;
    public float lengthOfFullMoon = 300f;

    [Header("Lever UI")]
    public Transform leverTransform;
    public Image leverSpriteRenderer;
    public Sprite daySprite;
    public Sprite nightSprite;
    public Sprite fullMoonSprite;

    public TimeState currentState;
    private EnemySpawn es;

    public void WaitForStart()
    {
        if (!IsServer) return;

        es = FindAnyObjectByType<EnemySpawn>();
        currentState = TimeState.Day;
        ApplyTimeRpc(currentState);
    }

    [Rpc(SendTo.Everyone)]
    private void ApplyTimeRpc(TimeState newState)
    {
        currentState = newState;
        StopAllCoroutines();
        StartCoroutine(HandleTimeTransition(newState));

        if (IsServer)
        {
            int temp_state = 0;
            switch (newState)
            {
                case TimeState.Day: temp_state = 0; break;
                case TimeState.Night: temp_state = 1; break;
                case TimeState.FullMoon: temp_state = 2; break;
            }
            es.dayTime = temp_state;
            es.SwitchDayTime();
        }
    }

    private IEnumerator HandleTimeTransition(TimeState state)
    {
        float phaseDuration = state switch
        {
            TimeState.Day => lengthOfDay,
            TimeState.Night => lengthOfNight,
            TimeState.FullMoon => lengthOfFullMoon,
            _ => 10f
        };

        // Обновление спрайта рычага заранее
        switch (state)
        {
            case TimeState.Day:
                leverSpriteRenderer.sprite = daySprite;
                break;
            case TimeState.Night:
                leverSpriteRenderer.sprite = nightSprite;
                break;
            case TimeState.FullMoon:
                leverSpriteRenderer.sprite = fullMoonSprite;
                break;
        }

        // Одновременно запустить вращение и смену фона
        Coroutine rotation = StartCoroutine(RotateLever(phaseDuration));
        Coroutine transition = StartCoroutine(TransitionToState(state));

        yield return new WaitForSeconds(phaseDuration);

        StopCoroutine(rotation); // безопасно, если завершилось
        StopCoroutine(transition);

        // Начинаем следующую фазу
        if (IsServer)
        {
            switch (state)
            {
                case TimeState.Day:
                    StartCoroutine(WaitAndSwitch(0f, TimeState.Night));
                    break;
                case TimeState.Night:
                    StartCoroutine(WaitAndSwitch(0f, TimeState.Day));
                    break;
                case TimeState.FullMoon:
                    StartCoroutine(WaitAndSwitch(0f, TimeState.Day));
                    break;
            }
        }
    }

    private IEnumerator TransitionToState(TimeState state)
    {
        Color startFog = RenderSettings.fogColor;
        Color targetFog = dayFogColor;

        Color startReflection = reflectionProbe.backgroundColor;
        Color targetReflection = dayReflectionColor;

        switch (state)
        {
            case TimeState.Day:
                targetFog = dayFogColor;
                targetReflection = dayReflectionColor;
                break;
            case TimeState.Night:
                targetFog = nightFogColor;
                targetReflection = nightReflectionColor;
                break;
            case TimeState.FullMoon:
                targetFog = fullMoonFogColor;
                targetReflection = fullMoonReflectionColor;
                break;
        }

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeDuration;

            RenderSettings.fogColor = Color.Lerp(startFog, targetFog, t);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, fogDensity, t);
            reflectionProbe.backgroundColor = Color.Lerp(startReflection, targetReflection, t);
            reflectionProbe.RenderProbe();
            yield return null;
        }

        reflectionProbe.RenderProbe();
    }

    private IEnumerator WaitAndSwitch(float waitTime, TimeState nextState)
    {
        yield return new WaitForSeconds(waitTime);
        ApplyTimeRpc(nextState);
    }

    private IEnumerator RotateLever(float duration)
    {
        if (leverTransform == null) yield break;

        if (Mathf.Abs(leverTransform.localEulerAngles.z) - 0.1f > 0)
        {
            duration -= fadeDuration;
            // 1. Вернуть рычаг к нулю через 360 - текущий угол
            float currentZ = leverTransform.localEulerAngles.z;
            float resetTargetAngle = 180.1f; // полный круг до 0
            float resetElapsed = 0f;
            float resetDuration = fadeDuration / 2;

            while (resetElapsed < resetDuration)
            {
                resetElapsed += Time.deltaTime;
                float t = resetElapsed / resetDuration;
                float newZ = Mathf.LerpAngle(currentZ, resetTargetAngle, t);
                leverTransform.localEulerAngles = new Vector3(0f, 0f, newZ);
                yield return null;
            }

            currentZ = leverTransform.localEulerAngles.z;
            resetTargetAngle = -359f; // полный круг до 0
            resetElapsed = 0f;

            while (resetElapsed < resetDuration)
            {
                resetElapsed += Time.deltaTime;
                float t = resetElapsed / resetDuration;
                float newZ = Mathf.LerpAngle(currentZ, resetTargetAngle, t);
                leverTransform.localEulerAngles = new Vector3(0f, 0f, newZ);
                yield return null;
            }
        }
        leverTransform.localEulerAngles = new Vector3(0f, 0f, 0f); // гарантированный сброс

        // 2. Плавный поворот на 180° за всю фазу
        float startAngle = 0f;
        float endAngle = -180.1f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float z = Mathf.Lerp(startAngle, endAngle, t);
            leverTransform.localEulerAngles = new Vector3(0f, 0f, z);
            yield return null;
        }

        leverTransform.localEulerAngles = new Vector3(0f, 0f, endAngle);
    }


    // Принудительные переходы вручную
    public void DayTime() => StartCoroutine(WaitAndSwitch(0f, TimeState.Day));
    public void NightTime() => StartCoroutine(WaitAndSwitch(0f, TimeState.Night));
    public void FullMoonTime() => StartCoroutine(WaitAndSwitch(0f, TimeState.FullMoon));

    public void ChangeArtifactCount(int changeValue)
    {
        ChangeArtifactCountRpc(changeValue);
    }

    [Rpc(SendTo.Server)]
    private void ChangeArtifactCountRpc(int changeValue)
    {
        globalArtifactCount.Value += changeValue;
    }
}
