using UnityEngine;

public class SkeletonPatrolState : FSM.IState
{
    private readonly Enemy_Skeleton e;

    public SkeletonPatrolState(Enemy_Skeleton e)
    {
        this.e = e;
    }

    public void Enter() { }

    public void Update()
    {
        e.SetVelocity(e.MoveSpeed * e.FacingDirection, e.RB.velocity.y);

        if (!e.IsGrounded || e.IsWallDetected)
            e.Flip();

        if (e.IsPlayerDetected)
            e.StateMachine.ChangeState(new SkeletonChaseState(e));
    }

    public void FixedUpdate() { }
    public void Exit() { }
}

public class SkeletonChaseState : FSM.IState
{
    private readonly Enemy_Skeleton e;

    public SkeletonChaseState(Enemy_Skeleton e)
    {
        this.e = e;
    }

    public void Enter() { }

    public void Update()
    {
        if (!e.IsPlayerDetected)
        {
            e.StateMachine.ChangeState(new SkeletonPatrolState(e));
            return;
        }

        if (e.PlayerDistance <= e.AttackRange)
        {
            e.SetVelocity(0, e.RB.velocity.y);

            if (e.CanAttack)
                e.StateMachine.ChangeState(new SkeletonAttackState(e));
        }
        else
        {
            e.SetVelocity(e.MoveSpeed * 1.5f * e.FacingDirection, e.RB.velocity.y);
        }
    }

    public void FixedUpdate() { }
    public void Exit() { }
}

public class SkeletonAttackState : FSM.IState
{
    private readonly Enemy_Skeleton e;

    public SkeletonAttackState(Enemy_Skeleton e)
    {
        this.e = e;
    }

    public void Enter()
    {
        e.SetVelocity(0, e.RB.velocity.y);
        e.AttackCooldownTimer = e.AttackCooldown;
    }

    public void Update() { }

    public void FixedUpdate() { }
    public void Exit() { }
}

public class SkeletonHitState : FSM.IState
{
    private readonly Enemy_Skeleton e;
    private float hurtTimer;

    public SkeletonHitState(Enemy_Skeleton e)
    {
        this.e = e;
    }

    public void Enter()
    {
        hurtTimer = e.HurtDuration;
        e.SetVelocity(e.HurtDirection * e.HurtKnockback.x, e.HurtKnockback.y);
    }

    public void Update()
    {
        hurtTimer -= Time.deltaTime;

        if (hurtTimer > 0)
            return;

        e.ChaseOrPatrol();
    }

    public void FixedUpdate() { }
    public void Exit() { }
}

public class SkeletonDeadState : FSM.IState
{
    private readonly Enemy_Skeleton e;

    public SkeletonDeadState(Enemy_Skeleton e)
    {
        this.e = e;
    }

    public void Enter()
    {
        e.SetVelocity(0, 0);
        e.DisableBody();
        Object.Destroy(e.gameObject, e.DeathDelay);
    }

    public void Update() { }
    public void FixedUpdate() { }
    public void Exit() { }
}
