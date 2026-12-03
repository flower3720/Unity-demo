using UnityEngine;

public abstract class PlayerGroundedState : FSM.IState
{
    protected readonly Player p;

    protected PlayerGroundedState(Player p)
    {
        this.p = p;
    }

    public abstract void Enter();
    public abstract void Update();

    protected void HandleCommonInput()
    {
        if (Input.GetKeyDown(KeyCode.Space) && p.IsGrounded)
            p.SetVelocity(p.RB.velocity.x, p.JumpForce);

        if (Input.GetKeyDown(KeyCode.LeftShift) && p.CanDash)
            p.StateMachine.ChangeState(new PlayerDashState(p));

        if (Input.GetKeyDown(KeyCode.Mouse0) && p.IsGrounded)
            p.StateMachine.ChangeState(new PlayerAttackState(p));
    }

    public void FixedUpdate() { }
    public virtual void Exit() { }
}

public class PlayerIdleState : PlayerGroundedState
{
    public PlayerIdleState(Player p) : base(p) { }

    public override void Enter() { }

    public override void Update()
    {
        p.SetVelocity(0, p.RB.velocity.y);

        if (Mathf.Abs(p.XInput) > 0.01f)
            p.StateMachine.ChangeState(new PlayerMoveState(p));

        HandleCommonInput();
    }
}

public class PlayerMoveState : PlayerGroundedState
{
    public PlayerMoveState(Player p) : base(p) { }

    public override void Enter() { }

    public override void Update()
    {
        p.SetVelocity(p.XInput * p.MoveSpeed, p.RB.velocity.y);

        if (Mathf.Abs(p.XInput) < 0.01f)
            p.StateMachine.ChangeState(new PlayerIdleState(p));

        HandleCommonInput();
    }
}

public class PlayerDashState : FSM.IState
{
    private readonly Player p;
    private float dashTime;

    public PlayerDashState(Player p)
    {
        this.p = p;
    }

    public void Enter()
    {
        dashTime = p.DashDuration;
        p.DashCooldownTimer = p.DashCooldown;
        p.SetVelocity(p.FacingDirection * p.DashSpeed, 0);
    }

    public void Update()
    {
        p.SetVelocity(p.FacingDirection * p.DashSpeed, 0);

        dashTime -= Time.deltaTime;
        if (dashTime <= 0)
        {
            if (Mathf.Abs(p.XInput) > 0.01f)
                p.StateMachine.ChangeState(new PlayerMoveState(p));
            else
                p.StateMachine.ChangeState(new PlayerIdleState(p));
        }
    }

    public void FixedUpdate() { }
    public void Exit() { p.SetVelocity(0, p.RB.velocity.y); }
}

public class PlayerAttackState : FSM.IState
{
    private readonly Player p;

    public PlayerAttackState(Player p)
    {
        this.p = p;
    }

    public void Enter()
    {
        if (p.ComboTimeWindow < 0)
            p.ComboCounter = 0;
        p.ComboTimeWindow = p.ComboTime;
        p.SetVelocity(0, 0);
    }

    public void Update()
    {
        if (Input.GetKeyDown(KeyCode.Mouse0))
            p.AttackBufferTimer = p.AttackBufferTime;
    }

    public void FixedUpdate() { }
    public void Exit() { }
}
