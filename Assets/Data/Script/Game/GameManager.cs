using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using Mirror;
using Modules.FSM;
using Modules.MessageSystem;
using Modules.Utility.Singleton;
using Contra.CheatCode;
using Contra.Network;
using Contra.Bullets;
using WindowStrike.Gameplay;
using WindowStrike.RuntimeDesktop;

namespace Contra
{
    public class GameManager : MonoSingleton<GameManager>, IDesktopSession
    {
        private const string GameplaySceneName = "DesktopPrototype";
        private const float DesktopCameraHalfHeight = 13.5f;
        private Vector2Int _battlefieldSize;

        [SerializeField]
        private GlobalData _GD;

        /// <summary>
        /// 游戏主相机
        /// </summary>
        public Camera MainCamera { get; private set; }

        /// <summary>
        /// 游戏是否处于Host模式
        /// </summary>
        public bool IsHostMode { get; private set; }

        /// <summary>
        /// 游戏是否处于双人模式
        /// </summary>
        public bool IsTwoPlayers { get; private set; }

        /// <summary>
        /// 本地玩家个数
        /// </summary>
        public int LocalPlayerNum { get; private set; }

        /// <summary>
        /// 游戏是否已经开始
        /// </summary>
        public bool Started { get; set; }

        /// <summary>
        /// 游戏是否已经结束（指结算界面）
        /// </summary>
        public bool GameEnd { get; set; }

        internal static bool UsesDesktopRoundFlow => SceneManager.GetActiveScene().name == GameplaySceneName;

        IDesktopPlayer IDesktopSession.Player => Player.P1;

        private int _mailboxId = -1;
        private MyNetworkManager _networkManager;
        private FSM_Controller _FSMC;

        private bool _WindowStrikeReplayRequested;

        private Plane[] _FrustumPlanes = new Plane[6];

        /// <summary>
        /// Leaves the completed desktop run and asks the next Title scene to
        /// start a fresh local single-player host automatically.
        /// </summary>
        public void RequestWindowStrikeReplay()
        {
            if (_FSMC == null)
                return;

            _WindowStrikeReplayRequested = true;
            _FSMC.StateExit();
        }

        public bool ConsumeWindowStrikeReplayRequest()
        {
            bool requested = _WindowStrikeReplayRequested;
            _WindowStrikeReplayRequested = false;
            return requested;
        }

        public void StartWindowStrikeSinglePlayer()
        {
            if (_FSMC == null)
                return;

            IsHostMode = true;
            IsTwoPlayers = false;
            LocalPlayerNum = 1;
            _FSMC.StateTransfer("Game");
        }

        public void StartWindowStrikeSinglePlayer(WindowStrikeGameMode mode)
        {
            WindowStrikeRunSettings.SelectMode(mode);
            StartWindowStrikeSinglePlayer();
        }

        /// <summary>
        /// Restores the fixed desktop battlefield camera and its camera-child
        /// side walls. Retry must call this because a fresh attempt starts at
        /// the original spawn marker rather than inheriting any camera state
        /// accumulated before death.
        /// </summary>
        public void ResetWindowStrikeBattlefieldView()
        {
            if (MainCamera == null)
                MainCamera = Camera.main;
            if (MainCamera == null)
                return;

            MainCamera.orthographic = true;
            MainCamera.orthographicSize = DesktopCameraHalfHeight;
            MainCamera.rect = new Rect(0f, 0f, 1f, 1f);
            MainCamera.targetTexture = null;
            MainCamera.transform.position = new Vector3(0f, 0f, -10f);

            // Switching Spaces can finish after the player has spawned.
            // Keep the previous walls during the zero-sized transition.
            if (Screen.width <= 2 || Screen.height <= 2)
                return;
            _battlefieldSize = new Vector2Int(Screen.width, Screen.height);
            float camWidth = MainCamera.orthographicSize * 2
                * _battlefieldSize.x / _battlefieldSize.y;
            Transform leftWall = MainCamera.transform.Find("LeftWall");
            if (leftWall == null)
                leftWall = GameObject.Find("LeftWall")?.transform;
            if (leftWall != null)
            {
                Vector3 position = leftWall.localPosition;
                position.x = -camWidth / 2f;
                leftWall.localPosition = position;
            }

            Transform rightWall = MainCamera.transform.Find("RightWall");
            if (rightWall == null)
                rightWall = GameObject.Find("RightWall")?.transform;
            if (rightWall != null)
            {
                rightWall.gameObject.SetActive(true);
                Vector3 position = rightWall.localPosition;
                position.x = camWidth / 2f;
                rightWall.localPosition = position;
            }
        }

