using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy_Skeleton : Entity
{
    [Header("Move info")]
    [SerializeField] private float moveSpeed;

    [Header("Player detection")]
    [SerializeField] private float playerCheckDistance;
    [SerializeField] private LayerMask whatIsPlayer;

    [Header("Attack info")]
    [SerializeField] private float attackRange = 1.2f;
    [SerializeField] private float attackCooldown = 1f;

    private RaycastHit2D playerHit;
    private float attackCooldownTimer;

    public float MoveSpeed => moveSpeed;
    public float AttackRange => attackRange;
    public float AttackCooldown => attackCooldown;
    public float AttackCooldownTimer { get => attackCooldownTimer; set => attackCooldownTimer = value; }
    public bool CanAttack => attackCooldownTimer < 0;
    public int FacingDirection => facingDirection;
    public bool IsGrounded => isGrounded;
    public bool IsWallDetected => isWallDetected;
    public bool IsPlayerDetected => playerHit;
    public float PlayerDistance => playerHit ? playerHit.distance : Mathf.Infinity;
    public Rigidbody2D RB => rb;
    public FSM.StateMachine StateMachine => stateMachine;

    public void SetVelocity(float x, float y) => rb.velocity = new Vector2(x, y);
    public new void Flip() => base.Flip();

    protected override void Start()
    {
        base.Start();
        stateMachine.Initialize(new SkeletonPatrolState(this));
    }

    protected override void Update()
    {
        base.Update();

        attackCooldownTimer -= Time.deltaTime;

        stateMachine.Update();
        AnimatorControllers();
    }

    public void AttackOver()
    {
        if (!(stateMachine.CurrentState is SkeletonAttackState))
            return;

        if (IsPlayerDetected)
            stateMachine.ChangeState(new SkeletonChaseState(this));
        else
            stateMachine.ChangeState(new SkeletonPatrolState(this));
    }

    private void AnimatorControllers()
    {
        if (anim == null)
            return;

        anim.SetBool("isMoving", Mathf.Abs(rb.velocity.x) > 0.01f);
        anim.SetBool("isAttacking", stateMachine.CurrentState is SkeletonAttackState);
    }

    protected override void CollisionChecks()
    {
        base.CollisionChecks();

        playerHit = Physics2D.Raycast(transform.position, Vector2.right, playerCheckDistance * facingDirection, whatIsPlayer);
    }

    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(transform.position, new Vector3(transform.position.x + playerCheckDistance * facingDirection, transform.position.y));
    }
}
