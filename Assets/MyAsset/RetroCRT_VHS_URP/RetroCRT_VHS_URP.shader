Shader "Custom/CRT_VHSEffect"
{
    Properties
    {
        _MainTex ("Base (RGB)", 2D) = "white" {}
        _Zoom ("Image Zoom", Float) = 1.0
        _PanX ("Image Pan X", Float) = 0.0
        _PanY ("Image Pan Y", Float) = 0.0
        _Rotation ("Image Rotation (Degrees)", Float) = 0.0
        [Toggle] _FlipX ("Flip Horizontally (Mirror)", Float) = 0.0

        _Brightness ("Brightness / Self-Illumination", Range(0, 3)) = 1.2
        _GlowIntensity ("Glow / Bloom Intensity", Range(0, 1)) = 0.2
        _PixelDensity ("Pixel Density (0 = Disable)", Float) = 200.0
        _ScanlineIntensity ("Scanline Intensity", Range(0,1)) = 0.3
        _ScanlineCount ("Scanline Count", Float) = 400.0
        _NoiseIntensity ("Noise Intensity", Range(0,1)) = 0.05
        _AberrationAmount ("Color Aberration", Range(0,0.02)) = 0.003
        _VignetteIntensity ("Vignette Intensity", Range(0,5)) = 2.0

        _JitterIntensity ("Screen Jitter Intensity", Range(0,0.1)) = 0.005
        _JitterSpeed ("Screen Jitter Speed", Float) = 10.0
        _WaveDistortion ("Wave Distortion Amount", Range(0,0.05)) = 0.005
        _WaveFrequency ("Wave Frequency", Float) = 10.0
        _GlitchFlashSpeed ("Glitch Flash Speed", Float) = 2.0
        _GlitchFlashIntensity ("Glitch Flash Intensity", Range(0,1)) = 0.05

        _OverlayTex ("Overlay Video / Spritesheet (RGBA)", 2D) = "black" {}
        _OverlayBlendMode ("Blend Mode (0:Add, 1:Multiply, 2:Alpha)", Float) = 0
        _OverlayAlpha ("Overlay Opacity", Range(0,1)) = 0.3
        _Cols ("Spritesheet Columns", Float) = 1.0
        _Rows ("Spritesheet Rows", Float) = 1.0
        _AnimSpeed ("Spritesheet FPS", Float) = 12.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 100

        Pass
        {
            Name "CRT_VHSEffectPass"

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _Zoom;
            float _PanX;
            float _PanY;
            float _Rotation;
            float _FlipX;

            float _Brightness;
            float _GlowIntensity;
            float _PixelDensity;
            float _ScanlineIntensity;
            float _ScanlineCount;
            float _NoiseIntensity;
            float _AberrationAmount;
            float _VignetteIntensity;

            float _JitterIntensity;
            float _JitterSpeed;
            float _WaveDistortion;
            float _WaveFrequency;
            float _GlitchFlashSpeed;
            float _GlitchFlashIntensity;

            sampler2D _OverlayTex;
            float _OverlayBlendMode;
            float _OverlayAlpha;
            float _Cols;
            float _Rows;
            float _AnimSpeed;

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                
                float2 uv = TRANSFORM_TEX(v.uv, _MainTex);
                
                uv -= 0.5;

                float rad = _Rotation * 3.14159265 / 180.0;
                float cosRad = cos(rad);
                float sinRad = sin(rad);
                uv = float2(uv.x * cosRad - uv.y * sinRad, uv.x * sinRad + uv.y * cosRad);
                uv /= _Zoom;
                uv -= float2(_PanX, _PanY);
                uv += 0.5;

                if (_FlipX > 0.5)
                {
                    uv.x = 1.0 - uv.x;
                }

                uv.y = 1.0 - uv.y;
                
                o.uv = uv;
                return o;
            }

            float random(float2 uv)
            {
                return frac(sin(dot(uv, float2(12.9898, 78.233))) * 43758.5453123);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float time = _Time.y;

                float jitter = (random(float2(floor(time * _JitterSpeed), 0.0)) - 0.5) * _JitterIntensity;
                uv.y += jitter;

                float wave = sin(uv.y * _WaveFrequency + time * 5.0) * _WaveDistortion;
                uv.x += wave;

                float2 centerUV = uv - 0.5;
                float r2 = dot(centerUV, centerUV);
                uv += centerUV * r2 * 0.05;

                if (_PixelDensity > 0.0)
                {
                    uv = floor(uv * _PixelDensity) / _PixelDensity;
                }

                float r = tex2D(_MainTex, uv + float2(_AberrationAmount, 0)).r;
                float g = tex2D(_MainTex, uv).g;
                float b = tex2D(_MainTex, uv - float2(_AberrationAmount, 0)).b;
                fixed4 col = fixed4(r, g, b, 1.0);

                col.rgb *= _Brightness;

                float luminance = dot(col.rgb, float3(0.299, 0.587, 0.114));
                col.rgb += col.rgb * luminance * _GlowIntensity;

                float2 overlayUV = i.uv;
                if (_Cols > 1.0 || _Rows > 1.0)
                {
                    float totalFrames = _Cols * _Rows;
                    float currentFrame = floor(time * _AnimSpeed) % totalFrames;
                    float colIndex = fmod(currentFrame, _Cols);
                    float rowIndex = floor(currentFrame / _Cols);

                    overlayUV.x = (overlayUV.x + colIndex) / _Cols;
                    overlayUV.y = (overlayUV.y + (_Rows - 1.0 - rowIndex)) / _Rows;
                }

                fixed4 overlayCol = tex2D(_OverlayTex, overlayUV);

                if (_OverlayBlendMode < 0.5)
                {
                    col.rgb += overlayCol.rgb * _OverlayAlpha;
                }
                else if (_OverlayBlendMode < 1.5)
                {
                    col.rgb *= lerp(float3(1,1,1), overlayCol.rgb, _OverlayAlpha);
                }
                else
                {
                    col.rgb = lerp(col.rgb, overlayCol.rgb, overlayCol.a * _OverlayAlpha);
                }

                float scanline = sin(uv.y * _ScanlineCount * 3.14159 * 2.0);
                scanline = (scanline * 0.5) + 0.5;
                col.rgb -= (1.0 - scanline) * _ScanlineIntensity;

                float noise = random(uv + frac(time)) * 2.0 - 1.0;
                float flash = (sin(time * _GlitchFlashSpeed) * 0.5 + 0.5) * _GlitchFlashIntensity;
                col.rgb += noise * (_NoiseIntensity + flash * 0.1);

                float vignette = uv.x * uv.y * (1.0 - uv.x) * (1.0 - uv.y);
                vignette = clamp(pow(16.0 * vignette, _VignetteIntensity), 0.0, 1.0);
                col.rgb *= vignette;

                return col;
            }
            ENDCG
        }
    }
}