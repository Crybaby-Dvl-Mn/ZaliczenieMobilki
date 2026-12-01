using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Animator), typeof(Health))]
public class FighterController : MonoBehaviour
{
    [Header("Przeciwnik (wymagane)")]
    public FighterController opponent;

    [Header("Ruch")]
    public float moveSpeed = 5f;
    public float crouchSpeedMultiplier = 0.4f;

    [Header("Skok")]
    public float jumpForce = 12f;
    [Tooltip("Pusty obiekt pod stopami postaci - sluzy do wykrywania ziemi.")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.15f;
    public LayerMask groundLayer;

    [Header("Kucanie i collider")]
    public float standColliderHeight = 1.6f;
    public float crouchColliderHeight = 1.0f;
    public float standColliderOffsetY = 0f;
    public float crouchColliderOffsetY = -0.3f;

    [Header("Sterowanie (przypisz w edytorze - inne dla kazdego gracza)")]
    public KeyCode leftKey = KeyCode.A;
    public KeyCode rightKey = KeyCode.D;
    public KeyCode crouchKey = KeyCode.S;
    public KeyCode jumpKey = KeyCode.W;
    public KeyCode highAttackKey = KeyCode.J;
    public KeyCode lowAttackKey = KeyCode.K;
    public KeyCode specialAttackKey = KeyCode.L;

    [Header("Alternatywne klawisze (np. strzalki i numpad dla P2)")]
    public KeyCode altLeftKey = KeyCode.None;
    public KeyCode altRightKey = KeyCode.None;
    public KeyCode altCrouchKey = KeyCode.None;
    public KeyCode altJumpKey = KeyCode.None;
    public KeyCode altHighAttackKey = KeyCode.None;
    public KeyCode altLowAttackKey = KeyCode.None;
    public KeyCode altSpecialAttackKey = KeyCode.None;

    [Header("Ataki (3-button system: Lekki, Mocny, Specjalny)")]
    public AttackData highAttack; // Lekki (Light)
    public AttackData lowAttack;  // Mocny (Heavy)
    public AttackData specialAttack; // Specjalny (Archetype Special)

    [Header("Super Smash Bros - Feel Ruchu i Skoku")]
    [Tooltip("Przyspieszenie na ziemi - brak slizgania.")]
    public float groundAcceleration = 65f;
    [Tooltip("Hamowanie po puszczeniu klawisza (trakcja).")]
    public float groundDeceleration = 55f;
    [Tooltip("Sterowanie w powietrzu (Air Drift).")]
    public float airAcceleration = 40f;
    [Tooltip("Hamowanie w powietrzu.")]
    public float airDeceleration = 20f;
    [Tooltip("Mnoznik grawitacji podczas opadania (Smash fall gravity - likwiduje powolne unoszenie sie).")]
    public float fallGravityMultiplier = 2.0f;
    [Tooltip("Maksymalna predkosc szybkiego opadania (Fast Fall).")]
    public float fastFallSpeed = 16f;
    [Tooltip("Okienko Coyote Time (skok po zejsciu z krawedzi).")]
    public float coyoteTime = 0.12f;
    [Tooltip("Buforowanie skoku (wcisniecie skoku tuz przed ladowaniem).")]
    public float jumpBufferTime = 0.12f;
    [Tooltip("Liczba dozwolonych skokow w powietrzu (Double Jump).")]
    public int maxAirJumps = 1;

    private float _coyoteTimer;
    private float _jumpBufferTimer;
    private int _airJumpsRemaining;
    private float _baseGravityScale = 3.5f;
    private bool _isFastFalling = false;

    [Header("Referencje")]
    public Transform attackOrigin;

    [Header("Battle Integration")]
    [Tooltip("Wylaczane przez BattleManager po zakonczeniu walki.")]
    public bool inputEnabled = true;
    [Tooltip("Tag triggera pod arena - wypadniecie = KO.")]
    public string deathZoneTag = "DeathZone";

    // --- stan ---
    public bool IsCrouching { get; private set; }
    public bool IsBlockingHigh { get; private set; }
    public bool IsBlockingLow { get; private set; }
    public bool IsFacingRight { get; private set; } = true;
    public bool IsInHitstun => _hitstunTimer > 0f;
    public bool IsAttacking => _isAttacking;
    public bool IsGrounded { get; private set; }

    // --- komponenty ---
    private Rigidbody2D _rb;
    private Animator _anim;
    private Health _health;
    private CapsuleCollider2D _capsule;

    // --- timery ---
    private float _hitstunTimer;
    private float _attackCooldownTimer;
    private bool _isAttacking;
    private float _moveInput = 0f;

    public Health Health => _health;
    public Transform AttackOrigin => attackOrigin != null ? attackOrigin : transform;

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _anim = GetComponent<Animator>();
        _health = GetComponent<Health>();
        _capsule = GetComponent<CapsuleCollider2D>();

        if (_rb != null)
        {
            _baseGravityScale = _rb.gravityScale > 0.01f ? _rb.gravityScale : 3.5f;
            _rb.gravityScale = _baseGravityScale;
        }
    }

