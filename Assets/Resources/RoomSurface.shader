Shader "Paw Path/Room finish"
{
    Properties
    {
        _Paper("Wallpaper", 2D) = "black" {}
        _MainTex("Model", 2D) = "white" {}
        _Tint("Model tint", Color) = (1,1,1,1)
        _Shell("Paint", Color) = (1,1,1,1)
        _Trim("Edging", Color) = (1,1,1,1)
        _Back("Recess", Color) = (1,1,1,1)
        _Style("Finish", Float) = 0
        _Room("Floor, rise, lamp X and ceiling", Vector) = (0,0,1.8,3.72)
        _Middle("Centre", Float) = 1.8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Paper);
            SAMPLER(sampler_Paper);
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Shell, _Trim, _Back, _Tint;
                float4 _Room;
                float _Style, _Middle;
            CBUFFER_END
            struct Varyings { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float2 uv : TEXCOORD2; };
            Varyings vert(float3 positionOS:POSITION, float3 normalOS:NORMAL, float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.uv = uv;
                o.world = TransformObjectToWorld(positionOS);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(normalOS);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                if (_Style > 11.5) return half4(.69 + .31*_Trim.rgb,1);
                if (_Style > 10.5) return half4(_Back.rgb*.58,1);
                if (_Style > 8.5)
                {
                    half3 albedo = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb * _Tint.rgb;
                    half3 n = normalize(i.normal);
                    half key = saturate(dot(n,half3(.46,.67,-.58))*.64+.49);
                    if (_Style < 9.5)
                    {
                        // Wash decorative props into the colour of the recess. Preserve
                        // their form while keeping even white appliances behind the action.
                        half3 paint = albedo * (.39+.61*key);
                        half3 dye = lerp(_Back.rgb,paint,.135);
                        return half4(dye * (.62+.51*key),1);
                    }

                    // Follow the camera with a soft bounce and a warm edge on the fur.
                    half rim = 1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.world)));
                    half3 fur = albedo * (half3(.54,.48,.54) + half3(.96,.91,.84)*key);
                    half3 edge = half3(1,.81,.46) * rim*rim*rim;
                    return half4(fur + edge*.74,1);
                }
                float x = i.world.x - _Middle;
                float y = i.world.y - _Room.x;
                float side = 2.8 - abs(x);
                half3 base = _Shell.rgb;
                if (_Style < .5)
                {
                    // Quiet wallpaper and a soft pool of light under each pendant.
                    float motif = SAMPLE_TEXTURE2D(_Paper,sampler_Paper,float2(x,i.world.y)*.39).r;
                    half3 col = _Back.rgb * (.97 + .13*saturate(1-abs(x)/3) - motif*.095);
                    float drop = _Room.w-.65-y;
                    float beam = saturate(1-abs(i.world.x-_Room.z)/max(.18,.27+drop*.48));
                    beam = smoothstep(.0,.77,beam)*saturate(1-drop*.48)*smoothstep(-.10,.03,drop);
                    col += half3(.13,.096,.056)*beam*beam;
                    col *= (.62+.38*smoothstep(0,.52,side)) * (.72+.28*smoothstep(.0,.66,min(y,_Room.w+.38-y)));
                    return half4(col,1);
                }
                if (_Style < 1.5)
                {
                    clip(side + .001);
                    // Floor caps, bright playable edge and shadowed fascia.
                    float lip = .006 + x*_Room.y - y;
                    float highlight = 1-smoothstep(.028,.050,lip);
                    float top = saturate(i.normal.y);
                    half3 cap = lerp(base,_Trim.rgb,.43+.26*saturate(1-i.world.z*.45));
                    half3 face = lerp(base*1.16,base*.50,smoothstep(0,.38,lip));
                    face = lerp(face,_Trim.rgb,highlight);
                    face *= 1-.37*smoothstep(.295,.32,lip);
                    return half4(lerp(face,cap,top),1);
                }
                if (_Style < 2.5)
                {
                    float edge = max(0,-side);
                    half3 face = lerp(base,base*.88,smoothstep(.14,.81,edge));
                    face = lerp(face,_Trim.rgb,1-smoothstep(.01,.023,edge));
                    return half4(face,1);
                }
                if (_Style < 3.5)
                {
                    // Frosted, backlit glazing with a narrow diagonal reflection.
                    float stripe = frac((x-.45*i.world.y)*1.53);
                    half3 c = lerp(_Back.rgb, _Trim.rgb,.13);
                    return half4(c + (.026 * (1-smoothstep(.02,.12,abs(stripe-.4)))),1);
                }
                if (_Style < 4.5) return half4(.61,.49,.34,1);
                if (_Style < 5.5) return half4((_Trim.rgb*.62 + .38)*(.82+.18*saturate(-i.normal.z+i.normal.y)),1);
                if (_Style < 6.5) return half4(base*.95,1);
                if (_Style < 7.5) return half4(_Back.rgb*.68,1);
                return half4(lerp(base*.31,base*1.25,saturate(dot(i.normal,half3(.41,.53,-.69)))),1);
            }
            ENDHLSL
        }
    }
}
