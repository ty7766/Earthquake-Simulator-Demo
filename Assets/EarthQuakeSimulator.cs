using UnityEngine;
using System.Collections;

// 공식: PGA = (5600 * Exp(0.8 * M)) / (R + 40)^2
public class EarthQuakeSimulator : MonoBehaviour
{
    [Header("지진 데이터 설정")]
    [Tooltip("리히터 규모 (Magnitude) - 지진의 절대 에너지")]
    [Range(0f, 9.0f)]
    public float magnitude = 5.0f;

    [Tooltip("진앙지로부터의 거리 (Epicentral Distance) - 단위: km")]
    [Range(0f, 500f)]
    public float distance = 10.0f; // 기본 10km

    [Tooltip("지진 지속 시간")]
    public float duration = 10.0f;

    [Header("시뮬레이션 보정")]
    [Tooltip("PGA(gal)를 유니티 단위로 변환하는 계수")]
    public float sensitivity = 0.01f; // 1 gal = 1 cm/s^2, 유니티는 1 unit = 1 meter

    private Vector3 initialPosition;
    private bool isSimulating = false;

    void Start()
    {
        initialPosition = transform.position;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space) && !isSimulating)
        {
            StartCoroutine(SimulateEarthquake());
        }
    }

    IEnumerator SimulateEarthquake()
    {
        isSimulating = true;
        float elapsedTime = 0.0f;

        // 1. [핵심 로직] Esteva (1974) 감쇠 공식 적용
        // 결과값 pga_gal의 단위는 cm/s^2 (gal) 입니다.
        // 분모의 (distance + 40)은 거리가 0일 때 무한대로 발산하는 것을 막는 상수항입니다.
        float numerator = 5600f * Mathf.Exp(0.8f * magnitude);
        float denominator = Mathf.Pow((distance + 40f), 2.0f);

        float pga_gal = numerator / denominator;

        // g단위 변환 (1g ≈ 980 gal) - 로그 찍어보기 위함
        float pga_g = pga_gal / 980.0f;

        Debug.Log($"시뮬레이션 시작!");
        Debug.Log($"입력값 -> 규모: {magnitude}, 거리: {distance}km");
        Debug.Log($"계산된 PGA: {pga_gal:F2} gal ({pga_g:F4} g)");

        while (elapsedTime < duration)
        {
            // 거리(distance)에 따른 P파/S파 도달 시간 지연 (Time Lag) 적용
            // P파 속도 ≈ 6km/s, S파 속도 ≈ 3.5km/s 라고 가정
            // 거리가 멀수록 S파가 늦게 도착함.
            float sWaveDelay = distance / 3.5f - distance / 6.0f;

            // 너무 길어지면 지루하니까 시뮬레이션용으로 약간 단축 (최대 3초 딜레이)
            float simDelay = Mathf.Clamp(sWaveDelay * 0.1f, 0f, 3.0f);

            float normalizedTime = elapsedTime / duration;

            // Envelope (포락선): 거리가 멀수록 진동이 뭉툭해지고 길게 늘어지는 특성 반영
            float envelope = 0f;
            if (normalizedTime < 0.2f) envelope = normalizedTime * 5f;
            else envelope = 1f - normalizedTime;

            // 진동 생성 (Esteva 공식으로 구한 pga_gal을 진폭으로 사용)
            float freq = 10.0f; // 진동 주파수

            // S파 도착 전(delay 전)에는 약한 진동, 도착 후 강한 진동
            float phaseMultiplier = (elapsedTime > simDelay) ? 1.0f : 0.2f;

            float x = (Mathf.PerlinNoise(Time.time * freq, 0) - 0.5f) * pga_gal * sensitivity * envelope * phaseMultiplier;
            float z = (Mathf.PerlinNoise(0, Time.time * freq) - 0.5f) * pga_gal * sensitivity * envelope * phaseMultiplier;
            float y = (Mathf.PerlinNoise(Time.time * freq, Time.time) - 0.5f) * pga_gal * sensitivity * 0.5f * envelope; // 수직은 약하게

            transform.position = initialPosition + new Vector3(x, y, z);

            elapsedTime += Time.deltaTime;
            yield return null;
        }

        transform.position = initialPosition;
        isSimulating = false;
        Debug.Log("상황 종료");
    }
}