Shader "CourseScenery/VertexMountain"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 150
        CGPROGRAM
        #pragma surface surf Lambert nofog finalcolor:MountainHaze
        #pragma target 3.0

        struct Input
        {
            float4 color : COLOR;
            float3 worldPos;
        };

        float StoneHash(float2 cell)
        {
            float3 h = frac(cell.xyx * float3(.1031, .1030, .0973));
            h += dot(h, h.yzx + 33.33);
            return frac((h.x + h.y) * h.z);
        }

        float TerrainNoise(float2 p)
        {
            float2 cell = floor(p);
            float2 f = p - cell;
            f = f * f * (3.0 - 2.0 * f);
            float lo = lerp(StoneHash(cell), StoneHash(cell + float2(1, 0)), f.x);
            float hi = lerp(StoneHash(cell + float2(0, 1)), StoneHash(cell + float2(1, 1)), f.x);
            float pixel = max(length(ddx(p)), length(ddy(p)));
            return (lerp(lo, hi, f.y) - .5) * (1.0 - smoothstep(.3, 1.1, pixel));
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            // Different projections on each scale so no striped or repeating surface pattern.
            float3 p = IN.worldPos;
            float2 q = p.xz + p.y * float2(.49, -.74);
            float2 r = float2(.61 * q.x + .79 * q.y, -.79 * q.x + .61 * q.y);
            float broad = TerrainNoise(q * .013 + float2(5.2, 1.7));
            float outcrops = TerrainNoise(r * .054 + float2(13.9, 3.4));
            float fragments = TerrainNoise(q * .19 + float2(8.7, 27.1));
            float erode = broad * .53 + outcrops * .64 + fragments * .22;

            float3 baseTone = IN.color.rgb;
            float grass = smoothstep(.012, .073, baseTone.g - baseTone.r);
            float exposed = grass * smoothstep(.035, .27, outcrops + broad * .51);
            float3 gravel = float3(.34, .32, .27);
            baseTone = lerp(baseTone, gravel, exposed * .72);
            o.Albedo = saturate(baseTone * (1.0 + erode * lerp(.90, .60, grass)));
            o.Alpha = 1;
        }

        void MountainHaze(Input IN, SurfaceOutput o, inout fixed4 color)
        {
            #ifndef UNITY_PASS_FORWARDADD
                // Leave the rest of the scene's fog unchanged.
                float d = distance(IN.worldPos, _WorldSpaceCameraPos.xyz);
                float haze = 0.16 * (1.0 - exp2(-d / 420.0));
                color.rgb = lerp(color.rgb, unity_FogColor.rgb, haze);
            #endif
        }
        ENDCG
    }
    Fallback "Diffuse"
}
