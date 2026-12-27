#if UNITY_EDITOR
namespace Mage
{
    /// <summary>적 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 지금 하는 일(기믹·단계 이름), EditMode 시험에서 한 프레임 돌리기</summary>
    public sealed partial class EnemyController
    {
        /// <summary>지금 하는 기믹 (없으면 null)</summary>
        public EnemyGimmick DebugGimmick => _gimmick;

        /// <summary>지금 하는 일 (기믹 이름 · 단계 이름, 기믹이 아니면 기본 행동 이름)</summary>
        public string DebugDoing => _gimmick != null
            ? _gimmick.DebugName + " · " + _gimmick.DebugStep
            : _state switch
            {
                EnemyState.Idle => "기본 행동 · " + (IsAfraid ? "겁먹고 달아나기" : IsLurking ? "숨어 있기" : IsCrying ? "울기" : IsResting ? "쉬기" : _haunt != null && !_settled ? "옮겨 가기" : "돌아다니기"),
                EnemyState.Chase => _wind > 0f ? "기본 행동 · 때릴 준비" : "기본 행동 · 쫓기",
                EnemyState.Dead => "쓰러짐",
                _ => "기본 행동 · 물건 가져가기",
            };

        #region DebugTick - 한 프레임을 dt초로 돌림 (EditMode 시험. Play 중에는 Update가 돌림)
        /// <param name="dt">프레임 시간 (초)</param>
        public void DebugTick(float dt) => Tick(dt);
        #endregion
    }
}
#endif
