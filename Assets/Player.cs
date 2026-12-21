using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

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

    [Header("Combat Info")]
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private int attackDamage = 1;
    [SerializeField] private Vector2 attackOffset = new Vector2(0.8f, 0.1f);
    [SerializeField] private float attackRadius = 0.9f;
    [SerializeField] private float hurtDuration = 0.34f;
    [SerializeField] private float invincibleDuration = 1f;
    [SerializeField] private Vector2 hurtKnockback = new Vector2(6f, 5f);
    [SerializeField] private float deathDelay = 2f;

    private int health;
    private float invincibleTimer;
    private HashSet<Enemy_Skeleton> damagedEnemies = new HashSet<Enemy_Skeleton>();
    private bool isDead;
    private float dropThroughTimer;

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
    public int Health => health;
    public bool IsDead => isDead;
    public float HurtDuration => hurtDuration;
    public Vector2 HurtKnockback => hurtKnockback;
    public float DeathDelay => deathDelay;

    protected override void Start()
    {
        base.Start();
        health = maxHealth;
        if (sr != null)
            sr.sortingOrder = 10;
    }

    protected override void InitializeStateMachine()
    {
        damagedEnemies = new HashSet<Enemy_Skeleton>();
        stateMachine.Initialize(new PlayerIdleState(this));
    }

    protected override void Update()
    {
        base.Update();

        if (!isDead)
        {
            if (dropThroughTimer > 0f)
            {
                dropThroughTimer -= Time.deltaTime;
                isGrounded = false;
            }

            if (isGrounded && !wasGrounded)
                dashCooldownTimer = 0;
            wasGrounded = isGrounded;

            XInput = Input.GetAxisRaw("Horizontal");
            dashCooldownTimer -= Time.deltaTime;
            comboTimeWindow -= Time.deltaTime;
            attackBufferTimer -= Time.deltaTime;
            invincibleTimer -= Time.deltaTime;
        }

        stateMachine.Update();

        if (!isDead)
        {
            FlipController();
            UpdateSpriteColor();
        }

        AnimatorControllers();
    }

    public override void AttackOver()
    {
        if (!(stateMachine.CurrentState is PlayerAttackState))
            return;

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

    public void ResetAttackHits() => damagedEnemies.Clear();

    public override void AttackHit()
    {
        if (!(stateMachine.CurrentState is PlayerAttackState))
            return;

        foreach (Collider2D hit in AttackHits(attackOffset, attackRadius))
        {
            Enemy_Skeleton enemy = hit.GetComponentInParent<Enemy_Skeleton>();

            if (enemy == null || damagedEnemies.Contains(enemy))
                continue;

            damagedEnemies.Add(enemy);
            enemy.TakeDamage(attackDamage, transform.position.x);
        }
    }

    public void TakeDamage(int damage, float attackerX)
    {
        if (isDead || invincibleTimer > 0)
            return;

        health -= damage;

        if (health <= 0)
        {
            health = 0;
            isDead = true;
            invincibleTimer = 0;
            if (sr != null)
                sr.color = Color.white;
            stateMachine.ChangeState(new PlayerDeadState(this));
            return;
        }

        invincibleTimer = invincibleDuration;
        stateMachine.ChangeState(new PlayerHurtState(this, attackerX));
    }

    public void MoveOrIdle()
    {
        if (Mathf.Abs(XInput) > 0.01f)
            stateMachine.ChangeState(new PlayerMoveState(this));
        else
            stateMachine.ChangeState(new PlayerIdleState(this));
    }

    public bool TryDropThroughPlatform()
    {
        if (bodyCollider == null || dropThroughTimer > 0f)
            return false;

        RaycastHit2D hit = Physics2D.Raycast(groundCheck.position, Vector2.down, 0.5f, whatIsGround);
        if (hit.collider == null || hit.collider.GetComponent<PlatformEffector2D>() == null)
            return false;

        Physics2D.IgnoreCollision(bodyCollider, hit.collider, true);
        rb.velocity = new Vector2(rb.velocity.x, -4f);
        dropThroughTimer = 0.35f;
        StartCoroutine(EnablePlatformCollision(hit.collider));
        return true;
    }

    private IEnumerator EnablePlatformCollision(Collider2D platform)
    {
        float elapsed = 0f;
        while (elapsed < 0.8f && bodyCollider.bounds.max.y >= platform.bounds.min.y)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        Physics2D.IgnoreCollision(bodyCollider, platform, false);
    }

    public void ReloadScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void UpdateSpriteColor()
    {
        if (sr == null)
            return;

        if (invincibleTimer > 0)
            sr.color = Mathf.PingPong(Time.time * 20f, 1f) > 0.5f ? new Color(1f, 0.45f, 0.45f, 1f) : Color.white;
        else
            sr.color = Color.white;
    }

    private void AnimatorControllers()
    {
        bool isMoving = rb.velocity.x != 0;
        bool isDashing = stateMachine.CurrentState is PlayerDashState;
        bool isAttacking = stateMachine.CurrentState is PlayerAttackState;

        anim.SetFloat("yVelocity", rb.velocity.y);
        anim.SetBool("isMoving", isMoving);
        anim.SetBool("isGrounded", isDead || isGrounded);
        anim.SetBool("isDashing", isDashing);
        anim.SetBool("isAttacking", isAttacking);
        anim.SetInteger("comboCounter", comboCounter);
        anim.SetBool("isHurt", stateMachine.CurrentState is PlayerHurtState);
        anim.SetBool("isDead", isDead);
    }

    private void FlipController()
    {
        if (stateMachine.CurrentState is PlayerHurtState || stateMachine.CurrentState is PlayerAttackState)
            return;

        if (rb.velocity.x > 0 && !facingRight)
            Flip();
        else if (rb.velocity.x < 0 && facingRight)
            Flip();
    }
}
