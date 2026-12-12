using System;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Mirror;
using DG.Tweening;
using Modules;
using Modules.LogSystem;
using Modules.MessageSystem;
using Modules.Utility;
using Modules.FSM;
using Contra.Network;
using Contra.Bullets;
using WindowStrike.Gameplay;
using WindowStrike.RuntimeDesktop;
using static UnityEngine.Rendering.DebugUI;

namespace Contra
{
    public class Player : NetworkBehaviour, IDesktopPlayer
    {
        private int _mailboxId = -1;

        Vector3 IDesktopPlayer.Position => transform.position;
        private Vector3 RespawnPosition => GameManager.SpawnPosition(PID == 2 ? "P2SpawnPos" : "P1SpawnPos");
        Vector3 IDesktopPlayer.RespawnPosition => RespawnPosition;
        bool IDesktopPlayer.CanControl => isActiveAndEnabled && !IsDead && NPlayer != null && NPlayer.PlayerControl;

        //P1的颜色（蓝）
        private static readonly Color _P1Color = new Color(64f / 255, 64f / 255, 1);

        //P2的颜色（红）
        private static readonly Color _P2Color = new Color(181f / 255, 49f / 255, 32f / 255);

        public static Player P1 { get; set; }

        public static Player P2 { get; set; }

        public NetPlayer NPlayer => PID == 1 ? NetPlayer.P1 : NetPlayer.P2;

        /// <summary>
        /// 获取另一个玩家对象
        /// </summary>
        public Player Another => P1 == this ? P2 : P1;

        /// <summary>
        /// 在X轴上，两个玩家最多可以相距多远
        /// </summary>
        //public static float MaxDistance { get; set; }

        /// <summary>
        /// 玩家的ID 
        /// </summary>
        /// <remarks>
        /// 1代表该玩家是P1，2代表该玩家是P2
        /// </remarks>
        public int PID { get; private set; }

        /// <summary>
        /// 玩家的移动方向。NetPlayer通过该属性控制玩家的移动方向。
        /// </summary>
        public Vector2 MoveValue { get; set; }

        // Contra stores reserve lives here (the active life is not included).
        // WindowStrike initializes this value from the selected solo mode.
        private int _LifeCount = 0;
        /// <summary>
        /// 玩家还剩多少条命
        /// </summary>
        public int LifeCount
        {
            get => _LifeCount;
            set
            {
                _LifeCount = value;
                GameUI.Inst.SetLifeCount(PID, value);
            }
        }

        /// <summary>
        /// 玩家是否已经处于死亡状态
        /// </summary>
        public bool IsDead { get; private set; }

        /// <summary>
        /// 玩家是否可以重生（当玩家死亡时，不能立即重生或者借命）
        /// </summary>
        public bool CanRebirth { get; private set; }

        private bool _Flash;
        /// <summary>
        /// 玩家的Sprite是否是闪烁状态
        /// </summary>
        public bool Flash
        {
            get => _Flash;
            set
            {
                GetComponentInChildren<SpriteRenderer>().material.SetFloat("_Flash", value ? 1.0f : 0);
                _Flash = value;
            }
        }


        private bool _JumpTrigger;
        public bool JumpTrigger
        {
            get
            {
                bool temp = _JumpTrigger;
                _JumpTrigger = false;
                return temp;
            }
            set => _JumpTrigger = value;
        }


        private bool _FireTrigger;
        public bool FireTrigger
        {
            get
            {
                bool temp = _FireTrigger;
                _FireTrigger = false;
                return temp;
            }
            set => _FireTrigger = value;
        }


        public Gun Gun;

        public float Speed;

        public Vector2 FirePosHorizontal;

        public Vector2 FirePosHorizontalDown;

        public Vector2 FirePosVertical;

        public Vector2 FirePosSloping;

        public Vector2 FirePosSlopingDown;

        public bool IsOnGround { get; private set; }

        public bool IsInWater { get; private set; }

        public bool IsOnBank { get; private set; }

        //挂起一次跳跃标志
        //当JumpTrigger被检测到时，会重新设置角色的y轴速度
        //但是直到下一个物理帧，角色才会与地面脱离接触。所以直到下一个物理帧角色才真正处于跳跃状态。
        private bool _JumpingPending;

