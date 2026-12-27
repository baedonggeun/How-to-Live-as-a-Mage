using System;

namespace Mage
{
    // 눈앞의 사냥: 누가 누구를 잡을 수 있는지 하루 셈과 같은 표로 답하고, 눈앞에서 잡은 만큼은 사냥한 쪽이 먹을 것에서 미리 뺌 (하루 셈이 또 잡지 않게)
    public sealed partial class EcosystemService
    {
        /// <summary>하루 셈보다 이만큼까지 앞서 잡을 수 있음 (사슴 = 1)</summary>
        const double Ahead = 1;

        /// <summary>눈앞에서 사냥을 안 하는 종의 먹이</summary>
        static readonly (HerdKind, double)[] NoDiet = { };

        #region DietOf - 그 무리가 지금 잡아먹는 종과 입맛 (오크는 부락이 되기 전까지만 사냥함)
        /// <param name="hunter">사냥하는 쪽</param>
        (HerdKind Kind, double Taste)[] DietOf(HabitatEntry hunter) => hunter.Kind switch
        {
            HerdKind.Wolf => WolfDiet,
            HerdKind.Owlbear => OwlbearDiet,
            HerdKind.Goblin => GoblinDiet,
            HerdKind.Orc => _data.OrcStage == 0 ? OrcDiet : NoDiet,
            _ => NoDiet,
        };
        #endregion

        #region Eats - 그 무리가 그 종을 잡아먹는지
        /// <param name="hunter">사냥하는 쪽</param>
        /// <param name="kind">종</param>
        bool Eats(HabitatEntry hunter, HerdKind kind) => Array.Exists(DietOf(hunter), food => food.Kind == kind);
        #endregion

        #region CanHunt - 앞의 자리의 무리가 뒤의 자리의 무리를 지금 잡을 수 있는지: 먹는 종이고, 숨을 만큼보다 많이 남았고, 하루 셈보다 너무 앞서 잡지 않았고, 둘 다 받은 의뢰가 잡으라는 무리가 아님
        /// <param name="hunterId">사냥하는 자리 id</param>
        /// <param name="preyId">잡힐 자리 id</param>
        public bool CanHunt(string hunterId, string preyId)
        {
            if (!_byId.TryGetValue(hunterId, out HabitatEntry hunter) || !_byId.TryGetValue(preyId, out HabitatEntry prey)) return false;
            if (hunter.Count == 0 || hunter.Debt <= -Ahead || prey.Count <= Hidden(prey.Kind) || (prey.Kind == HerdKind.Goblin && prey.Count >= FearedGoblins)) return false;
            return Eats(hunter, prey.Kind) && !IsWanted(hunterId) && !IsWanted(preyId);
        }
        #endregion

        #region Slay - 눈앞에서 다른 종에게 하나가 잡힘: 수가 하나 줄고, 먹이였으면 잡은 쪽이 먹을 것에서 그만큼 미리 뺌
        /// <param name="preyId">잡힌 자리 id</param>
        /// <param name="hunterId">잡은 자리 id</param>
        public void Slay(string preyId, string hunterId)
        {
            if (!_byId.TryGetValue(preyId, out HabitatEntry prey) || prey.Count == 0) return;
            if (_byId.TryGetValue(hunterId, out HabitatEntry hunter) && Eats(hunter, prey.Kind)) hunter.Debt -= Meat(prey.Kind);
            Kill(preyId);
        }
        #endregion
    }
}