        public void _OnModuleReady()
        {
            //一开始进入游戏以后有一段音乐只会播放一次
            //然后会循环播放BGM
            IEnumerator __GameStartSoundPlay()
            {
                SoundManager.Inst.Play(SoundManager.SoundType.BGM, "GameStart", false);
                while (DesktopRuntimeProfile.IsPaused || SoundManager.Inst.IsSourcePlaying(SoundManager.SoundType.BGM))
                    yield return null;
                SoundManager.Inst.Play(SoundManager.SoundType.BGM, "BGM", true);
            }

            _FSMC = FSMManager.Inst.NewFSMC();
            FSM fsm = _FSMC.Root_FSM;

            //标题界面
            fsm.AddState("Title",
                enter: (x) =>
                {

                    Started = false;
                    GameEnd = false;
                },
                exit: (x) =>
                {
                    StopAllCoroutines();
                    if (IsHostMode)
                    {
                        MyNetworkManager.Inst.ExpClientNum = IsTwoPlayers ? 2 : 1;
                        MyNetworkManager.Inst.StartHost();
                        //在双人游戏中，阻塞状态转移，以等待房间就绪
                        if (IsTwoPlayers && LocalPlayerNum == 1)
                            _FSMC.Block();
                    }
                    else
                        MyNetworkManager.Inst.StartClient();
                });

            //游戏中
            fsm = fsm.AddState("Game").SetAsFSM("Game", false);
            //载入场景
            fsm.AddState("SceneLoad",
                enter: (x) =>
                {
                    Player.P1 = null;
                    Player.P2 = null;
                    if (NetworkServer.active)
                        MyNetworkManager.Inst.ServerChangeScene(GameplaySceneName);
                },
                update: (x) =>
                {
                    if (!NetworkServer.active)
                        return;

                    if (IsTwoPlayers)
                    {
                        if (NetPlayer.P1 != null && NetPlayer.P2 != null)
                        {
                            NetPlayer.P1.Started();
                            NetPlayer.P1.PlayerControl = true;
                            NetPlayer.P2.PlayerControl = true;
                            Started = true;
                        }
                    }
                    else
                    {
                        if (NetPlayer.P1 != null)
                        {
                            NetPlayer.P1.Started();
                            NetPlayer.P1.PlayerControl = true;
                            Started = true;
                        }
                    }
                });
            //进入游戏
            fsm.AddState("InGame",
                enter: (x) =>
                {
                    ResetWindowStrikeBattlefieldView();

                    //if (IsTwoPlayers)
                    //    Player.MaxDistance = cam_width - 2;

                    StartCoroutine(__GameStartSoundPlay());
                },
                exit: (x) =>
                {
                    if (NetworkServer.active)
                        MyNetworkManager.Inst.StopHost();
                    else
                        MyNetworkManager.Inst.StopClient();
                    SceneManager.LoadScene("Title");
                });
            fsm.SetBeginPath("SceneLoad", FSM.ALWAYS);
            fsm.AddTransferPath("SceneLoad", "InGame", (x) => Started);
            fsm.SetExitPath("InGame", FSM.MANUAL);

            fsm = fsm.Parent_State.Attached_FSM;
            fsm.SetBeginPath("Title", FSM.ALWAYS);
            //fsm.AddTransferPath("Title", "Title", FSM.MANUAL);
            fsm.AddTransferPath("Title", "Game", FSM.MANUAL);
            fsm.AddTransferPath("Game", "Title", FSM.ALWAYS);
        }