        // WindowStrike: buffer jump input and allow a short coyote window so
        // 60 Hz desktop input does not drop taps at landing/ledge boundaries.
        private JumpAssistState _jumpAssist;

        /// <summary>
        /// 这个标志表明角色是否处于跳跃状态
        /// </summary>
        public bool IsJumping { get; private set; }

        private bool _Invincible;
        /// <summary>
        /// 角色是否处于无敌状态
        /// </summary>
        public bool Invincible
        {
            get => _Invincible;
            set
            {
                _Invincible = value;
                Flash = value;
            }
        }

        private Animator _Anim;

        private NetworkAnimator _NetAnim;
        private bool _localDesktopAnimation;

        private Rigidbody2D _Rgdb;

        private BoxCollider2D _FootCollider;

        //正常站立时的碰撞体
        private CapsuleCollider2D _BodyCollider0;

        //跳跃时的碰撞体
        private CircleCollider2D _BodyCollider1;

        //卧倒时的碰撞体
        private CapsuleCollider2D _BodyCollider2;

        //潜入水中的碰撞体
        private CircleCollider2D _BodyCollider3;

        private FSM_Controller _FSMC;

        private Vector2 _VelocityVec;


        private void Awake()
        {
            _Anim = transform.Find("Sprite").GetComponent<Animator>();
            _NetAnim = _Anim.GetComponent<NetworkAnimator>();
            // A solo host shares the server's Animator. Echoing state changes back
            // through Mirror can replay two outdated poses on alternating frames.
            _localDesktopAnimation = GameManager.UsesDesktopRoundFlow
                && GameManager.Inst.IsHostMode && !GameManager.Inst.IsTwoPlayers;
            if (_localDesktopAnimation)
                _NetAnim.enabled = false;

            _Rgdb = GetComponent<Rigidbody2D>();
            _FootCollider = transform.Find("Foot").GetComponent<BoxCollider2D>();

            CircleCollider2D[] cldrs0 = GetComponents<CircleCollider2D>();
            _BodyCollider1 = cldrs0.First(x => x.offset.y < 2f);
            _BodyCollider3 = cldrs0.First(x => x != _BodyCollider1);

            CapsuleCollider2D[] cldrs1 = GetComponents<CapsuleCollider2D>();
            _BodyCollider0 = cldrs1.First(x => x.direction == CapsuleDirection2D.Vertical);
            _BodyCollider2 = cldrs1.First(x => x.direction == CapsuleDirection2D.Horizontal);

            if (P1 == null)
            {
                P1 = this;
                PID = 1;
                _FootCollider.gameObject.layer = LayerMask.NameToLayer("Player0Foot");
            }
            else
            {
                P2 = this;
                PID = 2;
                _FootCollider.gameObject.layer = LayerMask.NameToLayer("Player1Foot");
            }

            _Rgdb.simulated = NetworkServer.active;
        }

