#if UNITY_EDITOR
using System.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    /// <summary>숲 상태의 지도 디버그 진입점 (에디터 전용, 빌드에 안 들어감): 지도 눌러 이동 (지도를 안개 없이 보이고, 메뉴 지도를 왼쪽 클릭한 자리로 마법사와 용병을 옮김)</summary>
    public sealed partial class FieldState
    {
        /// <summary>지도에서 누른 자리 둘레에서 걸을 수 있는 땅을 찾는 거리 (m)</summary>
        const float DebugMapReach = 60f;

        #region DebugMapMove - 지도 눌러 이동: 켜면 지도(메뉴 지도와 미니맵)가 안개 없이 보이고, 메뉴 지도를 왼쪽 클릭한 자리로 옮겨 감. 끄면 원래 안개대로 (안개 기록과 진행도는 그대로)
        [DebugControl("숲", "지도 눌러 이동")]
        bool DebugMapMove
        {
            get => _picture.DebugShowAll;
            set
            {
                if (value == _picture.DebugShowAll) return;
                _picture.DebugShowAll = value;
                if (value) Game.StartCoroutine(DebugMapRoutine());
            }
        }
        #endregion

        #region DebugMapRoutine - 켜 둔 동안 프레임마다 메뉴 지도를 눌렀는지 봄 (메뉴로 게임이 멈춰 있어도 돎. 끄거나 씬이 내려가면 끝)
        IEnumerator DebugMapRoutine()
        {
            // 패널에서 켠 프레임은 안 봄
            yield return null;
            while (_view != null && _picture.DebugShowAll)
            {
                // 누른 섬 자리 (안 눌렀으면 null)
                Vector3? at = UIManager.Instance.DebugMapClicked();
                if (at != null) DebugMoveTo(at.Value);
                yield return null;
            }
        }
        #endregion

        #region DebugMoveTo - 메뉴 창을 닫고 마법사·용병을 그 자리에서 가장 가까운 걸을 수 있는 땅으로 (덮개 페이드, 보던 쪽 그대로). 60m 안에 설 데가 없으면 안 옮기고 Game 창에 알림
        /// <param name="at">지도에서 누른 섬 자리 (높이는 안 봄)</param>
        void DebugMoveTo(Vector3 at)
        {
            // 땅속 던전의 걸을 수 있는 땅이 잡히면 설 데가 없는 것
            if (!NavMesh.SamplePosition(FieldService.GroundAt(at), out NavMeshHit hit, DebugMapReach, NavMesh.AllAreas) || !FieldService.IsOutside(hit.position))
            {
                // 지도를 누른 창 (Game 창)
                EditorWindow window = EditorWindow.focusedWindow;
                if (window != null) window.ShowNotification(new GUIContent("둘레에 설 데가 없음"));
                return;
            }
            UIManager.Instance.DebugHideGameMenu();
            _interactSubState.MoveParty(DebugPointAt(hit.position, _view.Player.transform.forward));
        }
        #endregion
    }
}
#endif
