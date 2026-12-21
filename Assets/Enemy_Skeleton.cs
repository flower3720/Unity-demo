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
    [SerializeField] private float attackCooldown = 0.75f;

    [Header("Combat Info")]
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private int attackDamage = 1;
    [SerializeField] private Vector2 attackOffset = new Vector2(0.7f, 0.1f);
    [SerializeField] private float attackRadius = 0.9f;
    [SerializeField] private float hurtDuration = 0.25f;
    [SerializeField] private float invincibleDuration = 0.4f;
    [SerializeField] private float hitFlashDuration = 0.08f;
    [SerializeField] private Vector2 hurtKnockback = new Vector2(3f, 2f);
    [SerializeField] private float deathDelay = 1.25f;

    private RaycastHit2D playerHit;
    private float attackCooldownTimer;
    private int health;
    private bool isDead;
    private float invincibleTimer;
    private float hitFlashTimer;
    private Material flashMaterial;
    private int hurtDirection;

    public float MoveSpeed => moveSpeed;
    public float AttackRange => attackRange;
    public float AttackCooldown => attackCooldown;
    public float AttackCooldownTimer { get => attackCooldownTimer; set => attackCooldownTimer = value; }
    public bool CanAttack => attackCooldownTimer < 0;
    public bool IsPlayerDetected => playerHit;
    public float PlayerDistance => playerHit ? playerHit.distance : Mathf.Infinity;
    public int Health => health;
    public bool IsDead => isDead;
    public int HurtDirection => hurtDirection;
    public float HurtDuration => hurtDuration;
    public float InvincibleDuration => invincibleDuration;
    public bool IsInvincible => invincibleTimer > 0;
    public Vector2 HurtKnockback => hurtKnockback;
    public float DeathDelay => deathDelay;

    protected override void Start()
    {
        base.Start();
        SetupFlashMaterial();
        health = maxHealth;
        if (sr != null)
            sr.sortingOrder = 5;
    }

    protected override void InitializeStateMachine()
    {
        stateMachine.Initialize(new SkeletonPatrolState(this));
    }

    private void SetupFlashMaterial()
    {
        if (sr == null)
            return;

        Shader shader = Resources.Load<Shader>("SpriteWhiteFlash");
        if (shader == null)
            return;

        flashMaterial = new Material(shader);
        sr.sharedMaterial = flashMaterial;
    }

    private void OnDestroy()
    {
        if (flashMaterial != null)
            Destroy(flashMaterial);
    }

    protected override void Update()
    {
        base.Update();

        attackCooldownTimer -= Time.deltaTime;
        if (invincibleTimer > 0)
            invincibleTimer -= Time.deltaTime;
        if (hitFlashTimer > 0)
            hitFlashTimer -= Time.deltaTime;

        UpdateSpriteColor();
        stateMachine.Update();
        AnimatorControllers();
    }

    public override void AttackHit()
    {
        if (!(stateMachine.CurrentState is SkeletonAttackState))
            return;

        foreach (Collider2D hit in AttackHits(attackOffset, attackRadius))
        {
            Player player = hit.GetComponentInParent<Player>();

            if (player != null)
                player.TakeDamage(attackDamage, transform.position.x);
        }
    }

    public override void AttackOver()
    {
        if (!(stateMachine.CurrentState is SkeletonAttackState))
            return;

        attackCooldownTimer = attackCooldown;
        ChaseOrPatrol();
    }

    public void ChaseOrPatrol()
    {
        if (IsPlayerDetected)
            stateMachine.ChangeState(new SkeletonChaseState(this));
        else
            stateMachine.ChangeState(new SkeletonPatrolState(this));
    }

    public void TakeDamage(int damage, float attackerX)
    {
        if (isDead || invincibleTimer > 0)
            return;

        health -= damage;
        hitFlashTimer = hitFlashDuration;

        if (health <= 0)
        {
            health = 0;
            isDead = true;
            FaceAttacker(attackerX);
            stateMachine.ChangeState(new SkeletonDeadState(this));
            return;
        }

        invincibleTimer = invincibleDuration;
        hurtDirection = transform.position.x >= attackerX ? 1 : -1;
        stateMachine.ChangeState(new SkeletonHitState(this));
    }

    private void FaceAttacker(float attackerX)
    {
        bool attackerOnRight = attackerX >= transform.position.x;

        if (attackerOnRight != facingRight)
            Flip();
    }

    private void UpdateSpriteColor()
    {
        if (sr == null)
            return;

        bool solidFlash = hitFlashTimer > 0;

        if (flashMaterial != null)
            flashMaterial.SetFloat("_FlashAmount", solidFlash ? 1f : 0f);

        if (!solidFlash && invincibleTimer > 0)
            sr.color = Mathf.PingPong(Time.time * 16f, 1f) > 0.5f ? Color.white : new Color(1f, 1f, 1f, 0.35f);
        else
            sr.color = Color.white;
    }

    private void AnimatorControllers()
    {
        if (anim == null)
            return;

        bool isStaggered = stateMachine.CurrentState is SkeletonHitState;
        float horizontalSpeed = Mathf.Abs(rb.velocity.x);

        anim.SetFloat("walkSpeed", moveSpeed > 0f ? horizontalSpeed / moveSpeed : 1f);
        anim.SetBool("isMoving", horizontalSpeed > 0.01f && !isStaggered);
        anim.SetBool("isAttacking", stateMachine.CurrentState is SkeletonAttackState);
        anim.SetBool("isDead", stateMachine.CurrentState is SkeletonDeadState);
    }

    protected override void CollisionChecks()
    {
        base.CollisionChecks();

        playerHit = Physics2D.Raycast(transform.position, Vector2.right, playerCheckDistance * facingDirection, whatIsPlayer);
    }

    protected override void OnDrawGizmos()
    {
        if (Application.isPlaying)
            return;

        base.OnDrawGizmos();
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(transform.position, new Vector3(transform.position.x + playerCheckDistance * facingDirection, transform.position.y));
    }
}