        protected override void OnAwake()
        {
            DontDestroyOnLoad(gameObject);
            DesktopGameplaySession.Bind(this);
        }

        private void OnDestroy()
        {
            DesktopGameplaySession.Unbind(this);
            if (_networkManager != null)
                _networkManager.OnServerPlayerAdded -= OnServerPlayerAdded;
            if (_mailboxId >= 0 && MessageManager.Inst != null)
                MessageManager.Inst.UnRegist(_mailboxId);
            if (_FSMC != null && FSMManager.Inst != null)
                FSMManager.Inst.UnRegistFSMC(_FSMC);
        }

        private void OnServerPlayerAdded(NetPlayer _, NetworkConnectionToClient connection)
        {
            var prefab = _networkManager.spawnPrefabs.Find(candidate => candidate.name == "Player");
            var marker = connection == NetworkServer.localConnection ? "P1SpawnPos" : "P2SpawnPos";
            NetworkServer.Spawn(Instantiate(prefab, SpawnPosition(marker), Quaternion.identity));

            if (IsTwoPlayers && LocalPlayerNum == 2)
            {
                var second = Instantiate(_networkManager.playerPrefab).GetComponent<NetPlayer>();
                NetworkServer.Spawn(second.gameObject, NetworkServer.localConnection);
                second.SetPID(2);
                NetworkServer.Spawn(Instantiate(prefab, SpawnPosition("P2SpawnPos"), Quaternion.identity));
            }
        }

        internal static Vector3 SpawnPosition(string markerName)
        {
            var spawn = GameObject.Find(markerName).transform.position;
            if (UsesDesktopRoundFlow)
            {
                // The authored -18 marker can be in or beyond the wall at 4:3.
                var halfWidth = DesktopCameraHalfHeight * Screen.width / Mathf.Max(1f, Screen.height);
                var limit = Mathf.Max(0f, halfWidth - 2f);
                spawn.x = Mathf.Clamp(spawn.x, -limit, limit);
            }
            return spawn;
        }

