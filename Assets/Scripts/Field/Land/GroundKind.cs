namespace Mage
{
    /// <summary>섬 바닥 종류 (땅 지도 파일의 번호와 같음)</summary>
    public enum GroundKind
    {
        /// <summary>단단한 땅</summary>
        Solid = 0,

        /// <summary>진흙 (느려짐)</summary>
        Mud = 1,

        /// <summary>뜨거운 땅 (화상)</summary>
        Hot = 2,

        /// <summary>깊은 물 (막힘)</summary>
        DeepWater = 3,

        /// <summary>용암 (막힘)</summary>
        Lava = 4,

        /// <summary>얕은 물 (걸어서 건넘)</summary>
        ShallowWater = 5,
    }
}
