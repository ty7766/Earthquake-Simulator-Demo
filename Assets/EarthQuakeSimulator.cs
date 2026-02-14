using UnityEngine;
using System.Collections;

// [졸업작품용 지진 시뮬레이터 - 최종 수정본]
// 변경사항: 진앙지 거리 범위를 최대 800km까지 확장
public class ScientificSeismicSimulator : MonoBehaviour
{
    #region 1. 사용자 설정 (User Settings)
    [Header("1. 지진 발생원 정보 (Source Parameters)")]
    [Tooltip("리히터 규모 (Richter Magnitude)")]
    [Range(0f, 9.0f)]
    public float magnitude = 6.0f;

    [Tooltip("진앙지로부터의 거리 (Epicentral Distance, km)")]
    [Range(0f, 800f)]
    public float distance = 20.0f;

    [Tooltip("지진 지속 시간 (Duration, sec)")]
    public float duration = 15.0f;

    [Header("2. 물리 상수 (Physics Constants)")]
    public float vP = 6.0f;
    public float vS = 3.5f;
    public float sensitivity = 0.015f;
    #endregion

    #region 2. 내부 변수 (Internal Variables)
    private Vector3 initialPosition;
    private bool isSimulating = false;

    private float calculatedPGA;      // 최대 지반 가속도
    private float sWaveLagTime;       // S파 도달 지연 시간
    private float dominantFrequency;  // 지진 주파수
    #endregion

    void Start()
    {
        initialPosition = transform.position;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) && !isSimulating)
        {
            StartCoroutine(SimulateSequence());
        }
    }

    // ------------------------------------------------------------------------
    // [메인 루틴] 전체 시뮬레이션 흐름 제어
    // ------------------------------------------------------------------------
    IEnumerator SimulateSequence()
    {
        isSimulating = true;
        CalculateEarthquakeParameters();

        float elapsedTime = 0.0f;
        // 800km일 경우 PGA가 매우 작게 나옵니다.
        Debug.Log($"🚨 시뮬레이션 시작! (PGA: {calculatedPGA:F4} gal, Lag: {sWaveLagTime:F2}s)");

        while (elapsedTime < duration)
        {
            // 2. 현재 시간의 진동 벡터 계산
            Vector3 vibration = CalculateVibrationAtTime(elapsedTime);

            // 3. 위치 적용
            transform.position = initialPosition + vibration;

            elapsedTime += Time.deltaTime;
            yield return null;
        }

        // 종료 및 원위치 복구
        transform.position = initialPosition;
        isSimulating = false;
        Debug.Log("✅ 상황 종료");
    }

    // ------------------------------------------------------------------------
    // 물리 파라미터 사전 계산 (Esteva & Time Lag)
    // ------------------------------------------------------------------------
    void CalculateEarthquakeParameters()
    {
        float numerator = 5600f * Mathf.Exp(0.8f * magnitude);
        float denominator = Mathf.Pow((distance + 40f), 2.0f);
        calculatedPGA = numerator / denominator;

        // B. P파/S파 시차(Time Lag) 계산
        // 800km면 실제로는 1분 넘게 차이나지만, 시뮬레이션 지루함을 방지하기 위해 Clamp 유지
        float lag = (distance / vS) - (distance / vP);
        sWaveLagTime = Mathf.Clamp(lag, 0f, 5.0f); // 800km 고려하여 최대 지연 시간을 3초 -> 5초로 늘림

        // C. 규모에 따른 주파수(Frequency) 결정 (Brune's Model 근사)
        dominantFrequency = Mathf.Max(1.0f, 12.0f - magnitude);
    }

    // ------------------------------------------------------------------------
    // 특정 시간(t)의 진동 벡터 산출 (Perlin Noise & Envelope)
    // ------------------------------------------------------------------------
    Vector3 CalculateVibrationAtTime(float time)
    {
        // A. 포락선(Envelope) 함수
        float normalizedTime = time / duration;
        float envelope = 4.0f * normalizedTime * (1.0f - normalizedTime);

        // B. 위상(Phase) 결정
        bool isSWaveArrived = time > sWaveLagTime;
        float phaseIntensity = isSWaveArrived ? 1.0f : 0.2f;

        // C. Perlin Noise로 불규칙 파동 생성
        Vector3 noiseVector = GeneratePerlinNoiseVector(time);

        // D. 파동 특성에 따른 축별 가중치 적용
        Vector3 finalShake;
        float power = calculatedPGA * sensitivity * envelope * phaseIntensity;

        if (isSWaveArrived)
        {
            // S파(횡파): 수평(X, Z) 진동 우세
            finalShake = new Vector3(noiseVector.x, noiseVector.y * 0.3f, noiseVector.z) * power;
        }
        else
        {
            // P파(종파): 수직(Y) 진동 우세
            finalShake = new Vector3(noiseVector.x * 0.2f, noiseVector.y * 0.8f, noiseVector.z * 0.2f) * power;
        }

        return finalShake;
    }

    // ------------------------------------------------------------------------
    // 펄린 노이즈 생성 메소드
    // ------------------------------------------------------------------------
    Vector3 GeneratePerlinNoiseVector(float time)
    {
        float x = (Mathf.PerlinNoise(time * dominantFrequency, 0f) - 0.5f) * 2f;
        float y = (Mathf.PerlinNoise(0f, time * dominantFrequency) - 0.5f) * 2f;
        float z = (Mathf.PerlinNoise(time * dominantFrequency, time * dominantFrequency) - 0.5f) * 2f;

        return new Vector3(x, y, z);
    }
}