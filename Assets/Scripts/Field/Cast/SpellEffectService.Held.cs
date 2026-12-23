namespace Mage
{
    // 몬스터 몸속에서 쓰는 주문: 어디로 쏘든 그 몬스터가 맞음 (몸이 둘러싸고 있어서 겨눌 것이 없음)
    public sealed partial class SpellEffectService
    {
        /// <summary>시전자가 몬스터 몸속에 갇혀 있는지</summary>
        bool IsInside => _caster.IsSwallowed;
    }
}
