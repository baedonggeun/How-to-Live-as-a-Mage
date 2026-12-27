#if UNITY_EDITOR
using System.Globalization;
using System.Linq;

namespace Mage
{
    /// <summary>드라이어드 숲 캡슐 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 숲마다 지금 모습 값 줄, 숲 되돌리기, 첫 숲 (숲 상태가 씀)</summary>
    public sealed partial class GroveService
    {
        /// <summary>드라이어드 숲 (거미굴 둘레의 나무 묶음이 아닌 첫 숲. 없으면 null)</summary>
        public GroveController DebugMain => _groves.FirstOrDefault();

        #region DebugStatus - 숲마다 이름, 안 서 있는 나무 / 모두, 싸우는 중인지, 닫혔는지
        [DebugControl("드라이어드 숲", "나무와 싸움")]
        string DebugStatus => string.Join(" · ", _groves.Select(grove => string.Format(CultureInfo.InvariantCulture, "{0} 없어진 나무 {1}/{2}{3}{4}",
            grove.name, grove.Trees.Count(tree => !tree.IsStanding), grove.Trees.Count, grove.IsHarmed ? " 싸우는 중" : string.Empty, grove.IsClosed ? " 닫힘" : string.Empty)));
        #endregion

        #region DebugRegrow - 싸움을 끝내고, 타거나 트렌트로 깬 나무를 바로 다 되돌림
        [DebugControl("드라이어드 숲", "숲 되돌리기")]
        string DebugRegrow()
        {
            foreach (GroveController grove in _groves) grove.Regrow();
            _due.Clear();
            return DebugStatus;
        }
        #endregion
    }
}
#endif
