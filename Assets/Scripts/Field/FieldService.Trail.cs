using System.Collections.Generic;
using UnityEngine;

namespace Mage
{
    // 발자국: 마법사가 4m 걸을 때마다 하나씩 남고 3분 뒤 없어짐. 파티가 가는 쪽도 여기서 앎 (길목에 숨는 무리와 발자국을 쫓는 사냥꾼이 물음)
    public sealed partial class FieldService
    {
        /// <summary>발자국 사이의 거리 (m)</summary>
        const float PrintGap = 4f;

        /// <summary>지난 발자국에서 이보다 멀면 걸어온 게 아님 (m. 던전 드나들기, 순간이동)</summary>
        const float PrintJump = 12f;

        /// <summary>발자국이 남아 있는 시간 (초, 임시)</summary>
        const float PrintSeconds = 180f;

        /// <summary>이만큼 안 걸으면 멈춰 선 것 (초)</summary>
        const float StandSeconds = 5f;

        /// <summary>남은 발자국 (자리, 남긴 때. 오래된 것부터)</summary>
        readonly Queue<(Vector3 At, float Time)> _prints = new(512);

        /// <summary>마지막 발자국 자리</summary>
        Vector3 _printedAt;

        /// <summary>마지막 두 발자국이 이어진 쪽 (평면. 아직 없으면 0)</summary>
        Vector3 _course;

        /// <summary>마지막으로 걸은 때</summary>
        float _steppedAt = float.NegativeInfinity;

        /// <summary>파티가 가는 쪽 (평면). 멈춰 서 있으면 마법사가 보는 쪽</summary>
        Vector3 Heading => _course != Vector3.zero && Time.time - _steppedAt < StandSeconds ? _course : Flat(Player.transform.forward).normalized;

        #region LeavePrint - 마법사가 한 걸음 걸음: 지난 발자국에서 4m 넘게 왔으면 하나를 남기고, 오래된 것을 지움
        /// <param name="at">마법사 자리</param>
        void LeavePrint(Vector3 at)
        {
            _steppedAt = Time.time;
            // 지난 발자국에서 온 쪽과 거리
            Vector3 way = Flat(at - _printedAt);
            float gap = way.magnitude;
            if (gap < PrintGap) return;
            if (gap < PrintJump) _course = way / gap;
            _printedAt = at;
            while (_prints.Count > 0 && Time.time - _prints.Peek().Time > PrintSeconds) _prints.Dequeue();
            _prints.Enqueue((at, Time.time));
        }
        #endregion

        #region FindPrint - 그 거리 안에 남은 발자국 중 가장 새것. 없으면 false
        /// <param name="from">기준점</param>
        /// <param name="radius">보이는 거리 (m)</param>
        /// <param name="at">찾은 발자국 자리</param>
        public bool FindPrint(Vector3 from, float radius, out Vector3 at)
        {
            at = from;
            // 찾았는지
            bool found = false;
            foreach ((Vector3 print, float time) in _prints)
            {
                if (Time.time - time > PrintSeconds || !SameLevel(print, from) || Distance(from, print) > radius) continue;
                at = print;
                found = true;
            }
            return found;
        }
        #endregion
    }
}