        void Start()
        {
            _LifeCount = WindowStrikeRunSettings.CurrentRules.InitialReserveLives;

            if (P1 == this)
            {
                GetComponentInChildren<SpriteRenderer>().material.SetColor("_Color0", _P1Color);
                _mailboxId = MessageManager.Inst.Regist("P1");
            }
            else if (P2 == this)
            {
                GetComponentInChildren<SpriteRenderer>().material.SetColor("_Color0", _P2Color);
                _mailboxId = MessageManager.Inst.Regist("P2");
            }

            _FSMC = new FSM_Controller();
            FSM fsm = _FSMC.Root_FSM;
            fsm.AddState("Common",
                fixedupdate: (x) =>
                {
                    _VelocityVec = _Rgdb.velocity;

                    //计算速度
                    if (MoveValue.x > 0.1f)
                    {
                        transform.eulerAngles = Vector3.zero;
                        _VelocityVec.x = Speed;
                    }
                    else if (MoveValue.x < -0.1f)
                    {
                        transform.eulerAngles = Vector3.up * 180;
                        _VelocityVec.x = -Speed;
                    }
                    else
                        _VelocityVec.x = 0;

                    //跳跃检测：6 帧缓冲 + 5 帧土狼时间，避免 60 Hz 输入在
                    //落地/离地边界丢键。下蹲+跳跃仍然优先发送地图交互。
                    var jumpPressed = JumpTrigger;
                    if (jumpPressed
                        && MoveValue.y < -0.1f
                        && transform.position.y >= -11
                        && IsOnGround)
                    {
                        _jumpAssist.Reset();
                        GameMessage gm = new GameMessage { Type = 0, Msg0 = PID };
                        MessageManager.Inst.Send("Map", ref gm);
                    }
                    else if (_jumpAssist.Tick(
                        Time.fixedDeltaTime,
                        IsOnGround,
                        jumpPressed))
                    {
                        _VelocityVec.y = GlobalData.Inst.PlayerJumpSpeed;
                        _JumpingPending = true;
                        TriggerAnimation("Jump");
                    }

                    /*if (GameManager.Inst.IsTwoPlayers)
                    {
                        if ((transform.position - Another.transform.position).x > MaxDistance && _VelocityVec.x > 0)
                            _VelocityVec.x = 0;
                    }*/
                    _Rgdb.velocity = _VelocityVec;

                    Vector2 face_to;
                    //计算朝向
                    if (MoveValue.x != 0)
                        face_to = MoveValue;
                    else if (MoveValue.y > 0.5f)
                        face_to = Vector2.up;
                    else
                        face_to = transform.eulerAngles.y < 90 ? Vector2.right : Vector2.left;

                    //开火
                    if (FireTrigger)
                    {
                        //计算开火位置
                        Vector2 fire_pos;
                        if (!IsInWater)
                        {
                            if (MoveValue.y > 0.5f && MoveValue.x.FEqual(0))
                                fire_pos = FirePosVertical;
                            else if (MoveValue.y < -0.5f && MoveValue.x.FEqual(0))
                                fire_pos = FirePosHorizontalDown;
                            else if (MoveValue.y > 0.5f && MoveValue.x.Abs() > 0.5f)
                                fire_pos = FirePosSloping;
                            else if (MoveValue.y < -0.5f && MoveValue.x.Abs() > 0.5f)
                                fire_pos = FirePosSlopingDown;
                            else
                                fire_pos = FirePosHorizontal;
                        }
                        else
                        {
                            if (MoveValue.y > 0.5f && MoveValue.x.FEqual(0))
                                fire_pos = new Vector2(0.41f, 5.2f);
                            else if (MoveValue.y > 0.5f && MoveValue.x.Abs() > 0.5f)
                                fire_pos = new Vector2(1.35f, 3.73f);
                            else if (MoveValue.y.Abs() < 0.5f)
                                fire_pos = new Vector2(1.7f, 2.13f);
                            else
                                return;
                        }

                        fire_pos.x *= transform.eulerAngles.y < 90 ? 1 : -1;

                        if (Gun.Fire((Vector2)transform.position + fire_pos, face_to))
                            TriggerAnimation("Fire");
                    }
                });
            fsm.AddState("FallingInWater");
            fsm.AddState("Banking");

            fsm.SetBeginPath("Common",
                cond: (x) => GameManager.Inst.Started,
                transfer: (x) =>
                {
                    _Anim.SetBool("IsOnGround", false);
                    _Anim.SetBool("IsInWater", false);
                    if (GameManager.UsesDesktopRoundFlow)
                    {
                        // A new life starts in mid-air. Dead has an exit-time gate
                        // which can otherwise retain its last frame through the drop.
                        _Anim.ResetTrigger("Fire");
                        _Anim.ResetTrigger("Jump");
                        _Anim.Play("Base Layer.Jump", 0, 0f);
                    }
                    else
                        TriggerAnimation("Jump");
                    IsOnGround = false;
                    IsInWater = false;
                    IsOnBank = false;
                    Gun.GunType = Gun.Type.Normal;
                    _BodyCollider1.enabled = true;

                    if (NetworkServer.active)
                    {
                        NPlayer.SetInvincible(true);
                        DOVirtual.DelayedCall(3, () => NPlayer.SetInvincible(false), false).SetId(this);
                    }
                });
            fsm.AddTransferPath("Common", "FallingInWater",
                cond: (x) => IsOnBank && !IsOnGround && !IsInWater,
                transfer: (x) =>
                {
                    TriggerAnimation("FallingInWater");
                    _Rgdb.velocity = Vector2.zero;
                });
            fsm.AddTransferPath("FallingInWater", "Common",
                cond: (x) => IsInWater);

            fsm.AddTransferPath("Common", "Banking",
                cond: (x) => IsOnBank && IsInWater,
                transfer: (x) =>
                {
                    TriggerAnimation("OnBank");
                    _Rgdb.velocity = Vector2.zero;
                });
            fsm.AddTransferPath("Banking", "Common",
                cond: (x) => IsOnGround);

            //int id = PID == 1 ? MsgID.Player0 : MsgID.Player1;
            //Msg0==1，上岸
            MessageManager.Inst.CreateFilter(_mailboxId,
                (in GameMessage x) => x.Msg0.Int == 1,
                (in GameMessage x) =>
                {
                    if (!NetworkServer.active)
                        return;

                    IsOnBank = false;
                    if (transform.forward.z > 0f)
                        _Rgdb.position += new Vector2(1f, 2.4f);
                    else
                        _Rgdb.position += new Vector2(-1f, 2.4f);
                });

            //Msg0==2，跳水动画第2个关键帧
            MessageManager.Inst.CreateFilter(_mailboxId,
                (in GameMessage x) => x.Msg0.Int == 2,
                (in GameMessage x) =>
                {
                    if (!NetworkServer.active)
                        return;

                    _Rgdb.velocity = Vector2.zero;
                    _Rgdb.position += Vector2.down;
                });

            GameUI.Inst.SetLifeCount(PID, LifeCount);

            if (NetworkServer.active)
                _FSMC.Run();
        }

