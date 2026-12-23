using UnityEngine;

namespace Mage
{
    // 북의 효과: 북소리를 들은 몸은 정해진 시간 동안 이동·공격이 빨라지고 안 달아남 (안 달아나는 것은 달아나기 기믹이 HearsDrum을 봄). 얼면(빙결) 풀려서 녹은 뒤에도 안 돌아옴
    public sealed partial class FieldUnitController
    {
        /// <summary>북의 효과가 남은 시간 (초, 0이면 없음)</summary>
        float _drumLeft;

        /// <summary>북의 효과 이동·공격 빠르기 배율</summary>
        float _drumScale = 1f;

        /// <summary>북의 효과가 남아 있는지</summary>
        public bool HearsDrum => _drumLeft > 0f;

        /// <summary>북의 효과로 빨라진 배율 (없으면 1). 상태 이상 배율에 곱하므로 구속에 걸린 몸은 그대로 0</summary>
        float DrumScale => HearsDrum ? _drumScale : 1f;

        #region HearDrum - 살아 있고 안 얼었으면 북의 효과를 받고 알림 (시간은 처음부터. 구속에 걸려 있는 동안에도 시간은 흐름)
        /// <param name="scale">이동·공격 빠르기 배율</param>
        /// <param name="seconds">지속 (초)</param>
        public void HearDrum(float scale, float seconds)
        {
            if (!IsAlive || HasStatus(FieldStatus.Freeze) || seconds <= 0f) return;
            _drumScale = Mathf.Max(0f, scale);
            _drumLeft = seconds;
            StatusChanged?.Invoke(this);
        }
        #endregion
    }
}
