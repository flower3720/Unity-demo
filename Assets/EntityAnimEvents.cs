using UnityEngine;

public abstract class EntityAnimEvents : MonoBehaviour
{
    private Entity entity;

    void Start()
    {
        entity = GetComponentInParent<Entity>();
    }

    public void AnimationTrigger()
    {
        entity.AttackOver();
    }

    public void AttackHitTrigger()
    {
        entity.AttackHit();
    }
}
