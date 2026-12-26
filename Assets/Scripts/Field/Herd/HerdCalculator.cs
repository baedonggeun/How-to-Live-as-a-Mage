using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    /// <summary>무리 계산 (순수 함수): 몇 마리를 어떤 몬스터로 나눌지, 누가 한 조인지, 조마다 무슨 일을 맡을지, 어디에 설지, 그 땅에 서도 되는지</summary>
    public static class HerdCalculator
    {
        /// <summary>다음 자리로 도는 각도 (도). 해바라기 씨처럼 서서 겹치지 않고 고르게 퍼짐</summary>
        const float GoldenAngle = 137.50776f;

        /// <summary>자리와 높이가 이만큼 달라도 같은 땅 (m)</summary>
        const float FreeDrop = 1.5f;

        /// <summary>멀어질수록 더 봐주는 높이 차이 (거리에 곱함. 걸을 수 있는 비탈)</summary>
        const float DropSlope = 0.7f;

        /// <summary>걸을 수 있는 땅에 맞추느라 이만큼 옆으로 가도 됨 (m)</summary>
        const float FreeShift = 1.5f;

        /// <summary>멀어질수록 더 봐주는 옆으로 간 거리 (거리에 곱함)</summary>
        const float ShiftSlope = 0.25f;

        #region Compose - 그 무리를 몬스터로 나눔: 우두머리와 몇 마리마다 하나인 것부터 채우고, 나머지는 남는 수를 채우는 몬스터 (다 더하면 늘 사는 수)
        /// <param name="roles">무리를 이루는 몬스터</param>
        /// <param name="habitat">무리의 지금 모습</param>
        /// <param name="into">나눈 것 (먼저 비움)</param>
        public static void Compose(IReadOnlyList<HerdRoleEntry> roles, HabitatSpec habitat, ICollection<HerdRoleEntry> into)
        {
            if (roles == null) throw new ArgumentNullException(nameof(roles));
            if (into == null) throw new ArgumentNullException(nameof(into));
            into.Clear();
            // 남는 수를 채우는 몬스터
            HerdRoleEntry rest = null;
            foreach (HerdRoleEntry role in roles)
            {
                if (role.IsRest) rest = role;
                for (int i = role.CountIn(habitat); i > 0 && into.Count < habitat.Count; i--) into.Add(role);
            }
            while (rest != null && into.Count < habitat.Count) into.Add(rest);
        }
        #endregion

        #region Arrange - 나눈 몬스터를 조로 묶음: 우두머리가 있으면 첫 조는 우두머리와 남는 수를 채우는 몬스터 한 조. 나머지는 카드를 돌리듯 조마다 하나씩 나눠 조마다 고르게 섞임
        /// <param name="members">나눈 몬스터</param>
        /// <param name="size">한 조의 수 (0이면 다 한 조, 1이면 저마다 따로)</param>
        /// <param name="least">수가 적어도 이만큼의 조로 나눔 (한 조에 둘은 있게. 0이면 안 나눔)</param>
        /// <param name="into">조를 정한 것 (먼저 비움. 조 차례)</param>
        public static void Arrange(IReadOnlyList<HerdRoleEntry> members, int size, int least, ICollection<HerdSlotSpec> into)
        {
            if (members == null) throw new ArgumentNullException(nameof(members));
            if (into == null) throw new ArgumentNullException(nameof(into));
            into.Clear();
            if (size <= 1)
            {
                foreach (HerdRoleEntry member in members) into.Add(new HerdSlotSpec(member, size == 0 ? 0 : into.Count));
                return;
            }
            // 우두머리의 조가 있으면 1, 우두머리 곁에 더 설 수, 나머지
            int first = members.Count > 0 && members[0].IsLeader ? 1 : 0;
            int guards = first * size;
            var others = new List<HerdRoleEntry>();
            foreach (HerdRoleEntry member in members)
            {
                if (member.IsLeader || (member.IsRest && guards-- > 0)) into.Add(new HerdSlotSpec(member, 0));
                else others.Add(member);
            }
            // 나머지로 만들 조의 수
            int packs = Mathf.Max((others.Count + size - 1) / size, Mathf.Min(least, others.Count / 2));
            for (int pack = 0; pack < packs; pack++)
                for (int i = pack; i < others.Count; i += packs) into.Add(new HerdSlotSpec(others[i], first + pack));
        }
        #endregion

        #region Assign - 조마다 맡을 일을 정함: 일을 차례로 돌려 맡을 조의 수를 고르게 나눈 다음, 이끄는 몬스터가 있는 일은 그 몬스터가 많이 든 조부터 맡음 (같으면 뒤의 조). 우두머리의 조는 늘 사는 자리에 있어서 첫째 일을 맡은 것으로 치고 비워 둠
        /// <param name="slots">조를 정한 몬스터 (조 차례)</param>
        /// <param name="duties">맡을 일 (비었으면 다 비워 둠)</param>
        /// <param name="into">조마다 맡은 일 (먼저 비움. 맡은 일이 없으면 null)</param>
        public static void Assign(IReadOnlyList<HerdSlotSpec> slots, IReadOnlyList<DutyEntry> duties, IList<DutyEntry> into)
        {
            if (slots == null) throw new ArgumentNullException(nameof(slots));
            if (duties == null) throw new ArgumentNullException(nameof(duties));
            if (into == null) throw new ArgumentNullException(nameof(into));
            into.Clear();
            // 조의 수
            int packs = slots.Count > 0 ? slots[slots.Count - 1].Pack + 1 : 0;
            for (int pack = 0; pack < packs; pack++) into.Add(null);
            if (packs == 0 || duties.Count == 0) return;
            // 일을 맡을 첫 조, 일마다 맡을 조의 수
            int first = slots[0].Role.IsLeader ? 1 : 0;
            var shares = new int[duties.Count];
            for (int pack = first; pack < packs; pack++) shares[pack % duties.Count]++;
            for (int duty = 0; duty < duties.Count; duty++)
                for (; duties[duty].Lead != null && shares[duty] > 0; shares[duty]--)
                {
                    // 이끄는 몬스터가 가장 많이 든, 아직 일이 없는 조
                    int best = -1;
                    int most = -1;
                    for (int pack = first; pack < packs; pack++)
                    {
                        if (into[pack] != null) continue;
                        // 이 조에 든 이끄는 몬스터의 수
                        int leads = 0;
                        foreach (HerdSlotSpec slot in slots)
                            if (slot.Pack == pack && slot.Role.Monster == duties[duty].Lead) leads++;
                        if (leads < most) continue;
                        best = pack;
                        most = leads;
                    }
                    into[best] = duties[duty];
                }
            // 남은 일
            int next = 0;
            for (int pack = first; pack < packs; pack++)
            {
                if (into[pack] != null) continue;
                while (shares[next] == 0) next++;
                shares[next]--;
                into[pack] = duties[next];
            }
        }
        #endregion

        #region Spot - 가운데에서 몇 번째가 설 자리까지 (평면. 0번은 가운데)
        /// <param name="index">몇 번째인지</param>
        /// <param name="spacing">서로 떨어져 서는 거리 (m)</param>
        /// <param name="turn">무리를 통째로 돌리는 각도 (도)</param>
        public static Vector3 Spot(int index, float spacing, float turn) => Quaternion.Euler(0f, turn + index * GoldenAngle, 0f) * Vector3.forward * (spacing * Mathf.Sqrt(index));
        #endregion

        #region Fits - 찾은 땅이 서려던 자리로 쓸 만한지 (너무 높거나 낮지 않고, 옆으로 너무 안 밀렸는지)
        /// <param name="center">무리의 가운데</param>
        /// <param name="wanted">서려던 자리</param>
        /// <param name="ground">찾은 땅</param>
        public static bool Fits(Vector3 center, Vector3 wanted, Vector3 ground)
        {
            // 가운데에서 얼마나 먼지, 옆으로 밀린 만큼
            float distance = FlatDistance(center, wanted);
            return Mathf.Abs(ground.y - center.y) <= FreeDrop + DropSlope * distance && FlatDistance(wanted, ground) <= FreeShift + ShiftSlope * distance;
        }
        #endregion

        #region FlatDistance - 두 곳 사이 평면 거리 (m)
        /// <param name="a">한 곳</param>
        /// <param name="b">다른 곳</param>
        public static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
        #endregion
    }
}
