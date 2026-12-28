using UnityEngine;

namespace Mage
{
    // 변이한 지역: 문마다 열린 후보 자리의 모양을 고르고, 바닥이 그 모양대로 물들게 셰이더에 알림. 크기와 모양은 판 내내 그대로
    public sealed partial class PortalService
    {
        /// <summary>셰이더가 읽는 변이한 지역 수 (Land.hlsl의 _MutatedAreas와 같음)</summary>
        const int ShownAreas = 4;

        /// <summary>셰이더 값: 변이한 지역마다 문의 x·z, 크기, 모양이 몇째 장인지</summary>
        static readonly int AreasId = Shader.PropertyToID("_MutatedAreas");

        /// <summary>셰이더 값: 재어 둔 모양</summary>
        static readonly int ShapesId = Shader.PropertyToID("_MutatedAreaShapes");

        /// <summary>셰이더 값: 모양 한 장의 너비 (m), 적힌 값 1이 몇 m인지</summary>
        static readonly int ScaleId = Shader.PropertyToID("_MutatedAreaScale");

        /// <summary>셰이더에 알리는 변이한 지역 (없는 칸은 크기 0)</summary>
        readonly Vector4[] _shown = new Vector4[ShownAreas];

        #region ShowAreas - 놓인 문마다의 변이한 지역을 셰이더에 알림 (재어 둔 모양이 없는 문은 건너뜀)
        void ShowAreas()
        {
            // 채운 칸 수
            int count = 0;
            foreach (PortalView portal in _portals)
            {
                if (portal == null || portal.Area == null || portal.Area.Shapes == null || count >= ShownAreas) continue;
                // 문 자리
                Vector3 door = portal.Area.transform.position;
                _shown[count++] = new Vector4(door.x, door.z, portal.Area.Size, portal.Area.Shape);
                Shader.SetGlobalTexture(ShapesId, portal.Area.Shapes);
            }
            Shader.SetGlobalVector(ScaleId, new Vector4(MutatedAreaCalculator.Side * MutatedAreaCalculator.CellSize, ushort.MaxValue * MutatedAreaCalculator.Unit));
            Shader.SetGlobalVectorArray(AreasId, _shown);
        }
        #endregion
    }
}
