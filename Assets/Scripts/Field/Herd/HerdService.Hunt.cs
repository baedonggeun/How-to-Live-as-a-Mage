using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Mage
{
    // 눈앞의 사냥과 다툼 (0.25초마다): 놓여 있는 조가 사냥하는 때에 사냥감을 보면 하나를 찍어 쫓아가 잡고, 둘러서서 먹음. 더 센 짐승이 시체를 노리고 오면 물러나 기다림. 다투는 종과 만나면 한쪽이 쓰러질 때까지 싸움. 파티를 알아채면 그만둠. 섬 전체의 진짜 셈은 생태계가 하고, 여기는 파티가 볼 만한 데에서만 보여 주는 것이라 하루에 조마다 한 번만 잡음. 시체를 모으는 종은 사냥 대신 시체를 둥지로 가져감
    public sealed partial class HerdService
    {
        /// <summary>조에게서 이만큼 안에 있는 사냥감을 노림 (m)</summary>
        const float GameSight = 70f;

        /// <summary>사냥감이 파티에게서 이만큼 안에 있을 때만 사냥함 (m. 안 보이는 데의 사냥은 하루 셈이 함)</summary>
        const float ShowDistance = 150f;

        /// <summary>쫓다가 그만두는 시간 (초)</summary>
        const float ChaseSeconds = 30f;

        /// <summary>놓친 다음 쉬는 시간 (초)</summary>
        const float MissSeconds = 40f;

        /// <summary>시체를 먹는 시간 (초)</summary>
        const float EatSeconds = 40f;

        /// <summary>시체를 먹는 종이 이만큼 다가가면 먹기 시작함 (m)</summary>
        const float MealDistance = 6f;

        /// <summary>시체를 먹는 종이 이만큼 다가오면 먹던 쪽이 물러남 (m)</summary>
        const float RobDistance = 20f;

        /// <summary>시체 하나를 둥지로 가져가다가 그만두는 시간 (초)</summary>
        const float HaulSeconds = 60f;

        /// <summary>둥지에서 이만큼 안에 있는 시체는 벌써 모아 둔 것 (m)</summary>
        const float NestDistance = 15f;

        /// <summary>다투는 조와 이만큼 가까워지면 싸움이 붙음 (m)</summary>
        const float FeudDistance = 30f;

        /// <summary>다툼에서 하나가 아니라 둘이 쓰러질 때까지 싸울 확률 (하루 셈과 같음)</summary>
        const float FeudFallsTwo = 0.4f;

        /// <summary>사냥이나 다툼의 단계</summary>
        enum HuntStage
        {
            /// <summary>사냥감을 쫓음</summary>
            Chase,

            /// <summary>시체를 먹음</summary>
            Eat,

            /// <summary>먹던 시체를 내주고 기다림</summary>
            Yield,

            /// <summary>다투는 조와 싸움</summary>
            Feud,

            /// <summary>하나가 시체를 둥지로 가져감</summary>
            Haul,
        }

        /// <summary>조 하나가 눈앞에서 하는 사냥이나 다툼</summary>
        sealed class Hunt
        {
            /// <summary>지금 단계</summary>
            public HuntStage Stage;

            /// <summary>지금 단계의 남은 시간 (초)</summary>
            public float Left;

            /// <summary>찍은 사냥감, 가져가는 시체의 몸 (다른 일이면 null)</summary>
            public EnemyController Quarry;

            /// <summary>사냥감이 든 조나 다투는 조</summary>
            public Squad Other;

            /// <summary>먹거나 가져가는 시체 (아직이면 null)</summary>
            public CorpseEntry Meal;

            /// <summary>다툼을 시작할 때의 수, 이만큼 쓰러지면 짐</summary>
            public int Size;
            public int Falls;
        }

        /// <summary>다른 종이 하나를 잡음 (잡힌 쪽 자리 id, 잡은 쪽 자리 id. 이때 Killed는 안 알림)</summary>
        public event System.Action<string, string> Slain;

        #region CheckHunts - 놓여 있는 조마다: 하던 사냥을 이어 가거나, 새로 시작할 것이 있는지 봄
        void CheckHunts()
        {
            foreach (Herd herd in _herds)
                foreach (Squad squad in herd.Squads)
                {
                    if (squad.HuntRest > 0f) squad.HuntRest -= CheckSeconds;
                    if (squad.Hunt != null) Continue(herd, squad);
                    else if (squad.Haunt != null && squad.Haunt.Has(HauntHabit.Hunts) && squad.Waiting.Count == 0 && IsIdle(squad)) Seek(herd, squad);
                }
        }
        #endregion

        #region IsIdle - 놓여 있는 조가 다 한가한지 (파티를 알아챘거나, 찾아가거나, 겁먹었거나, 벌써 하는 일이 있으면 아님)
        /// <param name="squad">조</param>
        static bool IsIdle(Squad squad)
        {
            foreach (EnemyController body in squad.Alive.Keys)
                if (body == null || body.IsBusy || body.Threat != null) return false;
            return squad.Hunt == null && squad.Visit == null && squad.Alive.Count > 0;
        }
        #endregion

        #region Seek - 한가한 조가 시작할 것: 다투는 조와 싸우기, 바로 옆의 시체 먹기, 사냥감 쫓기 차례. 시체를 먹으러 가는 길이면 옆에 사냥감이 있어도 안 쫓음. 시체를 모으는 종은 사냥 대신 시체를 둥지로 가져감
        /// <param name="herd">무리</param>
        /// <param name="squad">조</param>
        void Seek(Herd herd, Squad squad)
        {
            // 오늘, 조가 있는 곳
            int today = _today();
            Vector3 at = PlaceOf(squad);
            if (squad.FeudDay != today)
                foreach (Herd other in _herds)
                {
                    if (!IsRival(herd, other)) continue;
                    foreach (Squad foe in other.Squads)
                        if (foe.FeudDay != today && IsIdle(foe) && HerdCalculator.FlatDistance(PlaceOf(foe), at) <= FeudDistance)
                        {
                            Quarrel(squad, foe);
                            return;
                        }
                }
            if (squad.FedDay == today || squad.HuntRest > 0f) return;
            if (herd.Data.Hoards)
            {
                Haul(herd, squad, at);
                return;
            }
            // 먹으러 가는 시체가 있는지
            bool isComing = false;
            if (herd.Data.Scavenges)
                foreach (CorpseEntry corpse in _data.Corpses)
                {
                    if (!IsFood(herd, corpse)) continue;
                    if (HerdCalculator.FlatDistance(corpse.At, at) <= MealDistance)
                    {
                        Eat(squad, corpse);
                        return;
                    }
                    isComing |= HerdCalculator.FlatDistance(corpse.At, squad.Goal) <= MealDistance;
                }
            if (!isComing) Chase(herd, squad, at);
        }
        #endregion

        #region Chase - 가장 가까운 사냥감 하나를 찍어 조가 다 같이 쫓음 (파티가 볼 만한 데에 있고, 숨지 않았고, 우두머리가 아니고, 파티를 피하는 중이 아닌 것). 없으면 아무 일 없음
        /// <param name="herd">무리</param>
        /// <param name="squad">조</param>
        /// <param name="at">조가 있는 곳</param>
        void Chase(Herd herd, Squad squad, Vector3 at)
        {
            // 가장 가까운 사냥감과 그 조, 거리
            EnemyController quarry = null;
            Squad prey = null;
            float best = GameSight;
            foreach (Herd other in _herds)
            {
                if (other.Placed == 0 || !CanHunt(herd.Point.Id, other.Point.Id)) continue;
                foreach (Squad next in other.Squads)
                    foreach (KeyValuePair<EnemyController, Member> pair in next.Alive)
                    {
                        if (pair.Key == null || pair.Value.Role.IsLeader || pair.Key.IsBusy || pair.Key.Unit.Cover != FieldCover.Open) continue;
                        // 사냥감의 자리, 거기까지 거리
                        Vector3 spot = pair.Key.transform.position;
                        float distance = HerdCalculator.FlatDistance(spot, at);
                        if (distance > best || HerdCalculator.FlatDistance(spot, _party) > ShowDistance) continue;
                        quarry = pair.Key;
                        prey = next;
                        best = distance;
                    }
            }
            if (quarry == null) return;
            quarry.Mark(true);
            squad.Hunt = new Hunt { Stage = HuntStage.Chase, Left = ChaseSeconds, Quarry = quarry, Other = prey };
            foreach (EnemyController body in squad.Alive.Keys) body.Catch(quarry);
        }
        #endregion

        #region Eat - 조가 시체 둘레에 서서 먹기 시작함. 오늘은 이제 사냥을 안 나감
        /// <param name="squad">조</param>
        /// <param name="corpse">시체</param>
        void Eat(Squad squad, CorpseEntry corpse)
        {
            squad.FedDay = _today();
            squad.Hunt = new Hunt { Stage = HuntStage.Eat, Left = EatSeconds, Meal = corpse };
            foreach (EnemyController body in squad.Alive.Keys)
                if (body != null) body.Eat(corpse.At);
        }
        #endregion

        #region Haul - 가까이 놓인 시체 하나를 골라, 하늘에 있는 하나가 둥지로 가져가게 함 (다른 종이고, 제 몸보다 안 크고, 아직 둥지에 없고, 먹는 짐승이 없는 것 가운데 가장 가까운 것). 없으면 아무 일 없음
        /// <param name="herd">무리</param>
        /// <param name="squad">조</param>
        /// <param name="at">조가 있는 곳</param>
        void Haul(Herd herd, Squad squad, Vector3 at)
        {
            // 고른 시체와 거리, 가져갈 하나
            CorpseEntry best = null;
            EnemyController carrier = null;
            float bestDistance = GameSight;
            foreach (CorpseEntry corpse in _bodies.Keys)
            {
                float distance = HerdCalculator.FlatDistance(corpse.At, at);
                if (distance > bestDistance || !IsFood(herd, corpse) || IsMeal(corpse) || HerdCalculator.FlatDistance(corpse.At, herd.Point.transform.position) <= NestDistance) continue;
                // 그 시체에 가장 가까운 하나
                EnemyController body = Nearest(squad, corpse.At);
                if (!body.IsAloft) continue;
                best = corpse;
                carrier = body;
                bestDistance = distance;
            }
            if (best == null) return;
            squad.Hunt = new Hunt { Stage = HuntStage.Haul, Left = HaulSeconds, Quarry = _bodies[best], Meal = best };
            carrier.Haul(_bodies[best]);
        }
        #endregion

        #region IsMeal - 어느 조가 지금 먹거나 가져가는 시체인지
        /// <param name="corpse">시체</param>
        bool IsMeal(CorpseEntry corpse)
        {
            foreach (Herd herd in _herds)
                foreach (Squad squad in herd.Squads)
                    if (squad.Hunt != null && squad.Hunt.Meal == corpse) return true;
            return false;
        }
        #endregion

        #region Quarrel - 다투는 두 조가 싸우기 시작함 (둘 다 오늘은 더 안 다툼)
        /// <param name="squad">조</param>
        /// <param name="foe">다투는 조</param>
        void Quarrel(Squad squad, Squad foe)
        {
            // 진 쪽이 잃을 수
            int falls = Random.value < FeudFallsTwo ? 2 : 1;
            squad.FeudDay = foe.FeudDay = _today();
            squad.Hunt = new Hunt { Stage = HuntStage.Feud, Left = ChaseSeconds, Other = foe, Size = squad.Alive.Count, Falls = falls };
            foe.Hunt = new Hunt { Stage = HuntStage.Feud, Left = ChaseSeconds, Other = squad, Size = foe.Alive.Count, Falls = falls };
        }
        #endregion

        #region Continue - 하던 사냥이나 다툼을 이어 감. 파티를 알아챘거나 다 쓰러졌으면 그만둠
        /// <param name="herd">무리</param>
        /// <param name="squad">조</param>
        void Continue(Herd herd, Squad squad)
        {
            Hunt hunt = squad.Hunt;
            hunt.Left -= CheckSeconds;
            if (squad.Alive.Count == 0 || IsDisturbed(squad))
            {
                Stop(squad);
                return;
            }
            switch (hunt.Stage)
            {
                case HuntStage.Chase:
                    // 사냥감이 쓰러져 남긴 시체 (아직 못 잡았으면 null)
                    CorpseEntry fallen = hunt.Quarry != null && !hunt.Quarry.Unit.IsAlive ? FindCorpse(hunt.Quarry) : null;
                    if (fallen != null)
                    {
                        Eat(squad, fallen);
                        return;
                    }
                    if (hunt.Quarry == null || hunt.Quarry.Unit.Cover != FieldCover.Open || hunt.Left <= 0f)
                    {
                        squad.HuntRest = MissSeconds;
                        Stop(squad);
                        return;
                    }
                    ScareBy(hunt.Other, squad);
                    return;
                case HuntStage.Eat:
                    if (hunt.Left <= 0f)
                    {
                        if (herd.Data.Scavenges) hunt.Meal.IsEaten = true;
                        GoHome(squad);
                    }
                    else if (IsRobbed(herd, hunt.Meal))
                    {
                        hunt.Stage = HuntStage.Yield;
                        hunt.Left = EatSeconds + MissSeconds;
                        foreach (EnemyController body in squad.Alive.Keys)
                            if (body != null) body.Yield(hunt.Meal.At);
                    }
                    return;
                case HuntStage.Yield:
                    if (hunt.Left <= 0f || hunt.Meal.IsEaten) GoHome(squad);
                    return;
                case HuntStage.Haul:
                    Store(herd, squad);
                    return;
                default:
                    Fight(squad);
                    return;
            }
        }
        #endregion

        #region Store - 시체를 가져가는 일을 이어 감: 둥지에 내려놓았으면 다른 짐승은 이제 안 건드리고, 오늘은 더 안 가져감. 너무 작아 안 보일 만큼 멀어져서 치워졌으면 다 가져간 것으로 침. 오래 끌면 그만둠
        /// <param name="herd">무리</param>
        /// <param name="squad">조</param>
        void Store(Herd herd, Squad squad)
        {
            // 하던 일, 둥지
            Hunt hunt = squad.Hunt;
            Vector3 nest = herd.Point.transform.position;
            if (hunt.Quarry == null) hunt.Meal.At = nest;
            else if (hunt.Quarry.IsAloft || HerdCalculator.FlatDistance(hunt.Quarry.transform.position, nest) > NestDistance)
            {
                if (hunt.Left > 0f) return;
                squad.HuntRest = MissSeconds;
                GoHome(squad);
                return;
            }
            hunt.Meal.IsEaten = true;
            squad.FedDay = _today();
            GoHome(squad);
        }
        #endregion

        #region Fight - 다툼을 이어 감: 저마다 가장 가까운 상대를 뭄. 정한 만큼 쓰러진 쪽이 지고 달아남. 상대가 없어졌거나 그만뒀거나 오래 끌면 그냥 헤어짐
        /// <param name="squad">조</param>
        void Fight(Squad squad)
        {
            // 상대 조
            Hunt hunt = squad.Hunt;
            Squad foe = hunt.Other;
            if (hunt.Left <= 0f || foe.Alive.Count == 0 || foe.Hunt == null || foe.Hunt.Other != squad)
            {
                GoHome(squad);
                return;
            }
            if (hunt.Size - squad.Alive.Count >= hunt.Falls)
            {
                GoHome(squad);
                GoHome(foe);
                Scare(squad, Nearest(foe, PlaceOf(squad)));
                return;
            }
            foreach (EnemyController body in squad.Alive.Keys)
                if (body != null && (body.Quarry == null || !body.Quarry.Unit.IsAlive)) body.Catch(Nearest(foe, body.transform.position));
        }
        #endregion

        #region IsDisturbed - 조에서 파티를 알아챈 것이 있는지
        /// <param name="squad">조</param>
        static bool IsDisturbed(Squad squad)
        {
            foreach (EnemyController body in squad.Alive.Keys)
                if (body != null && body.IsBusy) return true;
            return false;
        }
        #endregion

        #region IsRobbed - 먹는 시체를 노리고 온 더 센 짐승이 있는지 (먹는 쪽도 시체를 먹는 종이면 안 비킴)
        /// <param name="herd">먹는 무리</param>
        /// <param name="meal">시체</param>
        bool IsRobbed(Herd herd, CorpseEntry meal)
        {
            if (herd.Data.Scavenges) return false;
            foreach (Herd other in _herds)
            {
                if (!other.Data.Scavenges || !IsFood(other, meal)) continue;
                foreach (Squad squad in other.Squads)
                    foreach (EnemyController body in squad.Alive.Keys)
                        if (body != null && !body.IsBusy && HerdCalculator.FlatDistance(body.transform.position, meal.At) <= RobDistance) return true;
            }
            return false;
        }
        #endregion

        #region GoHome - 하던 사냥이나 다툼을 끝내고 다음 갈 곳을 정할 차례가 됨
        /// <param name="squad">조</param>
        void GoHome(Squad squad)
        {
            Stop(squad);
            squad.IsDue = squad.Duty != null;
        }
        #endregion

        #region Stop - 하던 사냥이나 다툼을 그만둠: 찍은 사냥감을 풀고, 몸마다 시킨 일을 거둠 (하던 것이 없으면 아무 일 없음)
        /// <param name="squad">조</param>
        static void Stop(Squad squad)
        {
            if (squad.Hunt == null) return;
            if (squad.Hunt.Quarry != null) squad.Hunt.Quarry.Mark(false);
            squad.Hunt = null;
            foreach (EnemyController body in squad.Alive.Keys)
                if (body != null) body.Dismiss();
        }
        #endregion

        #region Nearest - 조에서 그 곳에 가장 가까운 산 몬스터 (없으면 null)
        /// <param name="squad">조</param>
        /// <param name="at">곳</param>
        static EnemyController Nearest(Squad squad, Vector3 at)
        {
            // 가장 가까운 것과 거리
            EnemyController best = null;
            float bestDistance = float.MaxValue;
            foreach (EnemyController body in squad.Alive.Keys)
            {
                if (body == null) continue;
                float distance = HerdCalculator.FlatDistance(body.transform.position, at);
                if (distance >= bestDistance) continue;
                best = body;
                bestDistance = distance;
            }
            return best;
        }
        #endregion
    }
}
