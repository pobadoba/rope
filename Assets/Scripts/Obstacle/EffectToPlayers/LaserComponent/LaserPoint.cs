using UnityEngine;

[DisallowMultipleComponent]
public class LaserPoint : MonoBehaviour
{
    [Header("UFO Anchors")]
    [Tooltip("UFO가 공격 시작 전에 대기하는 맵 기준 상단 위치")]
    [SerializeField]
    private Transform ufoTopAnchor;

    [Tooltip("UFO가 내려와 경고를 표시하는 맵 기준 위치")]
    [SerializeField]
    private Transform ufoWarningAnchor;

    [Header("Laser Objects")]
    [Tooltip("피격 판정이 없는 경고 레이저")]
    [SerializeField]
    private GameObject warningLaser;

    [Tooltip("BoxCollider2D와 KillEffect가 붙은 실제 레이저")]
    [SerializeField]
    private GameObject activeLaser;

    public Vector3 UfoTopPosition
    {
        get
        {
            if (ufoTopAnchor != null)
                return ufoTopAnchor.position;

            return transform.position + Vector3.up * 5f;
        }
    }

    public Vector3 UfoWarningPosition
    {
        get
        {
            if (ufoWarningAnchor != null)
                return ufoWarningAnchor.position;

            return transform.position;
        }
    }

    private void Awake()
    {
        HideAll();
    }

    public void ShowWarning()
    {
        if (activeLaser != null)
            activeLaser.SetActive(false);

        if (warningLaser != null)
            warningLaser.SetActive(true);
    }

    public void HideWarning()
    {
        if (warningLaser != null)
            warningLaser.SetActive(false);
    }

    public void Fire()
    {
        if (warningLaser != null)
            warningLaser.SetActive(false);

        if (activeLaser != null)
            activeLaser.SetActive(true);
    }

    public void StopFiring()
    {
        if (activeLaser != null)
            activeLaser.SetActive(false);
    }

    public void HideAll()
    {
        if (warningLaser != null)
            warningLaser.SetActive(false);

        if (activeLaser != null)
            activeLaser.SetActive(false);
    }

    public bool ValidateReferences()
    {
        bool isValid = true;

        if (ufoTopAnchor == null)
        {
            Debug.LogWarning(
                $"{name}: UfoTopAnchor가 설정되지 않았습니다.",
                this
            );

            isValid = false;
        }

        if (ufoWarningAnchor == null)
        {
            Debug.LogWarning(
                $"{name}: UfoWarningAnchor가 설정되지 않았습니다.",
                this
            );

            isValid = false;
        }

        if (warningLaser == null)
        {
            Debug.LogWarning(
                $"{name}: WarningLaser가 설정되지 않았습니다.",
                this
            );

            isValid = false;
        }

        if (activeLaser == null)
        {
            Debug.LogWarning(
                $"{name}: ActiveLaser가 설정되지 않았습니다.",
                this
            );

            isValid = false;
        }

        return isValid;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Vector3 topPosition = UfoTopPosition;
        Vector3 warningPosition = UfoWarningPosition;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(topPosition, 0.25f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(warningPosition, 0.25f);
        Gizmos.DrawLine(topPosition, warningPosition);
    }
#endif
}