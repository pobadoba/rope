using UnityEngine;

public enum EObstacleType
{
    NormalObstacle,
    RotateAsteroid,
    MoveAsteroid,
    TrashBundle,
    Magneticfield,
    SleepingMonster,
    Laser
}

public enum EEffectToPlayer
{
    None = 0,
    Slow,
    Knockback,
    Pull,
    Kill
}

public enum EEffectToRope
{
    None = 0,
    Wrap,
    Cut
}

public class ObstacleInfo : MonoBehaviour
{
    [SerializeField] private string obstacleId;
    [SerializeField] private EObstacleType obstacleType;
    [SerializeField] private EEffectToPlayer effectToPlayer;
    [SerializeField] private EEffectToRope effectToRope;

    public string Id => obstacleId;
    public EObstacleType Type => obstacleType;
    public EEffectToPlayer PlayerEffect => effectToPlayer;
    public EEffectToRope RopeEffect => effectToRope;

    public void SwitchEnable(bool enable)
    {
        gameObject.SetActive(enable);
    }
}