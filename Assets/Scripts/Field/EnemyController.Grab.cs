using UnityEngine;

namespace Mage
{
    // 잡기: 사람 하나를 잡아 몸의 한 자리에 붙이고 놓음. 잡은 뒤로 크게 다쳤는지도 셈 (기믹이 시키고 물음). 기믹이 끝나거나 다른 기믹으로 넘어가거나 쓰러지거나 치워지면 저절로 놓음 (잡은 채로 다른 기믹도 하는 종은 쓰러지거나 치워질 때만)
    public sealed partial class EnemyController
    {
        /// <summary>잡은 뒤로 이만큼 잃으면 크게 다친 것 (최대 체력 대비)</summary>
        const float WoundedRatio = 1f / 3f;

        /// <summary>잡은 사람이 자리에서 이보다 멀면 다른 데로 옮겨진 것 (m. 순간이동, 파티 옮기기)</summary>
        const float LostDistance = 4f;

        /// <summary>놓을 때 몸 앞에 띄우는 거리 (m, 두 몸 반지름 밖)</summary>
        const float SetDownGap = 0.3f;

        /// <summary>잡을 때의 체력</summary>
        float _hpWhenGrabbed;

        /// <summary>잡은 채로 다른 기믹도 하는지 (슬라임 퀸. 잡을 때 정함)</summary>
        bool _carries;

        /// <summary>잡고 있는 사람 (없으면 null)</summary>
        public FieldUnitController Held { get; private set; }

        /// <summary>사람을 잡은 뒤로 크게 다쳤는지 (누가 무엇으로 다치게 했든 같음)</summary>
        public bool IsWounded => Held != null && _hpWhenGrabbed - _unit.Hp >= _unit.MaxHp * WoundedRatio;

        #region Grab - 그 사람을 잡아 몸의 그 자리에 붙임 (이미 잡고 있거나 그 사람이 벌써 잡혀 있으면 안 잡음). 잡았으면 true
        /// <param name="person">잡을 사람</param>
        /// <param name="seat">붙일 자리 (이 몸의 한 곳)</param>
        /// <param name="inside">몸속에 가두는지 (삼키기). 아니면 발에 매달고 감</param>
        /// <param name="carries">잡은 채로 다른 기믹도 하는지. 켜면 그 사람을 놓을 때는 기믹이 LetGo를 불러야 함</param>
        public bool Grab(FieldUnitController person, Transform seat, bool inside = true, bool carries = false)
        {
            if (Held != null || person == null || !person.Hold(_unit, seat, inside)) return false;
            Held = person;
            _carries = carries;
            _hpWhenGrabbed = _unit.Hp;
            return true;
        }
        #endregion

        #region StillHolds - 아직 그 사람을 잡고 있는지. 그 사람이 쓰러졌거나 다른 데로 옮겨졌으면 놓고 false
        public bool StillHolds()
        {
            // 잡고 있던 사람 (치워졌으면 null)
            FieldUnitController person = Held;
            if (person != null && person.Holder == _unit)
            {
                if (person.IsHeld && (person.transform.position - person.Seat.position).sqrMagnitude <= LostDistance * LostDistance) return true;
                Held = null;
                person.Free(person.transform.position);
            }
            Held = null;
            return false;
        }
        #endregion

        #region LetGo - 잡고 있던 사람을 몸 앞 걸을 수 있는 땅에 내려놓음. 하늘에 떠 있으면 매달린 자리에서 놓쳐서 거기서 떨어짐 (안 잡고 있거나 그 사람이 다른 데로 옮겨졌으면 안 건드림)
        public void LetGo()
        {
            if (!StillHolds()) return;
            // 놓을 사람
            FieldUnitController person = Held;
            Held = null;
            person.Free(IsAloft ? person.transform.position : FieldService.Sample(transform.position + transform.forward * (_unit.Radius + person.Radius + SetDownGap)));
        }
        #endregion
    }
}
