using UnityEngine;
using DG.Tweening;
using Modules.FSM;
using Modules.MessageSystem;
using Mirror;
using Contra.Network;

namespace Contra.AI
{
    public class Boss : NetworkBehaviour
    {
        [SerializeField]
        private Vector2 _LeftFirePos;

        [SerializeField]
        private Vector2 _RightFirePos;

        private FSM_Controller _FSMC;

        private Animator _Anim;

        private int _HP;

        private BossGun _LeftGun;

        private BossGun _RightGun;


        private void Awake()
        {
            _Anim = GetComponent<Animator>();
            _LeftGun = transform.Find("LeftGun").GetComponent<BossGun>();
            _RightGun = transform.Find("RightGun").GetComponent<BossGun>();
        }

        // Start is called before the first frame update
        void Start()
        {
            _FSMC = FSMManager.Inst.NewFSMC();

            FSM fsm = _FSMC.Root_FSM;
            fsm.AddState("Sleep");
            fsm.AddState("LeftFire",
                enter: (x) =>
                {
                    x.Attached_FSM.Controller.Block();
                    DOVirtual.DelayedCall(1, _FSMC.CancelBlock, false).SetLink(gameObject, LinkBehaviour.KillOnDisable);
                },
                exit: (x) => { if (_HP > 0) _LeftGun.Fire(); });
            fsm.AddState("RightFire",
                enter: (x) =>
                {
                    x.Attached_FSM.Controller.Block();
                    DOVirtual.DelayedCall(1, _FSMC.CancelBlock, false).SetLink(gameObject, LinkBehaviour.KillOnDisable);
                },
                exit: (x) => { if (_HP > 0) _RightGun.Fire(); });
            fsm.AddState("Broken",
                enter: (x) =>
                {
                    _Broken();
                });
            fsm.AddState("Dead",
                enter: (x) =>
                {
                    _Dead();
                });

            fsm.SetBeginPath("Sleep", (x) => GameManager.Inst.Started);
            // A stationary player can defeat this target without approaching it.
            fsm.AddTransferPath("Sleep", "Broken", x => Time.timeScale > 0f && _HP == 0);
            fsm.AddTransferPath("LeftFire", "Broken", x => Time.timeScale > 0f && _HP == 0);
            fsm.AddTransferPath("RightFire", "Broken", x => Time.timeScale > 0f && _HP == 0);
            fsm.AddTransferPath("Sleep", "LeftFire",
                cond: (x) => Time.timeScale > 0f && transform.position.x - Player.ClosestAliveOne(transform.position).transform.position.x < 30,
                transfer: (x) => NetPlayer.P1.PlaySound(SoundManager.SoundType.Other, "Boss", false));
            fsm.AddTransferPath("LeftFire", "RightFire", x => Time.timeScale > 0f);
            fsm.AddTransferPath("RightFire", "LeftFire", x => Time.timeScale > 0f);
            fsm.AddTransferPath("Broken", "Dead", x => Time.timeScale > 0f);

            if (NetworkServer.active)
                _FSMC.Run();

            _HP = GlobalData.Inst.BossHP;
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (_HP != 0 && collision.gameObject.layer == LayerMask.NameToLayer("PlayerBullet"))
            {
                NetPlayer.P1.PlaySound(SoundManager.SoundType.Effect, "Effect1", false);
                _HP--;
            }
        }

        private void OnDestroy()
        {
            _FSMC?.CancelBlock();
            if (_FSMC != null && FSMManager.Inst != null)
                FSMManager.Inst.UnRegistFSMC(_FSMC);
        }

        [ClientRpc]
        public void SetBrokenActive(string name, bool active)
        {
            transform.Find(name).gameObject.SetActive(active);
        }

        [ClientRpc]
        public void _Broken()
        {
            if (NetworkServer.active)
                _FSMC.Block();

            Sequence sq = DOTween.Sequence().SetUpdate(false).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            sq.AppendInterval(0.3f).AppendCallback(() =>
            {
                Transform brk0 = transform.Find("Broken0");
                Transform brk1 = transform.Find("Broken1");

                brk0.gameObject.SetActive(true);
                brk1.gameObject.SetActive(true);

                EffectManager.Inst.PlayEffect("Boom0", brk0.transform.position);
                EffectManager.Inst.PlayEffect("Boom0", brk1.transform.position);
            });
            sq.AppendInterval(0.3f).AppendCallback(() =>
            {
                Transform brk0 = transform.Find("Broken2");
                Transform brk1 = transform.Find("Broken3");

                brk0.gameObject.SetActive(true);
                brk1.gameObject.SetActive(true);

                EffectManager.Inst.PlayEffect("Boom0", brk0.transform.position);
                EffectManager.Inst.PlayEffect("Boom0", brk1.transform.position);
            });
            sq.AppendInterval(0.3f).AppendCallback(() =>
            {
                Transform brk0 = transform.Find("Broken4");
                Transform brk1 = transform.Find("Broken5");

                brk0.gameObject.SetActive(true);
                brk1.gameObject.SetActive(true);

                EffectManager.Inst.PlayEffect("Boom0", brk0.transform.position);
                EffectManager.Inst.PlayEffect("Boom0", brk1.transform.position);
            });
            sq.AppendInterval(0.3f).AppendCallback(() =>
            {
                Transform brk0 = transform.Find("Broken6");
                Transform brk1 = transform.Find("Broken7");

                brk0.gameObject.SetActive(true);
                brk1.gameObject.SetActive(true);

                EffectManager.Inst.PlayEffect("Boom0", brk0.transform.position);
                EffectManager.Inst.PlayEffect("Boom0", brk1.transform.position);
            });
            sq.AppendInterval(0.5f).OnComplete(_FSMC.CancelBlock);

            _LeftGun.Broken();
            _RightGun.Broken();

            SoundManager.Inst.Play(SoundManager.SoundType.Effect, "Effect4", false);
        }

        [ClientRpc]
        private void _Dead()
        {
            transform.Find("Broken0").gameObject.SetActive(false);
            transform.Find("Broken1").gameObject.SetActive(false);
            transform.Find("Broken2").gameObject.SetActive(false);
            transform.Find("Broken3").gameObject.SetActive(false);
            transform.Find("Broken4").gameObject.SetActive(false);
            transform.Find("Broken5").gameObject.SetActive(false);
            transform.Find("Broken6").gameObject.SetActive(false);
            transform.Find("Broken7").gameObject.SetActive(false);

            GetComponent<SpriteRenderer>().material.SetFloat("_Bypass", 1);
            transform.Find("AirWall").gameObject.SetActive(false);

            _Anim.SetBool("Dead", true);

            if (NetworkServer.active)
            {
                GameMessage gm = new GameMessage { Type = 2 };
                if (GameManager.UsesDesktopRoundFlow)
                    MessageManager.Inst.SendNoCache("GameManager", ref gm);
                else
                    MessageManager.Inst.Send("GameManager", ref gm);
            }
        }
    }
}
