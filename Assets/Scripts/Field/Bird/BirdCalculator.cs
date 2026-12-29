using UnityEngine;

namespace Mage
{
    /// <summary>새가 나는 길 계산 (순수 함수. 새마다 길을 식으로 정해서 따로 생각하지 않음): 놀라 흩어지기, 한곳 위를 맴돌기, 시체에 모이는 까마귀 수</summary>
    public static class BirdCalculator
    {
        /// <summary>날아가기 시작해서 없어질 때까지 (초), 그 끝에서 작아지는 시간 (초)</summary>
        public const float LeaveSeconds = 10f;
        public const float FadeSeconds = 1.5f;

        /// <summary>흩어져 날아가는 속도와 떠오르는 속도 (m/s)</summary>
        const float LeaveSpeed = 8.5f;
        const float RiseSpeed = 4f;

        /// <summary>새마다 빠르기가 다른 폭 (비율)</summary>
        const float PaceSpread = 0.3f;

        /// <summary>새마다 날아가는 쪽이 벌어진 각도 (도, 한쪽)</summary>
        const float LeaveAngle = 55f;

        /// <summary>새마다 고르게 흩는 수 (황금비의 소수점 아래)</summary>
        const float Golden = 0.618034f;

        /// <summary>맴도는 반지름이 새마다 줄어드는 폭 (비율), 높이가 다른 폭 (m)</summary>
        const float RingSpread = 0.45f;
        const float RingRise = 5f;

        /// <summary>이보다 멀면 겉보기 크기가 더 안 작아짐 (m), 가장 크게 부풀린 크기 (배)</summary>
        const float FullDistance = 70f;
        const float MostSize = 4f;

        /// <summary>맴도는 떼의 높이: 파티까지의 거리에 곱하는 비율, 가장 낮은 높이와 가장 높은 높이 (m, 임시. 가장 낮을 때 주문이 닿음)</summary>
        const float CircleRise = 0.3f;
        const float LowCircle = 18f;
        public const float HighCircle = 90f;

        /// <summary>떨어진 물건이나 묶인 모험가 위에 모이는 까마귀 (임시)</summary>
        public const int GoodsCrows = 6;

        /// <summary>시체 하나에 하루마다 모이는 까마귀, 가장 많이 모이는 날수</summary>
        const int CrowsPerDay = 3;
        const int CrowDays = 3;

        /// <summary>이보다 작은 몸의 시체에는 까마귀가 안 모임 (몸 크기 배율. 토끼, 새끼 멧돼지)</summary>
        const float SmallBody = 0.5f;

        #region Share - 새마다 다른 값 (0 이상 1 미만. 번호가 달라도 고르게 흩어짐)
        /// <param name="index">몇 번째 새인지</param>
        public static float Share(int index) => Mathf.Repeat(index * Golden, 1f);
        #endregion

        #region Pace - 새마다 다른 빠르기 배율
        /// <param name="index">몇 번째 새인지</param>
        public static float Pace(int index) => 1f + PaceSpread * (Share(index) * 2f - 1f);
        #endregion

        #region LeaveWay - 놀란 새가 날아가는 쪽 (놀라게 한 것의 반대쪽에서 새마다 벌어짐)
        /// <param name="away">놀라게 한 것의 반대쪽 (평면, 길이 1)</param>
        /// <param name="index">몇 번째 새인지</param>
        public static Vector3 LeaveWay(Vector3 away, int index) => Quaternion.AngleAxis((Share(index) * 2f - 1f) * LeaveAngle, Vector3.up) * away;
        #endregion

        #region LeavePoint - 날아오른 자리에서 지금까지 간 만큼 (빠른 새는 낮게 멀리, 느린 새는 높이 떠오름)
        /// <param name="way">날아가는 쪽 (평면, 길이 1)</param>
        /// <param name="pace">빠르기 배율</param>
        /// <param name="seconds">날아오른 지 지난 시간 (초)</param>
        public static Vector3 LeavePoint(Vector3 way, float pace, float seconds) => way * (LeaveSpeed * pace * seconds) + Vector3.up * (RiseSpeed * (2f - pace) * seconds);
        #endregion

        #region Orbit - 한곳 위를 맴도는 새의 자리 (가운데에서. 새마다 반지름과 높이와 빠르기가 조금씩 다름)
        /// <param name="index">몇 번째 새인지</param>
        /// <param name="seconds">흐른 시간 (초)</param>
        /// <param name="radius">가장 바깥 새의 반지름 (m)</param>
        /// <param name="speed">나는 속도 (m/s)</param>
        public static Vector3 Orbit(int index, float seconds, float radius, float speed)
        {
            // 이 새의 반지름 (m), 돈 각도 (도)
            float ring = radius * (1f - RingSpread * Share(index * 3 + 1));
            float turn = 360f * Share(index) + speed * Pace(index) / ring * Mathf.Rad2Deg * seconds;
            return Quaternion.AngleAxis(turn, Vector3.up) * Vector3.forward * ring + Vector3.up * (RingRise * (Share(index * 2 + 1) - 0.5f) + Mathf.Sin(seconds * 0.7f + index * 2.4f));
        }
        #endregion

        #region FarSize - 멀리서도 떼가 보이게 부풀린 크기 (배. 까마귀와 박쥐. 70m 안이면 제 크기)
        /// <param name="distance">파티까지 (m)</param>
        public static float FarSize(float distance) => Mathf.Clamp(distance / FullDistance, 1f, MostSize);
        #endregion

        #region CircleHeight - 한곳 위를 맴도는 떼의 높이 (m. 까마귀와 저녁 박쥐. 멀수록 높이 떠서 언덕과 벼랑 너머로 보이고, 다가가면 주문이 닿게 내려옴)
        /// <param name="distance">파티까지 (m)</param>
        public static float CircleHeight(float distance) => Mathf.Clamp(distance * CircleRise, LowCircle, HighCircle);
        #endregion

        #region Crows - 시체에 모이는 까마귀 (첫날 셋, 이틀째 여섯, 사흘째부터 아홉. 토끼만 한 시체에는 안 모임)
        /// <param name="size">시체의 몸 크기 배율</param>
        /// <param name="days">쓰러진 날부터 지난 날</param>
        public static int Crows(float size, int days) => size < SmallBody ? 0 : CrowsPerDay * Mathf.Clamp(days + 1, 1, CrowDays);
        #endregion
    }
}
