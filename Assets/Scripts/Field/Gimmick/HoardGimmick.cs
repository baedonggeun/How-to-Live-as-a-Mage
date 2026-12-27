using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '물건 가져가기' (하피. 전초기지 밖 무리만): 떨어진 금화를 보거나 무리 캡슐이 시체를 알려 주면, 날아 내려가 발로 움켜쥐고 둥지로 날아가 내려놓음. 파티를 알아채면 그만둠 (시체는 놓쳐서 떨어지고, 금화는 쥐고 있다가 싸움이 끝나면 마저 가져감). 금화를 쥔 채 쓰러지면 그 자리에 떨어뜨림</summary>
    public sealed partial class HoardGimmick : EnemyGimmick
    {
        /// <summary>단계</summary>
        enum HoardStep
        {
            /// <summary>내려가 움켜쥐기</summary>
            Take,

            /// <summary>둥지로 날아가기</summary>
            Carry,

            /// <summary>둥지에 내려놓기</summary>
            SetDown,
        }

        /// <summary>둥지에서 이만큼 안에 있는 금화는 벌써 모아 둔 것 (m)</summary>
        const float NestRadius = 10f;

        /// <summary>둥지 바로 위로 칠 평면 거리 (m)</summary>
        const float NestGap = 1f;

        /// <summary>평면으로 이만큼 가까워지면 내려가기 시작함 (m)</summary>
        const float StoopDistance = 14f;

        /// <summary>움켜쥔 것이 발밑에 매달리는 거리 (m)</summary>
        const float HangGap = 0.6f;

        /// <summary>날아가는 높이 (m)</summary>
        [SerializeField, Min(0f)] float _height = 10f;

        /// <summary>가지러 날아가고 내려가는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _takeSpeed = 10f;

        /// <summary>쥐고 둥지로 나는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _carrySpeed = 8f;

        /// <summary>둥지에 내려놓을 때 내려가는 속도 (m/s)</summary>
        [SerializeField, Min(0.1f)] float _setDownSpeed = 3f;

        /// <summary>지금 단계</summary>
        HoardStep _step;

        /// <summary>파티와 싸우는 기믹이 아님</summary>
        public override bool Fights => false;

        /// <summary>무리 캡슐이 가져가라고 한 시체 (없으면 null)</summary>
        EnemyController Corpse => Body.Errand == WildErrand.Haul ? Body.Quarry : null;

        #region CanStart - 하늘에 있고, 알아챈 사람이 없고, 쥐고 있는 금화나 가지러 갈 것이 있는지
        public override bool CanStart() => Body.IsWild && Body.IsAloft && Body.Noticed == null && (Body.CarriedGold > 0 || FindThing() != null);
        #endregion

        #region FindThing - 가지러 갈 것: 무리 캡슐이 알려 준 시체, 아니면 알아채는 거리 안에 떨어진 금화 (둥지에 모아 둔 것은 아님). 없으면 null
        Transform FindThing()
        {
            if (Corpse != null) return Corpse.transform;
            // 떨어진 금화
            Transform loot = Body.Loot;
            return loot != null && Body.DistanceTo(loot.position) <= Body.Monster.AggroRange && HerdCalculator.FlatDistance(loot.position, Body.Lair) > NestRadius ? loot : null;
        }
        #endregion

        #region Enter - 벌써 금화를 쥐고 있으면 둥지로, 아니면 가지러
        public override void Enter() => Begin(Body.CarriedGold > 0 ? HoardStep.Carry : HoardStep.Take);
        #endregion

        #region Begin - 단계를 시작함
        /// <param name="step">단계</param>
        void Begin(HoardStep step)
        {
            _step = step;
            Body.BeginStep(EnemyPose.Stand);
        }
        #endregion

        #region Tick - 지금 단계를 돌림. 땅에 떨어졌거나, 파티를 알아챘거나, 가져갈 것이 없어졌거나, 다 내려놨으면 끝
        /// <param name="dt">프레임 시간 (초)</param>
        public override bool Tick(float dt)
        {
            if (!Body.IsAloft || Body.Noticed != null) return false;
            return _step == HoardStep.Take ? Take(dt) : Carry(dt);
        }
        #endregion

        #region Take - 가져갈 것 위로 날아가서 내려가 움켜쥠
        /// <param name="dt">프레임 시간 (초)</param>
        bool Take(float dt)
        {
            // 가져갈 것
            Transform thing = FindThing();
            if (thing == null) return false;
            if (Body.FlatDistance(thing.position) > StoopDistance)
            {
                Body.Cruise(thing.position, _height, _takeSpeed, dt);
                return true;
            }
            if (!Body.Fly(thing.position + Vector3.up * HangGap, _takeSpeed, dt)) return true;
            if (Corpse == null) Body.PickLoot();
            Begin(HoardStep.Carry);
            return true;
        }
        #endregion

        #region Carry - 쥔 것을 매달고 둥지 위로 날아가서 내려놓음
        /// <param name="dt">프레임 시간 (초)</param>
        bool Carry(float dt)
        {
            if (Corpse == null && Body.CarriedGold == 0) return false;
            // 다 내려왔는지
            bool isDown = false;
            if (_step == HoardStep.SetDown) isDown = Body.Fly(Body.Lair + Vector3.up * HangGap, _setDownSpeed, dt);
            else
            {
                Body.Cruise(Body.Lair, _height, _carrySpeed, dt);
                if (Body.FlatDistance(Body.Lair) <= NestGap) Begin(HoardStep.SetDown);
            }
            if (Corpse != null) Corpse.Hang(Body.transform.position + Vector3.down * HangGap);
            if (!isDown) return true;
            if (Corpse != null) Body.Dismiss();
            else Body.LayLoot();
            return false;
        }
        #endregion
    }
}
