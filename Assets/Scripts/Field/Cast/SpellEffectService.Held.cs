namespace Mage
{
    // 잡힌 채 쓰는 주문: 몬스터 몸속에서는 어디로 쏘든 그 몬스터가 맞음 (몸이 둘러싸고 있어서 겨눌 것이 없음). 거미줄에 감겼으면 불 계열 주문은 어디로 쏘든 그 거미줄이 탐
    public sealed partial class SpellEffectService
    {
        /// <summary>시전자가 몬스터 몸속에 갇혀 있는지</summary>
        bool IsInside => _caster.IsSwallowed;

        #region BurnWeb - 거미줄에 감긴 채 불 계열 주문을 쓰면 어디로 쏘든 그 거미줄이 탐
        /// <param name="cast">쓰는 주문</param>
        void BurnWeb(FieldCastSpec cast)
        {
            if (_caster.IsWebbed && (cast.Effect.Element & SpellElement.Fire) != 0) _caster.Cocoon.Burn();
        }
        #endregion
    }
}
