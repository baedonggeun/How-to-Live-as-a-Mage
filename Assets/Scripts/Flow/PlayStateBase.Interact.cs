using UnityEngine.Localization.Components;

namespace Mage
{
    // 상호작용 안내: 바라보는 지점의 "[키] 이름" 글 (지점 알림 구독·해제와 지점을 쓰면 할 일은 씬마다 달라 자식 상태가 함)
    public abstract partial class PlayStateBase
    {
        /// <summary>상호작용 튜토리얼 id (12시 안내 없음, 처음 상호작용 키를 쓰면 배움)</summary>
        protected const string InteractTutorialId = "interact";

        /// <summary>상호작용 안내 글 (전초기지: 화면 글자 묶음 안, 숲: HUD 안. 씬이 내려가는 중이면 null). 자식 상태가 채움</summary>
        protected abstract LocalizeStringEvent InteractPrompt { get; }

        #region OnTargetChanged - 바라보는 지점이 있으면 "[키] 이름", 없으면 숨김 (Play를 끌 때처럼 안내 글이 먼저 지워졌으면 무시). 자식 상태가 지점 알림에 구독 (조작을 켜는 때가 씬마다 다름)
        /// <param name="target">바라보는 지점 (없으면 null)</param>
        protected void OnTargetChanged(InteractPointView target)
        {
            // 안내 글 (씬이 내려가는 중이면 없음)
            var prompt = InteractPrompt;
            if (prompt == null) return;
            if (target == null)
            {
                prompt.gameObject.SetActive(false);
                return;
            }
            prompt.StringReference.Arguments = new object[] { _detector.KeyName, target.Label.GetLocalizedString() };
            prompt.gameObject.SetActive(true);
            prompt.RefreshString();
        }
        #endregion
    }
}
