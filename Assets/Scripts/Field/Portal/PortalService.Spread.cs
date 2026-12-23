using UnityEngine;

namespace Mage
{
    // 번짐: 날마다 넓어지는 차원문 둘레 땅. 그날 크기를 번짐 표지에 넣고, 바닥이 그만큼 물들게 셰이더에 알림
    public sealed partial class PortalService
    {
        /// <summary>셰이더가 읽는 번짐 수 (Land.hlsl의 _PortalSpreads와 같음)</summary>
        const int ShownSpreads = 4;

        /// <summary>셰이더에 알리는 이름</summary>
        static readonly int SpreadsId = Shader.PropertyToID("_PortalSpreads");

        /// <summary>셰이더에 알리는 값 (자리의 x·z, 반지름, 겉모습. 없는 칸은 반지름 0)</summary>
        readonly Vector4[] _shown = new Vector4[ShownSpreads];

        #region Spread - 그날의 번짐 크기를 표지에 넣고 셰이더에 알림 (차원문을 놓은 뒤, 날이 바뀔 때). 번짐이 없는 표지는 건너뜀
        /// <param name="day">며칠째인지</param>
        public void Spread(int day)
        {
            // 오늘 반지름, 채운 칸 수
            float radius = PortalSpreadCalculator.Radius(day);
            int count = 0;
            foreach (PortalView portal in _portals)
            {
                if (portal == null || portal.Spread == null || count >= ShownSpreads) continue;
                portal.Spread.SetRadius(radius);
                // 번짐 가운데
                Vector3 center = portal.Spread.transform.position;
                _shown[count++] = new Vector4(center.x, center.z, radius, portal.Spread.Look);
            }
            Shader.SetGlobalVectorArray(SpreadsId, _shown);
        }
        #endregion
    }
}