        private void LateUpdate()
        {
            // FixedUpdate stops while paused; key-up events are intentionally
            // ignored. Flush pending commands before physics can run again.
            if (DesktopRuntimeProfile.IsPaused)
                ClearPendingInput();
        }

        private void ClearPendingInput()
        {
            MoveValue = Vector2.zero;
            _JumpTrigger = false;
            _FireTrigger = false;
            _jumpAssist.CancelBufferedJump();
        }

        internal void FinishDesktopCombat()
        {
            // No further contacts or movement during the victory delay/result.
            ClearPendingInput();
            _FSMC.Stop();
            _Rgdb.simulated = false;
        }

        void FixedUpdate()
        {
            if (NetworkServer.active && _Rgdb.simulated && !IsDead)
            {
                IsOnGround = _FootCollider.IsTouchingLayers(1 << LayerMask.NameToLayer("Ground"));
                IsInWater = _FootCollider.IsTouchingLayers(1 << LayerMask.NameToLayer("WaterGround"));
                IsOnBank = _FootCollider.IsTouchingLayers(1 << LayerMask.NameToLayer("Bank"));

                if (_JumpingPending && !IsOnGround && !IsInWater && !IsOnBank)
                {
                    IsJumping = true;
                    _JumpingPending = false;
                }
                else if (IsOnGround || IsInWater || IsOnBank)
                {
                    if (IsOnGround && IsJumping)
                        NPlayer.PlaySound(SoundManager.SoundType.Other, "Foot", false);

                    IsJumping = false;
                }

                (_BodyCollider0.enabled, _BodyCollider1.enabled, _BodyCollider2.enabled, _BodyCollider3.enabled) = (IsOnGround, IsInWater, IsJumping) switch
                {
                    //在地面上时
                    (true, _, _) => (MoveValue.y > -0.5f, false, MoveValue.y <= -0.5f, false),
                    //自由落体时
                    (false, false, false) => (true, false, false, false),
                    //在水中时
                    (_, true, _) => (false, false, false, MoveValue.y > -0.5f),
                    _ => (false, IsJumping, false, false)
                };

                //下落死亡
                if (_FootCollider.transform.position.y < -15)
                    _Dead();

                _Anim.SetFloat("View", MoveValue.y);
                _Anim.SetFloat("Speed", Mathf.Abs(_VelocityVec.x / Speed));
                _Anim.SetBool("IsOnGround", IsOnGround);
                _Anim.SetBool("IsInWater", IsInWater);
            }
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (IsDead || !_Rgdb.simulated)
                return;
            if (collision.gameObject.layer == LayerMask.NameToLayer("Ammo"))
            {
                Gun.GunType = Enum.Parse<Gun.Type>(collision.gameObject.name);
                NetPlayer.P1.PlaySound(SoundManager.SoundType.Other, "Effect2", false);
                Destroy(collision.gameObject);
            }
            else if (collision.gameObject.layer == LayerMask.NameToLayer("EnemyBullet") ||
                    (collision.gameObject.layer == LayerMask.NameToLayer("Enemy") && collision.gameObject.CompareTag("AggressiveEnemy")))
            {
                if (Invincible)
                    return;
                _Dead();
            }
        }

