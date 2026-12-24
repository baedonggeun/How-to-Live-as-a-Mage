using System.Collections.Generic;

namespace Mage
{
    /// <summary>남은 체력 판 데이터 (RunEntry가 씬을 넘어 들고 다님, HealthService만 만짐). 최대 체력이 바뀌어도 그대로 쓰게 전체 체력 대비 비율로 둠. 저절로 안 차고, 침대에서 자거나 죽었다 깨어나면 참 (물약·붕대는 나중)</summary>
    public sealed class HealthEntry
    {
        /// <summary>마법사의 남은 체력 (0~1, 새 판은 가득)</summary>
        public float Player { get; set; } = 1f;

        /// <summary>모험가의 남은 체력 (0~1). 여기 없으면 가득</summary>
        public Dictionary<MercenaryEntry, float> Members { get; } = new();
    }
}
