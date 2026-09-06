using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(ObstacleInfo))]
public class UfoLaserObstacle : MonoBehaviour
{
    [Header("Stage")]
    [Tooltip("비어 있으면 현재 씬에서 자동으로 찾습니다.")]
    [SerializeField]
    private StageInitializer stageInitializer;

    [Header("UFO")]
    [Tooltip("실제로 이동할 UFO 오브젝트")]
    [SerializeField]
    private Transform ufoVisual;

    [Tooltip("UFO 이동 속도")]
    [SerializeField, Min(0.1f)]
    private float ufoMoveSpeed = 5f;

    [Header("Laser Points")]
    [Tooltip("맵에 미리 배치한 레이저 포인트 목록")]
    [SerializeField]
    private LaserPoint[] laserPoints;

    [Header("Attack Timing")]
    [Tooltip("스테이지 시작 후 최초 공격까지의 시간")]
    [SerializeField, Min(0f)]
    private float initialDelay = 3f;

    [Tooltip("UFO가 내려온 뒤 경고 레이저를 보여주는 시간")]
    [SerializeField, Min(0f)]
    private float warningDuration = 2f;

    [Tooltip("UFO가 상단으로 돌아간 후 발사까지의 시간")]
    [SerializeField, Min(0f)]
    private float fireDelay = 2f;

    [Tooltip("실제 레이저가 유지되는 시간")]
    [SerializeField, Min(0.05f)]
    private float laserActiveDuration = 1f;

    [Header("Repeat Timing")]
    [Tooltip("다음 공격까지 기다리는 최소 시간")]
    [SerializeField, Min(0f)]
    private float minRepeatDelay = 7f;

    [Tooltip("다음 공격까지 기다리는 최대 시간")]
    [SerializeField, Min(0f)]
    private float maxRepeatDelay = 12f;

    [Tooltip("직전에 사용한 레이저 포인트를 연속으로 선택하지 않음")]
    [SerializeField]
    private bool preventSamePointTwice = true;

    private Coroutine loopCoroutine;
    private LaserPoint activePoint;
    private int previousPointIndex = -1;

    private void Awake()
    {
        ResolveReferences();
        HideAllLasers();
        HideUfo();
    }

    private void OnEnable()
    {
        if (loopCoroutine == null)
            loopCoroutine = StartCoroutine(ObstacleLoop());
    }

    private void OnDisable()
    {
        if (loopCoroutine != null)
        {
            StopCoroutine(loopCoroutine);
            loopCoroutine = null;
        }

        CleanupSequence();
    }

    private void ResolveReferences()
    {
        if (stageInitializer == null)
        {
            stageInitializer =
                FindFirstObjectByType<StageInitializer>();
        }
    }

    private IEnumerator ObstacleLoop()
    {
        // StageInitializer가 있으면 플레이어와 줄 배치가
        // 완전히 끝난 후부터 기믹을 작동시킵니다.
        if (stageInitializer != null)
        {
            yield return new WaitUntil(
                () => stageInitializer == null ||
                      stageInitializer.IsSetupComplete
            );
        }
        else
        {
            Debug.LogWarning(
                $"{name}: StageInitializer를 찾지 못했습니다. " +
                "즉시 UFO 레이저 시스템을 시작합니다.",
                this
            );
        }

        if (initialDelay > 0f)
            yield return new WaitForSeconds(initialDelay);

        while (isActiveAndEnabled)
        {
            LaserPoint selectedPoint =
                SelectRandomPoint();

            if (selectedPoint == null)
            {
                Debug.LogWarning(
                    $"{name}: 사용할 수 있는 LaserPoint가 없습니다.",
                    this
                );

                break;
            }

            activePoint = selectedPoint;

            yield return RunAttackSequence(selectedPoint);

            activePoint = null;

            float repeatDelay = Random.Range(
                minRepeatDelay,
                maxRepeatDelay
            );

            if (repeatDelay > 0f)
                yield return new WaitForSeconds(repeatDelay);
            else
                yield return null;
        }

        loopCoroutine = null;
    }

