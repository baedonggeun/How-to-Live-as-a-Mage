using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Mage
{
    // 무리의 꾀: 고블린이 파티를 먼저 보면 둘레의 같은 자리 고블린과 함께 수를 견줘 꾀 하나를 고름. 하나라도 들키면 다 같이 싸움. 굴에 알리는 것과 발자국을 찾은 것은 무리 캡슐에 알림
    public sealed partial class FieldService
    {
        /// <summary>같이 꾀를 고르는 거리 (m, 임시). 조가 달라도 같은 자리에 살면 같이 함</summary>
        const float PlotDistance = 40f;

        /// <summary>꾀를 부리던 동료에게 들켰다고 알려지는 거리, 뿔나팔이 들리는 거리 (m, 임시)</summary>
        const float CallDistance = 60f;

        /// <summary>본 사람에게서 이 거리 안의 파티를 함께 있는 것으로 셈 (m, 임시)</summary>
        const float PeopleDistance = 30f;

        /// <summary>숨을 길목까지의 거리 (m, 임시. 파티가 가는 쪽 앞)</summary>
        const float PassDistance = 34f;

        /// <summary>길목을 길찾기 바닥에 붙일 때 찾는 거리 (m)</summary>
        const float PassSample = 3f;

        /// <summary>이만큼은 달려가도 파티보다 먼저 닿는 것으로 봄 (m)</summary>
        const float PassRun = 30f;

        /// <summary>가는 쪽에서 1도 벗어난 길목을 이만큼 먼 것처럼 침 (m)</summary>
        const float PassAngleCost = 0.5f;

        /// <summary>마법사에게 보이는 길목을 이만큼 먼 것처럼 침 (m)</summary>
        const float PassShownCost = 8f;

        /// <summary>숨은 몸 사이의 거리 (m)</summary>
        const float HideSpacing = 2.2f;

        /// <summary>길목을 찾는 쪽 (도. 파티가 가는 쪽이 0)</summary>
        static readonly float[] PassAngles = { 0f, 8f, -8f, 16f, -16f, 25f, -25f, 40f, -40f };

        /// <summary>둘레의 동료 (다시 씀)</summary>
        readonly List<EnemyController> _mates = new();

        /// <summary>본 사람과 함께 있는 파티 (다시 씀)</summary>
        readonly List<FieldUnitController> _people = new();

        /// <summary>사는 자리에 파티를 알림 (알린 몸, 거기 있는 조를 다 부르는지. 아니면 한 조만)</summary>
        public event Action<EnemyController, bool> Alarmed;

        /// <summary>사냥꾼이 파티의 발자국을 찾음 (찾은 몸)</summary>
        public event Action<EnemyController> TrailFound;

        #region Plot - 파티를 먼저 봄: 둘레의 동료를 다 세어 그 사람과 함께 있는 파티와 견주고, 꾀 하나를 함께 하기로 함. 벌써 싸우는 동료가 있으면 같이 싸움
        /// <param name="spotter">먼저 본 몸</param>
        /// <param name="seen">본 사람</param>
        public void Plot(EnemyController spotter, FieldUnitController seen)
        {
            FindMates(spotter, PlotDistance);
            if (_mates.Exists(IsFightingMate))
            {
                spotter.Spot(seen);
                return;
            }
            FindInRadius(FieldTeam.Party, seen.transform.position, PeopleDistance, _people);
            // 고른 꾀, 숨을 길목
            WildScheme scheme = GimmickCalculator.PickScheme(_mates.Count, _people.Count);
            Vector3 pass = scheme == WildScheme.Ambush ? FindPass(spotter, seen) : spotter.transform.position;
            for (int i = 0; i < _mates.Count; i++) _mates[i].Plan(scheme, seen, Sample(pass + HerdCalculator.Spot(i, HideSpacing, 0f)));
        }
        #endregion

        #region IsFightingMate - 그 동료가 꾀 없이 파티를 알아챈 중인지 (싸우거나 달아나는 중)
        /// <param name="mate">동료</param>
        static bool IsFightingMate(EnemyController mate) => mate.Noticed != null && mate.Scheme == WildScheme.None;
        #endregion

        #region Reveal - 들킴: 둘레에서 꾀를 부리던 동료가 다 같이 싸움
        /// <param name="member">들킨 몸</param>
        public void Reveal(EnemyController member)
        {
            FindMates(member, CallDistance);
            foreach (EnemyController mate in _mates) mate.Attack();
        }
        #endregion

        #region Rouse - 뿔나팔을 다 붊: 소리가 들리는 동료가 (쉬던 몸까지) 다 그 사람에게 덤빔
        /// <param name="caller">뿔나팔을 분 몸</param>
        /// <param name="target">덤빌 사람</param>
        public void Rouse(EnemyController caller, FieldUnitController target)
        {
            FindMates(caller, CallDistance);
            foreach (EnemyController mate in _mates)
            {
                mate.Attack();
                mate.Wake(target);
            }
        }
        #endregion

        #region HasOtherPackCome - 같은 자리의 다른 조가 벌써 가까이에서 싸우고 있는지 (더 부를 것이 없음)
        /// <param name="member">부르려는 몸</param>
        public bool HasOtherPackCome(EnemyController member)
        {
            FindMates(member, CallDistance);
            foreach (EnemyController mate in _mates)
                if (mate.Pack != member.Pack && mate.Noticed != null) return true;
            return false;
        }
        #endregion

        #region ReportAlarm - 사는 자리에 파티를 알림 (굴에 닿은 고블린, 야영지를 부른 오크)
        /// <param name="caller">알린 몸</param>
        /// <param name="all">거기 있는 조를 다 부르는지 (아니면 한 조만)</param>
        public void ReportAlarm(EnemyController caller, bool all) => Alarmed?.Invoke(caller, all);
        #endregion

        #region ReportTrail - 파티의 발자국을 찾아 살핌
        /// <param name="tracker">찾은 몸</param>
        public void ReportTrail(EnemyController tracker) => TrailFound?.Invoke(tracker);
        #endregion

        #region FindMates - 그 몸 둘레에 있는 같은 자리의 산 몬스터를 _mates에 담음 (조가 달라도. 그 몸도 넣음)
        /// <param name="member">그 몸</param>
        /// <param name="radius">반지름 (m)</param>
        void FindMates(EnemyController member, float radius)
        {
            _mates.Clear();
            // 그 몸 자리
            Vector3 center = member.transform.position;
            foreach (EnemyController enemy in _enemies)
            {
                if (enemy == null || !enemy.Unit.IsAlive || enemy.SpawnKey != member.SpawnKey || !SameLevel(enemy.transform.position, center)) continue;
                if (enemy.DistanceTo(center) <= radius) _mates.Add(enemy);
            }
        }
        #endregion

        #region FindPass - 숨을 길목: 파티가 가는 쪽 앞에서, 먼저 달려가 닿을 수 있고, 마법사에게 안 보이고, 가는 쪽에서 덜 벗어난 곳. 없으면 지금 자리
        /// <param name="spotter">먼저 본 몸</param>
        /// <param name="seen">본 사람</param>
        Vector3 FindPass(EnemyController spotter, FieldUnitController seen)
        {
            // 본 사람 자리, 파티가 가는 쪽, 마법사 눈
            Vector3 from = seen.transform.position;
            Vector3 ahead = Heading;
            Vector3 eye = Player.AimPoint;
            // 고른 길목과 그 값 (작을수록 나음)
            Vector3 best = spotter.transform.position;
            float bestCost = float.MaxValue;
            foreach (float angle in PassAngles)
            {
                if (!NavMesh.SamplePosition(GroundAt(from + Quaternion.AngleAxis(angle, Vector3.up) * ahead * PassDistance), out NavMeshHit hit, PassSample, NavMesh.AllAreas)) continue;
                // 그 길목의 값 (파티보다 늦는 만큼, 벗어난 만큼, 보이면 더)
                float cost = Mathf.Max(0f, spotter.FlatDistance(hit.position) - PassRun) + Mathf.Abs(angle) * PassAngleCost + (IsBlocked(eye, hit.position + Vector3.up) ? 0f : PassShownCost);
                if (cost >= bestCost) continue;
                best = hit.position;
                bestCost = cost;
            }
            return best;
        }
        #endregion
    }
}