    void Start()
    {
        EnsureOpponent();

        // Domyslne klawisze alternatywne dla P2 (strzalki + klawiatura numeryczna / U, I, O)
        if ((name.Contains("P2") || name.Contains("Player2") || name.Contains("player2")) && altLeftKey == KeyCode.None)
        {
            altLeftKey = KeyCode.LeftArrow;
            altRightKey = KeyCode.RightArrow;
            altCrouchKey = KeyCode.DownArrow;
            altJumpKey = KeyCode.UpArrow;
            altHighAttackKey = KeyCode.Keypad1;
            altLowAttackKey = KeyCode.Keypad2;
            altSpecialAttackKey = KeyCode.Keypad3;
        }

        if (groundCheck == null)
            Debug.LogWarning($"[{name}] Brak groundCheck - skok i wykrywanie ziemi nie beda dzialac.", this);
    }

    bool IsKeyPressed(KeyCode primary, KeyCode alt)
    {
        bool p = primary != KeyCode.None && Input.GetKey(primary);
        bool a = alt != KeyCode.None && Input.GetKey(alt);
        if (!p && !a && (name.Contains("P2") || name.Contains("Player2") || name.Contains("player2")))
        {
            if (alt == KeyCode.Keypad1 && Input.GetKey(KeyCode.U)) return true;
            if (alt == KeyCode.Keypad2 && Input.GetKey(KeyCode.I)) return true;
            if (alt == KeyCode.Keypad3 && Input.GetKey(KeyCode.O)) return true;
        }
        return p || a;
    }

    bool IsKeyDown(KeyCode primary, KeyCode alt)
    {
        bool p = primary != KeyCode.None && Input.GetKeyDown(primary);
        bool a = alt != KeyCode.None && Input.GetKeyDown(alt);
        if (!p && !a && (name.Contains("P2") || name.Contains("Player2") || name.Contains("player2")))
        {
            if (alt == KeyCode.Keypad1 && Input.GetKeyDown(KeyCode.U)) return true;
            if (alt == KeyCode.Keypad2 && Input.GetKeyDown(KeyCode.I)) return true;
            if (alt == KeyCode.Keypad3 && Input.GetKeyDown(KeyCode.O)) return true;
        }
        return p || a;
    }

    void EnsureOpponent()
    {
        if (opponent == null)
        {
            var all = FindObjectsByType<FighterController>(FindObjectsSortMode.None);
            foreach (var f in all)
            {
                if (f != this)
                {
                    opponent = f;
                    break;
                }
            }
        }
    }