    private IEnumerator RunAttackSequence(
        LaserPoint point)
    {
        if (point == null)
            yield break;

        point.HideAll();

        // UFO를 선택된 포인트의 맵 상단 위치로 옮깁니다.
        // UFO가 숨겨져 있으므로 순간이동은 보이지 않습니다.
        if (ufoVisual != null)
        {
            ufoVisual.gameObject.SetActive(false);
            ufoVisual.position = point.UfoTopPosition;
            ufoVisual.gameObject.SetActive(true);
        }

        // 1. UFO가 맵에 설정된 경고 위치까지 내려옵니다.
        yield return MoveUfoTo(
            point.UfoWarningPosition
        );

        // 2. 미리 설치된 경고 레이저를 표시합니다.
        point.ShowWarning();

        if (warningDuration > 0f)
            yield return new WaitForSeconds(warningDuration);

        point.HideWarning();

        // 3. UFO가 해당 포인트의 상단 위치로 돌아갑니다.
        yield return MoveUfoTo(
            point.UfoTopPosition
        );

        HideUfo();

        // 4. UFO가 상단으로 돌아간 뒤 대기합니다.
        // 기본값은 요구사항에 맞게 2초입니다.
        if (fireDelay > 0f)
            yield return new WaitForSeconds(fireDelay);

        // 5. 처음 예고했던 위치의 실제 레이저를 켭니다.
        point.Fire();

        if (laserActiveDuration > 0f)
        {
            yield return new WaitForSeconds(
                laserActiveDuration
            );
        }

        point.StopFiring();
    }

    private IEnumerator MoveUfoTo(
        Vector3 targetPosition)
    {
        if (ufoVisual == null)
            yield break;

        float sqrArrivalDistance = 0.0001f;

        while (
            (ufoVisual.position - targetPosition).sqrMagnitude >
            sqrArrivalDistance)
        {
            ufoVisual.position = Vector3.MoveTowards(
                ufoVisual.position,
                targetPosition,
                ufoMoveSpeed * Time.deltaTime
            );

            yield return null;
        }

        ufoVisual.position = targetPosition;
    }

    private LaserPoint SelectRandomPoint()
    {
        int validPointCount = CountValidPoints();

        if (validPointCount == 0)
            return null;

        // 포인트가 한 개뿐이면 해당 포인트를 사용합니다.
        if (validPointCount == 1)
        {
            for (int i = 0; i < laserPoints.Length; i++)
            {
                if (laserPoints[i] == null)
                    continue;

                previousPointIndex = i;
                return laserPoints[i];
            }
        }

        int selectedIndex;

        do
        {
            selectedIndex =
                Random.Range(0, laserPoints.Length);
        }
        while (
            laserPoints[selectedIndex] == null ||
            ShouldRejectPreviousPoint(selectedIndex)
        );

        previousPointIndex = selectedIndex;

        return laserPoints[selectedIndex];
    }

    private bool ShouldRejectPreviousPoint(
        int selectedIndex)
    {
        if (!preventSamePointTwice)
            return false;

        if (CountValidPoints() < 2)
            return false;

        return selectedIndex == previousPointIndex;
    }

    private int CountValidPoints()
    {
        if (laserPoints == null)
            return 0;

        int count = 0;

        for (int i = 0; i < laserPoints.Length; i++)
        {
            if (laserPoints[i] != null)
                count++;
        }

        return count;
    }

    private void HideUfo()
    {
        if (ufoVisual != null)
            ufoVisual.gameObject.SetActive(false);
    }

    private void HideAllLasers()
    {
        if (laserPoints == null)
            return;

        for (int i = 0; i < laserPoints.Length; i++)
        {
            LaserPoint point = laserPoints[i];

            if (point != null)
                point.HideAll();
        }
    }

    private void CleanupSequence()
    {
        if (activePoint != null)
            activePoint.HideAll();

        HideAllLasers();
        HideUfo();

        activePoint = null;
    }

    private void OnValidate()
    {
        ufoMoveSpeed = Mathf.Max(
            0.1f,
            ufoMoveSpeed
        );

        initialDelay = Mathf.Max(
            0f,
            initialDelay
        );

        warningDuration = Mathf.Max(
            0f,
            warningDuration
        );

        fireDelay = Mathf.Max(
            0f,
            fireDelay
        );

        laserActiveDuration = Mathf.Max(
            0.05f,
            laserActiveDuration
        );

        minRepeatDelay = Mathf.Max(
            0f,
            minRepeatDelay
        );

        maxRepeatDelay = Mathf.Max(
            minRepeatDelay,
            maxRepeatDelay
        );
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (laserPoints == null)
            return;

        Gizmos.color = new Color(
            1f,
            0.25f,
            0.1f,
            0.8f
        );

        foreach (LaserPoint point in laserPoints)
        {
            if (point == null)
                continue;

            Gizmos.DrawLine(
                point.UfoTopPosition,
                point.UfoWarningPosition
            );
        }
    }
#endif
}