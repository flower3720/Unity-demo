using UnityEngine;

public class Player : Entity
{
    public float XInput { get; private set; }

    [Header("Move info")]
    [SerializeField] private float moveSpeed;
    [SerializeField] private float jumpForce;

    [Header("Dash Info")]
    [SerializeField] private float dashSpeed;
    [SerializeField] private float dashDuration;
    [SerializeField] private float dashCooldown;
    private float dashCooldownTimer;
    private bool wasGrounded;

    [Header("Attack Info")]
    [SerializeField] private float comboTime;
    [SerializeField] private float attackBufferTime = 0.15f;
    private float comboTimeWindow;
    private float attackBufferTimer;
    private int comboCounter;

    public float MoveSpeed => moveSpeed;
    public float JumpForce => jumpForce;
    public float DashSpeed => dashSpeed;
    public float DashDuration => dashDuration;
    public float DashCooldown => dashCooldown;
    public float ComboTime => comboTime;
    public float ComboTimeWindow { get => comboTimeWindow; set => comboTimeWindow = value; }
    public float DashCooldownTimer { get => dashCooldownTimer; set => dashCooldownTimer = value; }
    public int ComboCounter { get => comboCounter; set => comboCounter = value > 2 ? 0 : value; }
    public float AttackBufferTimer { get => attackBufferTimer; set => attackBufferTimer = value; }
    public float AttackBufferTime => attackBufferTime;
    public bool HasAttackBuffer => attackBufferTimer > 0;
    public bool CanDash => dashCooldownTimer < 0;
    public int FacingDirection => facingDirection;
    public bool IsGrounded => isGrounded;
    public Rigidbody2D RB => rb;
    public FSM.StateMachine StateMachine => stateMachine;

    public void SetVelocity(float x, float y) => rb.velocity = new Vector2(x, y);

    protected override void Start()
    {
        base.Start();
        stateMachine.Initialize(new PlayerIdleState(this));
    }

    protected override void Update()
    {
        base.Update();

        if (isGrounded && !wasGrounded)
            dashCooldownTimer = 0;
        wasGrounded = isGrounded;

        XInput = Input.GetAxisRaw("Horizontal");
        dashCooldownTimer -= Time.deltaTime;
        comboTimeWindow -= Time.deltaTime;
        attackBufferTimer -= Time.deltaTime;

        stateMachine.Update();

        FlipController();
        AnimatorControllers();
    }

    public void AttackOver()
    {
        ComboCounter = comboCounter + 1;
        if (HasAttackBuffer && isGrounded)
        {
            attackBufferTimer = 0;
            stateMachine.ChangeState(new PlayerAttackState(this));
        }
        else
        {
            stateMachine.ChangeState(new PlayerIdleState(this));
        }
    }

    private void AnimatorControllers()
    {
        bool isMoving = rb.velocity.x != 0;
        bool isDashing = stateMachine.CurrentState is PlayerDashState;
        bool isAttacking = stateMachine.CurrentState is PlayerAttackState;

        anim.SetFloat("yVelocity", rb.velocity.y);
        anim.SetBool("isMoving", isMoving);
        anim.SetBool("isGrounded", isGrounded);
        anim.SetBool("isDashing", isDashing);
        anim.SetBool("isAttacking", isAttacking);
        anim.SetInteger("comboCounter", comboCounter);
    }

    private void FlipController()
    {
        if (rb.velocity.x > 0 && !facingRight)
            Flip();
        else if (rb.velocity.x < 0 && facingRight)
            Flip();
    }
}
