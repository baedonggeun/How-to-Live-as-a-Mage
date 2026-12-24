using System;
using UnityEngine;

namespace Mage
{
    // 떠다니는 것: 맑은 낮에는 꽃가루, 밤에는 반딧불이. 여기서는 몇 알을 어떤 빛으로 그릴지만 정하고, 알마다의 자리와 움직임은 셰이더(Mage/Mote)가 셈해 CPU가 할 일이 없음
    public sealed partial class SkyController
    {
        /// <summary>꽃가루 알 수와 반딧불이 수 (셰이더의 둘레 네모 안에 고르게 흩어짐)</summary>
        const int PollenCount = 260, FlyCount = 190;

        /// <summary>알 하나를 그리는 점 수 (세모 둘)</summary>
        const int MoteCorners = 6;

        /// <summary>화면에 걸리는지 볼 때 쓰는 둘레 (m. 셰이더의 네모보다 넉넉히)</summary>
        const float MoteReach = 60f;

        /// <summary>반딧불이의 빛 (선형. 화면 밝기를 안 곱함)</summary>
        static readonly Vector3 FlyLight = new Vector3(0.62f, 1f, 0.16f) * 3.6f;

        /// <summary>떠다니는 것 셰이더 값: 빛과 나오는 정도, 반딧불이인지, 떠다니는 땅 지도</summary>
        static readonly int MoteLightId = Shader.PropertyToID("_MoteLight"), MoteFlyId = Shader.PropertyToID("_MoteFly"), MoteLandId = Shader.PropertyToID("_MoteLand");

        /// <summary>떠다니는 것 재질 (Mage/Mote. 인스펙터에서만 연결)</summary>
        [SerializeField] Material _moteMaterial;

        /// <summary>떠다니는 것의 세기 (0 = 끔, 1 = 정한 만큼)</summary>
        [SerializeField, Min(0f)] float _moteStrength = 1f;

        /// <summary>떠다니는 땅 지도 (땅 높이 지도와 같은 칸. 흰색 = 떠다님)</summary>
        Texture2D _moteLand;

        /// <summary>꽃가루와 반딧불이의 셰이더 값</summary>
        MaterialPropertyBlock _pollen, _flies;

        #region InitMotes - 땅을 칸마다 훑어 떠다니는 땅 지도를 만듦
        /// <param name="hasMotes">꽃가루와 반딧불이가 떠다니는 땅인지 묻는 함수</param>
        void InitMotes(Func<Vector3, bool> hasMotes)
        {
            if (hasMotes == null) throw new ArgumentNullException(nameof(hasMotes));
            // 칸 수와 칸마다의 값
            int width = _groundMap.width, depth = _groundMap.height;
            var land = new byte[width * depth];
            for (int z = 0; z < depth; z++)
            for (int x = 0; x < width; x++)
                if (hasMotes(new Vector3(_groundCorner.x + (x + 0.5f) * GroundCell, 0f, _groundCorner.y + (z + 0.5f) * GroundCell))) land[z * width + x] = byte.MaxValue;
            _moteLand = new Texture2D(width, depth, TextureFormat.R8, false, true) { name = "MoteLand", wrapMode = TextureWrapMode.Clamp };
            _moteLand.SetPixelData(land, 0);
            _moteLand.Apply(false, true);
            _pollen = MoteBlock(0f);
            _flies = MoteBlock(1f);
        }
        #endregion

        #region MoteBlock - 한 가지의 안 바뀌는 셰이더 값
        /// <param name="fly">1 = 반딧불이, 0 = 꽃가루</param>
        MaterialPropertyBlock MoteBlock(float fly)
        {
            var block = new MaterialPropertyBlock();
            block.SetFloat(MoteFlyId, fly);
            block.SetTexture(MoteLandId, _moteLand);
            return block;
        }
        #endregion

        #region ApplyMotes - 지금 나올 것을 그림. 꽃가루는 햇빛을 받아 빛남
        /// <param name="look">하늘과 빛</param>
        void ApplyMotes(in SkySpec look)
        {
            DrawMotes(_pollen, PollenCount, With(look.LampLight, look.Pollen * _moteStrength));
            DrawMotes(_flies, FlyCount, With(FlyLight, look.Fireflies * _moteStrength));
        }
        #endregion

        #region DrawMotes - 한 가지를 눈 둘레에 그림 (안 나올 때는 안 그림)
        /// <param name="block">그 가지의 셰이더 값</param>
        /// <param name="count">알 수</param>
        /// <param name="light">빛 (rgb), 나오는 정도 (w)</param>
        void DrawMotes(MaterialPropertyBlock block, int count, Vector4 light)
        {
            if (light.w <= 0f) return;
            block.SetVector(MoteLightId, light);
            Graphics.RenderPrimitives(new RenderParams(_moteMaterial) { matProps = block, worldBounds = new Bounds(_eye.position, Vector3.one * MoteReach) }, MeshTopology.Triangles, MoteCorners, count);
        }
        #endregion
    }
}
