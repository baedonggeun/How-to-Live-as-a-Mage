namespace Mage
{
    /// <summary>주문이 만든 것 (원소·물리·연산 룬이 정함. 화학 반응 표를 먼저 봄)</summary>
    public enum SpellMatter
    {
        /// <summary>안 만듦 (원소 룬이 없음: 대상에 이미 있는 것을 다룸)</summary>
        None,

        /// <summary>그 원소 그대로</summary>
        Plain,

        /// <summary>마나 (원소가 마나뿐)</summary>
        Mana,

        /// <summary>물: 맞은 적을 밀쳐냄</summary>
        Water,

        /// <summary>얼음 (물 + 온도 감소)</summary>
        Ice,

        /// <summary>진흙 (흙 + 물)</summary>
        Mud,

        /// <summary>눌러 담은 기체 (공기·불 + 밀도): 풀리면 터짐</summary>
        PressedGas,

        /// <summary>쇠 같은 돌 (흙 + 밀도)</summary>
        Stone,
    }

    /// <summary>날아가는 법 (기획 '다중 룬 마법'의 표 10칸: 대상 룬 × 속도 룬). 원소가 없으면 속도 룬은 대상에서 다룰 물리량이라 '속도 없음' 칸만 씀</summary>
    public enum SpellFlight
    {
        /// <summary>대상 없음: 손으로 던짐 (중력을 받아 포물선)</summary>
        Throw,

        /// <summary>대상 없음 + 속도: 바라본 쪽으로 곧게</summary>
        Straight,

        /// <summary>좌표: 그 자리에 바로 생김</summary>
        AtPoint,

        /// <summary>좌표 + 속도: 그 자리로 포물선</summary>
        Lob,

        /// <summary>특정 물체: 그 물체에 바로 생김</summary>
        OnTarget,

        /// <summary>특정 물체 + 속도: 따라감 (유도)</summary>
        Homing,

        /// <summary>범위: 안의 모두에게 바로</summary>
        InArea,

        /// <summary>범위 + 속도: 안의 하나에 한 발씩 따라감</summary>
        HomingEach,

        /// <summary>자신: 내 몸·둘레에 생김</summary>
        AroundSelf,

        /// <summary>자신 + 속도: 몸에서 앞으로 뿜음</summary>
        Spray,
    }

    /// <summary>주문이 하는 일 (만든 것이 어디에 생기는지로 정함). 주문 수치(위력·범위·시간)의 뜻이 일마다 다름</summary>
    public enum SpellWork
    {
        /// <summary>없음 (혼자서는 효과가 없는 룬, 아직 규칙이 없는 조합)</summary>
        None,

        /// <summary>적에게 맞힘. 위력 = 피해 (0이면 상태 이상만). 범위 (m) = 자리·범위·내 둘레에서 닿는 반지름, 눌러 담은 기체면 터짐 반지름 (맞은 적 둘레는 절반 피해), 물이면 맞은 적을 밀쳐내는 거리</summary>
        Hit,

        /// <summary>고른 자리에 필드로 남음. 위력 = 가운데의 초당 피해, 범위 = 세기가 절반이 되는 거리 (m), 시간 = 지속 (초)</summary>
        Field,

        /// <summary>무기 강화: 조준한 무기 든 몸(편 상관없음, 무기 든 적도)이 때리는 피해를 키움. 위력 = 때리는 피해 배율, 시간 = 지속 (초)</summary>
        Enhance,

        /// <summary>돌 피부: 조준한 아군(마법사 빼고)이 받는 피해를 줄임. 위력 = 받는 피해 배율, 시간 = 지속 (초)</summary>
        Guard,

        /// <summary>방호막 (조준 없이 바로). 위력 = 받는 피해 배율, 시간 = 지속 (초)</summary>
        Shield,

        /// <summary>마나 회복 (조준 없이 바로, 붙잡는 동안 참. 움직이거나 다른 입력을 하면 풀림). 위력 = 초당 마나</summary>
        ManaRecovery,

        /// <summary>지속 마나 회복 (조준 없이 바로, 정한 시간 동안 참. 움직이거나 다른 주문을 써도 이어짐). 위력 = 초당 마나, 시간 = 지속 (초)</summary>
        SustainedManaRecovery,

        /// <summary>순간이동: 마법사를 고른 땅 자리로 옮김 (위력·범위·시간 안 씀)</summary>
        Teleport,
    }

    /// <summary>룬 조합이 정한 효과 하나 (SpellEffectCalculator가 만듦): 하는 일, 날아가는 법, 만든 것, 원소, 확산인지. 세기는 주문 수치(FieldCastSpec)가 정함</summary>
    public readonly struct SpellEffectSpec
    {
        /// <summary>하는 일</summary>
        public SpellWork Work { get; }

        /// <summary>날아가는 법</summary>
        public SpellFlight Flight { get; }

        /// <summary>만든 것</summary>
        public SpellMatter Matter { get; }

        /// <summary>원소 (원소 룬이 없으면 None)</summary>
        public SpellElement Element { get; }

        /// <summary>확산 룬이 들었는지 (앞쪽 부채꼴로 세 발)</summary>
        public bool Spreads { get; }

        #region SpellEffectSpec - 값을 받아 만듦
        /// <param name="work">하는 일</param>
        /// <param name="flight">날아가는 법</param>
        /// <param name="matter">만든 것</param>
        /// <param name="element">원소</param>
        /// <param name="spreads">확산 룬이 들었는지</param>
        public SpellEffectSpec(SpellWork work, SpellFlight flight, SpellMatter matter, SpellElement element, bool spreads)
        {
            Work = work;
            Flight = flight;
            Matter = matter;
            Element = element;
            Spreads = spreads;
        }
        #endregion
    }
}