        public static Player ClosestAliveOne(Vector3 pos)
        {
            if (GameManager.Inst.IsTwoPlayers)
            {
                float dist0 = (P1.transform.position - pos).x.Abs();
                if ((P2.transform.position - pos).x.Abs() >= dist0)
                    return P1.IsDead ? P2 : P1;
                else
                    return P2.IsDead ? P1 : P2;
            }
            else
                return P1;
        }

        [Server]
        private void _Rebirth()
        {
            // Automatic respawn and Retry must both be below the boss timer's
            // halfway threshold. Only Retry replenishes the reserve lives.
            Vector2 spawn = GameManager.UsesDesktopRoundFlow
                ? (Vector2)RespawnPosition
                : FindRebirthDrop();

            SetLifeActive(true);
            _Rgdb.position = spawn;
            transform.position = spawn;
            _VelocityVec = Vector2.zero;
            _Rgdb.velocity = Vector2.zero;
            _Anim.SetBool("Dead", false);
            ClearPendingInput();
            _JumpingPending = false;
            IsJumping = false;
            _jumpAssist.Reset();
            Physics2D.SyncTransforms();
            _FSMC.Run();
            // Respawn may be called after this frame's Animator evaluation.
            // Sample the restored pose before rendering the first new frame.
            if (GameManager.UsesDesktopRoundFlow && _Anim.isActiveAndEnabled)
                _Anim.Update(0f);
            IsDead = false;
        }

        private void SetLifeActive(bool active)
        {
            // On a solo host an RPC is delivered next frame. A queued death
            // callback must not disable the animator after a same-frame Retry.
            if (GameManager.UsesDesktopRoundFlow)
                gameObject.SetActive(active);
            else
                NPlayer.SetPlayerActive(active);
        }

        private Vector2 FindRebirthDrop()
        {
            // Find a safe spawn column. WindowStrike's screen-bottom floor and
            // window platforms are static colliders, so a valid hit does not
            // necessarily have a Rigidbody2D. Checking RaycastHit2D.rigidbody
            // here used to keep the main thread in an infinite loop on Retry.
            var leftWall = GameObject.Find("LeftWall");
            var firstSearchX = leftWall != null
                ? leftWall.transform.position.x + 2
                : transform.position.x;
            var spawnX = firstSearchX;
            var foundGround = false;

            const int maximumSearchColumns = 128;
            for (var column = 0; column < maximumSearchColumns; column++)
            {
                var candidateX = firstSearchX + column;
                var groundHit = Physics2D.Raycast(
                    new Vector2(candidateX, 20),
                    Vector2.down,
                    100,
                    LayerMask.GetMask("Ground"));
                if (groundHit.collider == null)
                    continue;

                spawnX = groundHit.point.x;
                foundGround = true;
                break;
            }

            if (!foundGround)
                Debug.LogWarning("No Ground collider found for respawn; using the current X position.");

            return new Vector2(spawnX, 20f);
        }

