Shader "Hidden/CloudShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        // No culling or depth
        Cull Off ZWrite Off ZTest Always

        Pass
        {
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
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 viewVector : TEXCOORD1;
            };

            v2f vert (appdata v)
            {
                v2f output;
                output.pos = UnityObjectToClipPos(v.vertex);
                output.uv = v.uv;

                float3 viewVector = mul(unity_CameraInvProjection, float4(v.uv * 2 - 1, 0, -1));
                output.viewVector = mul(unity_CameraToWorld, float4(viewVector,0));

                return output;
            }


            float2 rayBoxDst(float3 boundsMin, float3 boundsMax, float3 rayOrigin, float3 rayDir)
            {

                float3 t0 = (boundsMin - rayOrigin) / rayDir;
                float3 t1 = (boundsMax - rayOrigin) / rayDir;

                float3 tmin = min(t0, t1);
                float3 tmax = max(t0, t1);


                float dstA = max(max(tmin.x, tmin.y), tmin.z);
                float dstB = min(tmax.x, min(tmax.y, tmax.z));

                float dstToBox = max(0, dstA);
                float dstInsideBox = max(0, dstB - dstToBox);
                return float2(dstToBox, dstInsideBox);
            }


            sampler2D _MainTex;
            sampler2D _CameraDepthTexture;

            Texture3D<float4> shapeNoise;
            Texture3D<float4> detailNoise;
            //sampler is part of SampleStateFunction. For example: sample(shapeNoise)
            SamplerState samplershapeNoise;
            SamplerState samplerdetailNoise;

            float3 boundsMin;
            float3 boundsMax;

            float3 cloudOffset;
            float cloudScale;

            float densityThreshold;
            float densityMultiplier;
            int numSteps;
            int densityByHeight;

            float detailWeight;
            float detailScale;
            float detailDrift;

            float sampleDensity(float3 position) {

                float3 uvwShape = (position * cloudScale * 0.001) + cloudOffset;
                float3 uvwDetail = (position * cloudScale * 0.001 * detailScale) + (cloudOffset * detailDrift);

                //Samples 3D noise texture at uvw position
                float4 shape = shapeNoise.SampleLevel(samplershapeNoise, uvwShape, 0);
                float4 detail = detailNoise.SampleLevel(samplerdetailNoise, uvwDetail, 0);
                //Adds shape and detail by detailWeight (detailWeight is between 0 and 1)
                float shapeAndDetail = (shape.r * (1-detailWeight)) + (detail.r * detailWeight);

                //Subtracts detail
                if (densityByHeight == 1){
                    shapeAndDetail = shape.r - (detail.r * detailWeight);        
				}

                //Multipy density by square function of height
                /*
                float height = (position.y - boundsMin.y) / (boundsMax.y - boundsMin.y);
                height = 1 - height;
                height = sqrt(sqrt(height));
                if (densityByHeight == 1){
                    shapeAndDetail *= height;
				}
                */
                
                //Sets density based on threshold and density multiplier
                float density = max(0, shapeAndDetail - densityThreshold) * densityMultiplier;
                return density;
            }

            float4 frag (v2f input) : SV_Target
            {
                //Texture at current point
                float4 col = tex2D(_MainTex, input.uv);

                //Raycast orgin point
                float3 rayOrigin = _WorldSpaceCameraPos;

                //Ray direction
                float3 rayDir = normalize(input.viewVector);

                //Get depth at pixel
                //float nonLinearDepth = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, input.uv);
                //float depth = LinearEyeDepth(nonLinearDepth) * length(input.viewVector);

                //Get sample density ray limit (max is dstInsideBox)
                //float dstLimit = min(depth - dstToBox, dstInsideBox);

                //Gets container infor
                float2 rayBoxInfo = rayBoxDst(boundsMin, boundsMax, rayOrigin, rayDir);
                float dstToBox = rayBoxInfo.x;
                float dstInsideBox = rayBoxInfo.y;

                //Calculate step distance
                float dstTravelled = 0;
                float stepSize = dstInsideBox / numSteps;
                
                
                // March through volume:
                float totalDensity = 0;
                //Use dstInsideBox anyways because clouds will never collide with objects
                while (dstTravelled < dstInsideBox) {
                    //Sets ray to start of box
                    float3 rayPos = rayOrigin + rayDir * (dstToBox + dstTravelled);
                    //Adds density at sample point to total density
                    totalDensity += sampleDensity(rayPos) * stepSize;
                    //Goes to next step
                    dstTravelled += stepSize;
                }
                //Beers law (transforms point density by law)
                float transmittance = exp(-totalDensity);
                //Changes col to white from black
                //Multiply and then add to normalize at col (if col is 1)
                return col * transmittance + (1-transmittance);
                

            }
            ENDCG
        }
    }
}
