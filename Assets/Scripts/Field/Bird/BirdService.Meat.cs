using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 고기: 맞은 새와 박쥐와 독수리가 땅에 떨어지면 주울 수 있게 되고, 파티가 멀어지면 없어짐 (나갔다 오면 안 남음)
    public sealed partial class BirdService
    {
        /// <summary>떨어진 고기에서 이만큼 멀어지면 없어짐 (m, 임시)</summary>
        const float MeatSight = 150f;

        /// <summary>떨어지는 새, 떨어지는 독수리</summary>
        readonly List<BirdController> _falling = new();
        readonly List<EnemyController> _fallingEagles = new();

        /// <summary>땅에 떨어진 고기 지점 → 그 새의 몸</summary>
        readonly Dictionary<InteractPointView, FieldUnitController> _meat = new();

        /// <summary>멀어서 없앨 고기 (다시 씀)</summary>
        readonly List<InteractPointView> _spoiled = new();

        #region Pick - 떨어진 고기 하나를 주움 (몸이 없어짐). 새 고기 지점이 아니거나 벌써 주웠으면 false
        /// <param name="point">주울 지점</param>
        public bool Pick(InteractPointView point)
        {
            if (!_meat.Remove(point, out FieldUnitController body)) return false;
            RemoveBody(body);
            return true;
        }
        #endregion

        #region Drop - 떨어지는 새를 움직이고, 땅에 닿은 것을 주울 수 있게 함 (독수리는 제 몸이 떨어짐)
        /// <param name="dt">프레임 시간 (초)</param>
        void Drop(float dt)
        {
            for (int i = _falling.Count - 1; i >= 0; i--)
            {
                if (!_falling[i].Fall(dt)) continue;
                _meat.Add(_falling[i].Meat, _falling[i].Unit);
                _falling.RemoveAt(i);
            }
            for (int i = _fallingEagles.Count - 1; i >= 0; i--)
            {
                if (_fallingEagles[i].IsAloft) continue;
                // 독수리 몸에 꺼져 있던 고기 지점
                InteractPointView point = _fallingEagles[i].GetComponentInChildren<InteractPointView>(true);
                point.gameObject.SetActive(true);
                _meat.Add(point, _fallingEagles[i].Unit);
                _fallingEagles.RemoveAt(i);
            }
        }
        #endregion

        #region CheckMeat - 멀어진 고기를 없앰
        void CheckMeat()
        {
            _spoiled.Clear();
            foreach (InteractPointView point in _meat.Keys)
                if (HerdCalculator.FlatDistance(point.transform.position, _party) > MeatSight) _spoiled.Add(point);
            foreach (InteractPointView point in _spoiled) Pick(point);
        }
        #endregion

        #region ClearMeat - 떨어지던 것과 떨어진 고기를 다 없앰
        void ClearMeat()
        {
            foreach (BirdController bird in _falling) Remove(bird);
            foreach (EnemyController body in _fallingEagles) RemoveEagle(body);
            foreach (FieldUnitController body in _meat.Values) RemoveBody(body);
            _falling.Clear();
            _fallingEagles.Clear();
            _meat.Clear();
        }
        #endregion

        #region RemoveBody - 떨어진 새의 몸을 없앰
        /// <param name="body">없앨 몸</param>
        void RemoveBody(FieldUnitController body)
        {
            if (body.TryGetComponent(out EnemyController eagle)) RemoveEagle(eagle);
            else Remove(body.GetComponent<BirdController>());
        }
        #endregion
    }
}