        /// <summary>
        /// Restarts a WindowStrike attempt with the selected mode's complete
        /// life pool after the desktop death dialog chooses Retry.
        /// </summary>
        [Server]
        public void RestartWindowStrikeAttempt()
        {
            if (!IsDead)
                return;

            // Cancel the pending three-second death callback before it gets a
            // chance to deactivate the freshly revived player.
            DOTween.Kill(this);
            GameManager.Inst.ResetWindowStrikeBattlefieldView();

            // Snapshot first: destroying a Mirror object mutates spawned.
            var ammoLayer = LayerMask.NameToLayer("Ammo");
            foreach (var item in NetworkServer.spawned.Values.ToArray())
            {
                if (item == null || item.sceneId != 0 || item.gameObject.scene != gameObject.scene)
                    continue;
                if (item.gameObject.layer == ammoLayer || item.TryGetComponent<Bullet>(out _))
                    NetworkServer.Destroy(item.gameObject);
            }

            LifeCount = WindowStrikeRunSettings.CurrentRules.InitialReserveLives;
            _Rebirth();

            if (NPlayer != null)
                NPlayer.PlayerControl = true;
            CanRebirth = true;
            Debug.Log($"WindowStrike player respawned at {transform.position}.");
        }

        [ClientRpc]
        public void BorrowLife()
        {
            //只有没有生命的时候才可以借命
            if (NetworkServer.active && LifeCount < 0)
                _Rebirth();
            LifeCount++;
            GameUI.Inst.SetLifeCount(Another.PID, --Another.LifeCount);
            GameUI.Inst.SetLifeCount(PID, LifeCount);
        }

        [Server]
        private void _Dead()
        {
            if (IsDead)
                return;

            _Anim.SetBool("Dead", true);
            _Rgdb.velocity = new Vector2(-3, 25);
            _BodyCollider0.enabled = false;
            _BodyCollider1.enabled = false;
            _BodyCollider2.enabled = false;
            _BodyCollider3.enabled = false;
            IsDead = true;
            CanRebirth = false;
            ClearPendingInput();
            _FSMC.Stop();
            _LostLife();
            NetPlayer.P1.PlaySound(SoundManager.SoundType.Other, "Dead", false);

            // Follow the gameplay clock so a desktop pause also suspends respawn.
            DOVirtual.DelayedCall(3, () =>
            {
                if (!IsDead)
                    return;

                if (LifeCount >= 0)
                    _Rebirth();
                else
                {
                    SetLifeActive(false);
                }
                CanRebirth = true;
            }, false).SetId(this);
        }

        private void TriggerAnimation(string name)
        {
            if (_localDesktopAnimation)
                _Anim.SetTrigger(name);
            else if (name == "Fire")
                _NetAnim.SetTrigger(name);
            else
                _AnimTrigger(name);
        }

        [ClientRpc]
        private void _AnimTrigger(string name)
        {
            _Anim.SetTrigger(name);
        }

        [ClientRpc]
        private void _LostLife()
        {
            LifeCount = WindowStrikeRunSettings.CurrentRules.ApplyLifeLoss(LifeCount);
        }

        [Server]
        public void GotoExitPos(Vector3 pos)
        {
            StartCoroutine(_GotoExitPos_Coroutine(pos));
        }

        private IEnumerator _GotoExitPos_Coroutine(Vector3 pos)
        {
            MoveValue = Vector2.right;
            while (transform.position.x < pos.x)
            {
                if (IsOnGround)
                {
                    RaycastHit2D rh2d = Physics2D.Raycast((Vector2)transform.position + new Vector2(1, 0.5f), Vector2.down, 1, LayerMask.GetMask("Ground"));
                    if (rh2d.collider == null)
                        JumpTrigger = true;
                }
                yield return null;
            }

            while (!IsOnGround)
                yield return null;
            JumpTrigger = true;

            yield return new WaitForSeconds(4);
            NetPlayer.P1.GameEnd(true);

            _Rgdb.simulated = false;
        }

        private void OnDestroy()
        {
            DOTween.Kill(this);
            if (_FSMC != null && FSMManager.Inst != null)
                FSMManager.Inst.UnRegistFSMC(_FSMC);
            if (_mailboxId >= 0 && MessageManager.Inst != null)
                MessageManager.Inst.UnRegist(_mailboxId);

            if (ReferenceEquals(P1, this))
                P1 = null;
            if (ReferenceEquals(P2, this))
                P2 = null;
        }
    }
}