        private void Start()
        {
            GlobalData.Inst = _GD;

            Bullet.LoadBulletData();
            Ammo.LoadPrefabs();
            FlyAmmoBoxSpawner.LoadPrefab();
            SoundManager.Inst.LoadSounds();

            //注册一个名为GameManager的邮箱
            _mailboxId = MessageManager.Inst.Regist("GameManager");

            //当玩家模式选择完毕时，可以开启Host/Client
            MessageManager.Inst.CreateFilter(_mailboxId,
                (in GameMessage gm) => gm.Type == 0,
                (in GameMessage gm) =>
                {
                    IsHostMode = gm.Msg0.Bool;
                    IsTwoPlayers = gm.Msg1.Bool;
                    LocalPlayerNum = gm.Msg2.Int;
                    if (!IsHostMode)
                    {
                        MyNetworkManager.Inst.networkAddress = gm.Msg3.String;
                        (MyNetworkManager.Inst.transport as kcp2k.KcpTransport).Port = (ushort)gm.Msg4;
                        //Debug.Log(gm.Msg3.String);
                    }
                    //MyNetworkManager.Inst.transport.
                    _FSMC.StateTransfer("Game");
                });
            //当房间就绪时，Host开始游戏
            MessageManager.Inst.CreateFilter(_mailboxId,
                 (in GameMessage gm) => gm.Type == 1,
                 (in GameMessage gm) => _FSMC.CancelBlock());
            //Boss被击败
            MessageManager.Inst.CreateFilter(_mailboxId,
                (in GameMessage gm) => gm.Type == 2,
                (in GameMessage gm) =>
                {
                    if (NetworkServer.active)
                    {
                        if (UsesDesktopRoundFlow && (Player.P1 == null || Player.P1.IsDead
                            || NetPlayer.P1 == null || !NetPlayer.P1.PlayerControl))
                            return;

                        NetPlayer.P1.PlayerControl = false;
                        if (UsesDesktopRoundFlow)
                        {
                            Player.P1.FinishDesktopCombat();
                            StartCoroutine(WindowStrikeSuccess(NetPlayer.P1));
                        }
                        else
                        {
                            Vector3 ep = GameObject.Find("ExitPos").transform.position;
                            Player.P1.GotoExitPos(ep);
                            if (IsTwoPlayers)
                            {
                                NetPlayer.P2.PlayerControl = false;
                                Player.P2.GotoExitPos(ep);
                            }
                        }
                        NetPlayer.P1.PlaySound(SoundManager.SoundType.BGM, "Success", false);
                    }

                    if (!UsesDesktopRoundFlow)
                        GameObject.Find("RightWall").SetActive(false);
                });
            //游戏结束，回到Title
            MessageManager.Inst.CreateFilter(_mailboxId,
                (in GameMessage gm) => gm.Type == 3,
                (in GameMessage gm) => _FSMC.StateExit());

            //当Netplayer被添加时（进入game scene以后），此时，Host为它们在对应位置生成Player
            _networkManager = MyNetworkManager.Inst;
            _networkManager.OnServerPlayerAdded += OnServerPlayerAdded;

            //初始化作弊码
            CheatCodeManager.AddCheatCode("30Lives",
                new CheatCodeKey[]
                {
                    CheatCodeKey.Up,CheatCodeKey.Up,
                    CheatCodeKey.Down,CheatCodeKey.Down,
                    CheatCodeKey.Left,CheatCodeKey.Right,
                    CheatCodeKey.Left,CheatCodeKey.Right,
                    CheatCodeKey.B,CheatCodeKey.A
                },
                (ch) =>
                {
                    if (NetworkClient.active)
                    {
                        ch.NPlayer.SetLifeCount(30);
                        ch.NPlayer.GameUIInfo($"Player{ch.PID}: 30Lives");
                    }
                });
            CheatCodeManager.AddCheatCode("Invincible",
                new CheatCodeKey[]
                {
                    CheatCodeKey.Up,CheatCodeKey.Up,
                    CheatCodeKey.Down,CheatCodeKey.Down,
                    CheatCodeKey.Left,CheatCodeKey.Right,
                    CheatCodeKey.Left,CheatCodeKey.Right,
                    CheatCodeKey.A,CheatCodeKey.A,CheatCodeKey.A
                },
                (ch) =>
                {
                    if (NetworkClient.active)
                    {
                        ch.NPlayer.SetInvincible(true);
                        ch.NPlayer.GameUIInfo($"Player{ch.PID}: Invincible");
                    }
                });

            //启动状态机
            _FSMC.Run();
        }

        private IEnumerator WindowStrikeSuccess(NetPlayer winner)
        {
            yield return new WaitForSeconds(2f);
            if (winner != null && winner == NetPlayer.P1 && !winner.PlayerControl)
                winner.GameEnd(true);
        }

        private void Update()
        {
            if (MainCamera != null)
            {
                if (Started && _battlefieldSize != new Vector2Int(Screen.width, Screen.height)
                    && UsesDesktopRoundFlow)
                    ResetWindowStrikeBattlefieldView();
                GeometryUtility.CalculateFrustumPlanes(MainCamera, _FrustumPlanes);
            }

            // Esc belongs to the desktop pause controller. Use a frame edge
            // here so quit also works while the physics clock is paused.
            if (DesktopRuntimeProfile.QuitPressed)
                Application.Quit();
        }

        public bool IsInCameraView(Bounds b)
        {
            return GeometryUtility.TestPlanesAABB(_FrustumPlanes, b);
        }
    }
}
