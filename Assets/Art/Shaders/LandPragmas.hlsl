// 섬의 땅·바위가 받는 빛의 갈래 (Ground의 세 셰이더와 Rock이 #include_with_pragmas로 같이 씀). 안 쓰는 갈래(구운 빛, 반사 상자)는 뺌
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
#pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
#pragma multi_compile _ _CLUSTER_LIGHT_LOOP
#pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
#pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
#pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
// 구름 그늘 (조명에 붙인 무늬)
#pragma multi_compile_fragment _ _LIGHT_COOKIES
