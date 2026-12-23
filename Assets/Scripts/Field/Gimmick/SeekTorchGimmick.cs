using UnityEngine;

namespace Mage
{
    /// <summary>기믹 '불빛 찾아가기' (아울베어의 기본 행동): 파티를 아직 못 알아챘고 밤이면, 멀리서도 켜진 횃불을 보고 그리로 감. 불이 꺼지거나 밤이 지나거나 파티를 알아채면 그만둠</summary>
    public sealed partial class SeekTorchGimmick : EnemyGimmick
    {
        /// <summary>횃불이 보이는 거리 (m)</summary>
        [SerializeField, Min(0f)] float _seeDistance = 60f;

        /// <summary>찾아가는 횃불</summary>
        TorchView _torch;

        #region CanStart - 파티를 아직 못 알아챘고, 밤에 켜진 횃불이 보이는지
        public override bool CanStart() => Body.Noticed == null && Look() != null;
        #endregion

        #region Look - 밤에 보이는 가장 가까운 횃불 (낮이거나 없으면 null)
        TorchView Look() => Field.NightNow() ? Field.NearestTorch(Body.transform.position, _seeDistance) : null;
        #endregion

        #region Enter - 가장 가까운 불빛으로 가기 시작
        public override void Enter()
        {
            _torch = Look();
            Body.BeginStep(EnemyPose.Stand);
        }
        #endregion

        #region Tick - 불빛 쪽으로 걸어감 (살필 차례마다 다시 봄). 파티를 알아챘거나 불빛이 안 보이면 끝
        public override bool Tick(float dt)
        {
            if (Body.Noticed != null) return false;
            if (Body.Sensing) _torch = Look();
            if (_torch == null || !_torch.IsLit) return false;
            Body.Walk(_torch.transform.position, Body.Monster.Speed);
            return true;
        }
        #endregion
    }
}
