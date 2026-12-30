// Shared by everything in the hall that burns or is molten. ForgeLife sets the globals.
#ifndef FORGE_FIRE_INCLUDED
#define FORGE_FIRE_INCLUDED

// 0 is a burning forge and 1 a dead one. In between, everything near the hearth burns and the rest is still cold.
float _ForgeCold;
// Rises for a moment when the bellows blow.
float _ForgeBreath;

// 1 where the forge burns, 0 where it is cold.
half ForgeHeat(float3 position)
{
    float distance = length(position.xz - float2(0, 110));
    return smoothstep(0, 1, (lerp(330, -30, _ForgeCold) - distance) / 24);
}
#endif