    void Update()
    {
        if (_hitstunTimer > 0f) _hitstunTimer -= Time.deltaTime;
        if (_attackCooldownTimer > 0f) _attackCooldownTimer -= Time.deltaTime;

        UpdateGrounded();

        // Smash Bros - Coyote Time & Reset liczby skokow
        if (IsGrounded)
        {
            _coyoteTimer = coyoteTime;
            _airJumpsRemaining = maxAirJumps;
            _isFastFalling = false;
        }
        else
        {
            _coyoteTimer -= Time.deltaTime;
        }

        // Smash Bros - Buforowanie wcisniecia skoku
        if (IsKeyDown(jumpKey, altJumpKey))
        {
            _jumpBufferTimer = jumpBufferTime;
        }
        else if (_jumpBufferTimer > 0f)
        {
            _jumpBufferTimer -= Time.deltaTime;
        }

        // Smash Bros - Variable Jump (Short Hop): puszczenie skoku scina predkosc wznoszenia o polowe
        if (_rb != null && _rb.linearVelocity.y > 0f)
        {
            if (!IsKeyPressed(jumpKey, altJumpKey))
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.y * 0.5f);
            }
        }

        // Smash Bros - Fast Fall: wcisniecie w dol podczas spadania natychmiast przyspiesza ladowanie
        if (!IsGrounded && _rb != null && _rb.linearVelocity.y < -0.5f)
        {
            if (IsKeyPressed(crouchKey, altCrouchKey))
            {
                _isFastFalling = true;
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, -fastFallSpeed);
            }
        }

        // Ciagle upewniamy sie ze gracze sie obracaja do siebie (nawet jesli input wylaczony)
        UpdateFacing();

        if (!inputEnabled) return;
        if (_health != null && _health.IsDead) return;

        HandleCrouch();
        HandleBlock();
        HandleJump();
        HandleAttacks();
    }

    void FixedUpdate()
    {
        if (_rb == null) return;

        // Smash Bros - Fall Gravity Multiplier (ciezkie, dynamiczne opadanie)
        if (_isFastFalling)
        {
            _rb.gravityScale = _baseGravityScale * 2.5f;
        }
        else if (_rb.linearVelocity.y < 0f && !IsGrounded)
        {
            _rb.gravityScale = _baseGravityScale * fallGravityMultiplier;
        }
        else
        {
            _rb.gravityScale = _baseGravityScale;
        }

        if (!inputEnabled || (_health != null && _health.IsDead)) return;

        // Smash Bros - Responsywne przyspieszenie i trakcja pozioma (brak slizgania sie)
        ApplySmashTractionMovement();
    }

    void ApplySmashTractionMovement()
    {
        if (IsInHitstun || _isAttacking)
        {
            if (HasAnim()) _anim.SetBool("isWalking", false);
            return;
        }

        float h = _moveInput;
        if (IsKeyPressed(leftKey, altLeftKey)) h -= 1f;
        if (IsKeyPressed(rightKey, altRightKey)) h += 1f;
        h = Mathf.Clamp(h, -1f, 1f);

        float targetSpeed = h * (IsCrouching ? moveSpeed * crouchSpeedMultiplier : moveSpeed);
        float accelRate = IsGrounded
            ? (Mathf.Abs(targetSpeed) > 0.01f ? groundAcceleration : groundDeceleration)
            : (Mathf.Abs(targetSpeed) > 0.01f ? airAcceleration : airDeceleration);

        float newVx = Mathf.MoveTowards(_rb.linearVelocity.x, targetSpeed, accelRate * Time.fixedDeltaTime);
        _rb.linearVelocity = new Vector2(newVx, _rb.linearVelocity.y);

        if (HasAnim()) _anim.SetBool("isWalking", Mathf.Abs(newVx) > 0.1f && IsGrounded);
    }

    // ---------- GROUND CHECK ----------
    void UpdateGrounded()
    {
        if (groundCheck == null) { IsGrounded = false; return; }
        IsGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
    }

    // ---------- AUTO-FACING (OBRACANIE W STRONE DRUGIEGO GRACZA) ----------
    void UpdateFacing()
    {
        if (opponent == null)
        {
            EnsureOpponent();
            if (opponent == null) return;
        }

        if (_isAttacking) return;
        if (IsInHitstun) return;
        if (opponent.Health != null && opponent.Health.IsDead) return;

        // Okreslamy kierunek patrzenia na podstawie pozycji X przeciwnika
        bool shouldFaceRight = opponent.transform.position.x >= transform.position.x;
        if (shouldFaceRight != IsFacingRight)
        {
            IsFacingRight = shouldFaceRight;
            var scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (IsFacingRight ? 1f : -1f);
            transform.localScale = scale;
        }
    }

    bool HasAnim()
    {
        return _anim != null && _anim.runtimeAnimatorController != null;
    }

    // ---------- KUCANIE ----------
    void HandleCrouch()
    {
        if (IsInHitstun) return;
        if (!IsGrounded) { SetCrouch(false); return; }
        bool wantCrouch = IsKeyPressed(crouchKey, altCrouchKey);
        if (_isAttacking) wantCrouch = IsCrouching;
        SetCrouch(wantCrouch);
    }

    void SetCrouch(bool value)
    {
        if (value == IsCrouching) return;
        IsCrouching = value;
        ApplyCrouchCollider();
        if (HasAnim()) _anim.SetBool("isCrouching", IsCrouching);
    }

    void ApplyCrouchCollider()
    {
        if (_capsule == null) return;
        var size = _capsule.size;
        size.y = IsCrouching ? crouchColliderHeight : standColliderHeight;
        _capsule.size = size;
        var off = _capsule.offset;
        off.y = IsCrouching ? crouchColliderOffsetY : standColliderOffsetY;
        _capsule.offset = off;
    }

    // ---------- BLOK ----------
    void HandleBlock()
    {
        bool canBlock = IsGrounded && opponent != null && opponent.Health != null && !opponent.Health.IsDead && !_isAttacking && !IsInHitstun;
        bool holdingBack = false;
        if (canBlock)
        {
            KeyCode backKey = IsFacingRight ? leftKey : rightKey;
            KeyCode altBack = IsFacingRight ? altLeftKey : altRightKey;
            holdingBack = IsKeyPressed(backKey, altBack);
        }
        IsBlockingHigh = canBlock && holdingBack && !IsCrouching;
        IsBlockingLow = canBlock && holdingBack && IsCrouching;
        if (HasAnim())
        {
            _anim.SetBool("isBlockingHigh", IsBlockingHigh);
            _anim.SetBool("isBlockingLow", IsBlockingLow);
        }
    }

    // ---------- RUCH ----------
    void HandleMovement()
    {
        if (IsInHitstun || _isAttacking)
        {
            if (HasAnim()) _anim.SetBool("isWalking", false);
            return;
        }

        float h = _moveInput;
        if (IsKeyPressed(leftKey, altLeftKey)) h -= 1f;
        if (IsKeyPressed(rightKey, altRightKey)) h += 1f;

        h = Mathf.Clamp(h, -1f, 1f);

        float speed = IsCrouching ? moveSpeed * crouchSpeedMultiplier : moveSpeed;
        _rb.linearVelocity = new Vector2(h * speed, _rb.linearVelocity.y);
        if (HasAnim()) _anim.SetBool("isWalking", Mathf.Abs(h) > 0.01f);
    }

    // ---------- SKOK (Super Smash Bros mechanics: Coyote Time, Jump Buffer, Double Jump, Variable Height) ----------
    void HandleJump()
    {
        if (_isAttacking || IsInHitstun) return;
        if (IsCrouching) return;

        // Czy gracz ma zbuforowany skok i moze skoczyc z ziemi / coyote time?
        if (_jumpBufferTimer > 0f)
        {
            if (IsGrounded || _coyoteTimer > 0f)
            {
                ExecuteJump();
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                return;
            }
            else if (_airJumpsRemaining > 0)
            {
                // Double Jump w powietrzu
                ExecuteAirJump();
                _jumpBufferTimer = 0f;
                _airJumpsRemaining--;
                return;
            }
        }
    }

    private void ExecuteJump()
    {
        if (_rb != null)
        {
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
            if (HasAnim()) _anim.SetTrigger("Jump");
        }
    }

    private void ExecuteAirJump()
    {
        if (_rb != null)
        {
            // Reset pionowej predkosci dla responsywnego double jumpa
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce * 0.9f);
            if (HasAnim()) _anim.SetTrigger("Jump");

            // Efekt wizualny podwojnego skoku
            var vis = GetComponent<AttackVisualizer>();
            if (vis != null) vis.PlayDoubleJumpEffect();
        }
    }

    // ---------- ATAKI (3-Button: Lekki, Mocny, Specjalny) ----------
    void HandleAttacks()
    {
        if (IsInHitstun || _isAttacking || _attackCooldownTimer > 0f) return;
        if (IsBlockingHigh || IsBlockingLow) return;

        // 1. Atak Lekki (Light)
        if (IsKeyDown(highAttackKey, altHighAttackKey) && highAttack != null)
        {
            StartAttack(highAttack);
            return;
        }

        // 2. Atak Mocny (Heavy)
        if (IsKeyDown(lowAttackKey, altLowAttackKey) && lowAttack != null)
        {
            StartAttack(lowAttack);
            return;
        }

        // 3. Atak Specjalny (Archetype Special - unikalny dla figury)
        if (IsKeyDown(specialAttackKey, altSpecialAttackKey) && specialAttack != null)
        {
            StartAttack(specialAttack);
            return;
        }
    }

    public void TriggerVictory()
    {
        DisableInput();
        if (HasAnim()) _anim.SetTrigger("Victory");
        var vis = GetComponent<AttackVisualizer>();
        if (vis != null) vis.PlayVictoryEffect();
    }

    public void TriggerDefeat()
    {
        DisableInput();
        if (HasAnim()) _anim.SetTrigger("Defeat");
        var vis = GetComponent<AttackVisualizer>();
        if (vis != null) vis.PlayDefeatEffect();
    }

    public void ApplyArchetype(ChessPieceType pieceType)
    {
        FighterArchetype.ApplyArchetype(this, pieceType);
    }

    void StartAttack(AttackData data)
    {
        _isAttacking = true;
        var executor = GetComponent<AttackExecutor>();
        if (executor == null) executor = gameObject.AddComponent<AttackExecutor>();
        executor.Execute(this, data, () =>
        {
            _isAttacking = false;
            _attackCooldownTimer = data.recoveryTime;
        });
    }

    // ---------- OTRZYMYWANIE CIOSU ----------
    public void ReceiveHit(AttackData attack, Vector2 attackerPosition)
    {
        if (_health != null && _health.IsDead) return;
        bool blocked = false;
        if (IsBlockingLow) blocked = true;
        else if (IsBlockingHigh && attack.attackType == AttackType.High) blocked = true;
        if (blocked)
        {
            if (HasAnim()) _anim.SetTrigger("BlockHit");
            return;
        }

        if (_health != null) _health.TakeDamage(attack.GetDamage());
        _hitstunTimer = attack.GetHitstunDuration();
        Vector2 dir = ((Vector2)transform.position - attackerPosition).normalized;
        if (Mathf.Abs(dir.x) < 0.01f) dir.x = IsFacingRight ? -1f : 1f;
        if (_rb != null) _rb.linearVelocity = new Vector2(dir.x * attack.GetKnockbackForce(), _rb.linearVelocity.y);
        if (HasAnim()) _anim.SetTrigger("Hit");

        // Wizualizacja otrzymanego ciosu
        var vis = GetComponent<AttackVisualizer>();
        if (vis != null) vis.PlayReceiveHit();
    }

    // ---------- BATTLE INTEGRATION ----------
    public void ResetForBattle(Vector3 spawnPosition, int currentHp = -1, int maxHp = -1)
    {
        transform.position = spawnPosition;
        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            _rb.gravityScale = _baseGravityScale;
        }

        // Reset wszystkich timerow i stanow walki
        _hitstunTimer = 0f;
        _attackCooldownTimer = 0f;
        _isAttacking = false;
        _moveInput = 0f;

        // Reset stanow Smash Bros (coyote time, jump buffer, double jump, fast fall)
        _coyoteTimer = 0f;
        _jumpBufferTimer = 0f;
        _airJumpsRemaining = maxAirJumps;
        _isFastFalling = false;

        // Reset kucania i blokowania
        IsCrouching = false;
        IsBlockingHigh = false;
        IsBlockingLow = false;
        if (_capsule != null)
        {
            var size = _capsule.size;
            size.y = standColliderHeight;
            _capsule.size = size;
            var off = _capsule.offset;
            off.y = standColliderOffsetY;
            _capsule.offset = off;
        }

        // Reset animatora - wyczysc wszystkie triggery i stany z poprzedniej walki
        if (HasAnim())
        {
            _anim.ResetTrigger("Jump");
            _anim.ResetTrigger("Hit");
            _anim.ResetTrigger("BlockHit");
            _anim.ResetTrigger("Victory");
            _anim.ResetTrigger("Defeat");
            _anim.SetBool("isWalking", false);
            _anim.SetBool("isBlockingHigh", false);
            _anim.SetBool("isBlockingLow", false);
            _anim.SetBool("isCrouching", false);
            // Bezpieczny reset do stanu poczatkowego (bez hardcoded nazwy stanu)
            _anim.Rebind();
            _anim.Update(0f);
        }

        // Reset zdrowia
        if (_health != null)
        {
            if (maxHp > 0)
                _health.SetHealth(currentHp > 0 ? currentHp : maxHp, maxHp);
            else
                _health.ResetHealth();
        }

        // Zatrzymaj ewentualne trwajace coroutiny ataku
        var executor = GetComponent<AttackExecutor>();
        if (executor != null)
        {
            executor.StopAllCoroutines();
        }

        EnsureOpponent();
        UpdateFacing();
        inputEnabled = true;
    }

    public void DisableInput()
    {
        inputEnabled = false;
        _moveInput = 0f;
        if (_rb != null)
            _rb.linearVelocity = Vector2.zero;
    }

    /// <summary>
    /// Podmienia sprite postaci na arenie bijatyki (np. Wieza, Goniec z streetFight).
    /// Tworzy bezpieczne dziecko 'FighterSprite', aby uniknac konfliktu z MeshFilter/MeshRenderer na glownym obiekcie.
    /// </summary>
    public void SetFighterSprite(Sprite newSprite)
    {
        if (newSprite == null) return;

        Transform child = transform.Find("FighterSprite");
        GameObject spriteGO;
        if (child == null)
        {
            spriteGO = new GameObject("FighterSprite");
            spriteGO.transform.SetParent(transform, false);
            spriteGO.transform.localPosition = Vector3.zero;
            spriteGO.transform.localRotation = Quaternion.identity;
        }
        else
        {
            spriteGO = child.gameObject;
        }

        // Zwiekszenie skali sprite'a wojownika o 1.5x
        spriteGO.transform.localScale = Vector3.one * 1.5f;

        var sr = spriteGO.GetComponent<SpriteRenderer>();
        if (sr == null) sr = spriteGO.AddComponent<SpriteRenderer>();
        sr.sprite = newSprite;
        sr.sortingOrder = 10;
        sr.enabled = true;

        // Wylacz glowny MeshRenderer jesli istnieje na prefabie
        var mr = GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;
    }

    // ---------- KO (wyjscie poza arene) ----------
    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(deathZoneTag)) return;
        if (_health == null) return;
        _health.TakeDamage(_health.maxHealth);
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = IsGrounded ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }

    // ==================== MOBILE INPUT HELPERS ====================
    #region Mobile-input helpers
    public void MobilePressLeft(bool pressed)
    {
        if (pressed) _moveInput = -1f;
        else if (_moveInput < 0f) _moveInput = 0f;
    }

    public void MobilePressRight(bool pressed)
    {
        if (pressed) _moveInput = 1f;
        else if (_moveInput > 0f) _moveInput = 0f;
    }

    public void MobileJump()
    {
        if (IsGrounded && !IsCrouching && !_isAttacking && !IsInHitstun)
        {
            ExecuteJump();
        }
    }

    public void MobileHighAttack()
    {
        if (highAttack != null && inputEnabled && !IsInHitstun && !_isAttacking && _attackCooldownTimer <= 0f)
            StartAttack(highAttack);
    }

    public void MobileLowAttack()
    {
        if (lowAttack != null && inputEnabled && !IsInHitstun && !_isAttacking && _attackCooldownTimer <= 0f)
            StartAttack(lowAttack);
    }

    public void MobileSpecialAttack()
    {
        if (specialAttack != null && inputEnabled && !IsInHitstun && !_isAttacking && _attackCooldownTimer <= 0f)
            StartAttack(specialAttack);
    }
    #endregion
}
