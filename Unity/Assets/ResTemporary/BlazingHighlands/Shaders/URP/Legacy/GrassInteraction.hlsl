// GrassInteraction.hlsl
// 玩家/角色压草：由 GrassInteractor.cs 每帧写入全局数组。
// 放在与 Grass_01.shader 同一目录下。
#ifndef GRASS_INTERACTION_INCLUDED
#define GRASS_INTERACTION_INCLUDED

#define GRASS_MAX_INTERACTORS 8

// 全局变量（不在 UnityPerMaterial 中，不影响 SRP Batcher）
// xyz = 交互点世界坐标（脚底），w = 影响半径（米）
float4 _GrassInteractors[GRASS_MAX_INTERACTORS];
float  _GrassInteractorCount;

// 返回世界空间偏移（未乘高度遮罩），strength = 0~1 的最大受压程度
float3 GrassInteractionOffsetWS(float3 positionWS, out float strength)
{
    float2 push = 0;
    strength = 0;

    int count = min((int)_GrassInteractorCount, GRASS_MAX_INTERACTORS);

    [loop]
    for (int i = 0; i < count; i++)
    {
        float4 it = _GrassInteractors[i];
        float  radius = max(it.w, 1e-3);
        float3 d = positionWS - it.xyz;

        float dist = length(d.xz);
        float f = saturate(1.0 - dist / radius);
        f = f * f * (3.0 - 2.0 * f);              // smoothstep 衰减

        // 交互点高于草（跳起来）时逐渐失效：脚底高出顶点超过 radius 则为 0
        f *= saturate(1.0 + d.y / radius);

        float2 dir = dist > 1e-4 ? d.xz / dist : float2(0, 0);
        push += dir * f;
        strength = max(strength, f);
    }

    // 多个交互点叠加时，水平推力不超过 1
    float len = length(push);
    if (len > 1.0)
        push /= len;

    return float3(push.x * _InteractionPush,
                  -strength * _InteractionFlatten,
                  push.y * _InteractionPush);
}

// windOffsetOS: 原有风动偏移（物体空间）
// positionWS:   未偏移的顶点世界坐标
// heightMask:   顶点色 R（根部 0，尖端 1）
float3 ApplyGrassInteraction(float3 windOffsetOS, float3 positionWS, float heightMask)
{
    float strength;
    float3 offsetWS = GrassInteractionOffsetWS(positionWS, strength) * heightMask;

    // 世界空间偏移 -> 物体空间（不归一化，保留缩放），与原风动偏移叠加
    float3 offsetOS = TransformWorldToObjectDir(offsetWS, false);

    // 被压住的草减弱风动
    return windOffsetOS * (1.0 - strength * _InteractionWindDamp) + offsetOS;
}

#endif // GRASS_INTERACTION_INCLUDED
