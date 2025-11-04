Shader "Hidden/CloudLightShader"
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
            Texture2D<float3> clusterNoise;
            Texture2D<float3> perlinNoise;
            //sampler is part of SampleStateFunction. For example: sample(shapeNoise)
            SamplerState samplershapeNoise;
            SamplerState samplerdetailNoise;
            SamplerState samplerclusterNoise;
            SamplerState samplerperlinNoise;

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

            float clusterWeight;
            float clusterScale;

            //Light
            int numLightSteps;
            float4 _LightColor0;
            float lightAbsorptionThroughCloud;
            float lightStrength;
            float darknessThreshold;

            //Advanced lighting
            float hgFactor;
            float4 phaseParams;
            float beerWeight;
            

            
            // Henyey-Greenstein
            float hg(float a, float g) {
                float g2 = g*g;
                //return (1-g2) / (4*3.1415*pow(1+g2-2*g*(a), 1.5));

               return (1.0 / (4.0 * 3.14)) * ((1.0 - g2)) / pow(1.0 + g2 - 2.0 * g * a, 1.5);
            }
            //Phase function makes clouds brighter around sun
            float phase(float a) {
                float blend = .5;
                float hgBlend = hg(a,phaseParams.x) * (1-blend) + hg(a,-phaseParams.y) * blend;
                return phaseParams.z + hgBlend*phaseParams.w;
            }

            float beer(float d) {
                //float beer = exp(-d);

                //Beers-powder
                float weight = 1 - (beerWeight * 0.01);
                float beer = exp(-d);
                float powder = 1 - exp(-2 * d);

                float beerPowder = (beer * weight) + (powder * (1 - weight));

                return beerPowder;
            }


            float sampleDensity(float3 position) {
                //For 2D textures
                float2 position2D = float2(position.x, position.z);

                float3 uvwShape = (position * cloudScale * 0.001) + cloudOffset;
                float3 uvwDetail = (position * cloudScale * 0.001 * detailScale) + (cloudOffset * detailDrift);

                //Samples 3D noise texture at uvw position
                float4 shape = shapeNoise.SampleLevel(samplershapeNoise, uvwShape, 0);
                float4 detail = detailNoise.SampleLevel(samplerdetailNoise, uvwDetail, 0);


                //Adds shape and detail by detailWeight (detailWeight is between 0 and 1)
                float cloud = (shape.r * (1-detailWeight)) + (detail.r * detailWeight);

                //Changes density by cluster noise (cloud offset it float3)
                float2 uvwCluster = (position2D * cloudScale * 0.001 * clusterScale) + cloudOffset;
                float3 cluster = clusterNoise.SampleLevel(samplerclusterNoise, uvwCluster, 0);

                //Merge cloud with cluster density
                float cloudCluster = (cloud.r * (1-clusterWeight)) + (cluster.r * clusterWeight);
                //Cloud cuttoff by cluster density
                cloudCluster = cloud.r * (cluster.r + ((1-cluster.r)) * clusterWeight);


                //Changes density by height curve
                float height = (position.y - boundsMin.y) / (boundsMax.y - boundsMin.y);
                cloudCluster *= -pow(height, densityByHeight) + 1;
                
                //Sets density based on threshold and density multiplier
                float density = max(0, cloudCluster - densityThreshold) * densityMultiplier;
                return density;
            }

            float lightMarch(float3 position){
                //Direction from position to light source
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);

                //Gets container information
                float2 rayBoxInfo = rayBoxDst(boundsMin, boundsMax, position, lightDir);
                float dstToBox = rayBoxInfo.x;
                float dstInsideBox = rayBoxInfo.y;

                //Calculate light step distance
                float dstTravelled = 0;
                float lightStepSize = dstInsideBox / numLightSteps;
                
                // March through volume:
                float totalDensity = 0;
                //Use dstInsideBox anyways because clouds will never collide with objects
                while (dstTravelled < dstInsideBox) {
                    //Sets ray to start of box
                    float3 rayPos = position + lightDir * (dstToBox + dstTravelled);
                    //Adds density at sample point to total density
                    totalDensity += sampleDensity(rayPos) * lightStepSize;
                    //Goes to next step
                    dstTravelled += lightStepSize;
                }
                //Beers law (transforms original point density by beers law)
                //If density is 0, lightIntensity is 1
                float lightIntensity = beer(totalDensity);

                float clampedLightIntensity = darknessThreshold + lightIntensity * (1-darknessThreshold);
                return clampedLightIntensity;
			}

            float4 frag (v2f input) : SV_Target
            {
                //Advanced lighting
                // Phase function makes clouds brighter around sun
                float viewLength = length(input.viewVector);
                float3 rayDirection = input.viewVector / viewLength;
                float cosAngle = dot(rayDirection, _WorldSpaceLightPos0.xyz);
                float phaseVal = phase(cosAngle);




                //Texture at current point
                float4 col = tex2D(_MainTex, input.uv);

                //Raycast orgin point
                float3 rayOrigin = _WorldSpaceCameraPos;

                //Ray direction
                float3 rayDir = normalize(input.viewVector);

                //Gets container infor
                float2 rayBoxInfo = rayBoxDst(boundsMin, boundsMax, rayOrigin, rayDir);
                float dstToBox = rayBoxInfo.x;
                float dstInsideBox = rayBoxInfo.y;

                //Calculate step distance
                float dstTravelled = 0;
                float stepSize = dstInsideBox / numSteps;
                
                // March through volume:
                float totalDensity = 0;
                float totalLight = 0;
                float transparency = 1;
                //Use dstInsideBox anyways because clouds will never collide with objects
                while (dstTravelled < dstInsideBox) {

                    //Sets ray to start of box
                    float3 rayPos = rayOrigin + rayDir * (dstToBox + dstTravelled);
                    //Samples density at point
                    float density = sampleDensity(rayPos);

                    if (density > 0){
                        float lightIntensity = lightMarch(rayPos);
                        
                        //Adds density at sample point to total density
                        totalDensity += density * stepSize * lightIntensity;

                        //How much light is reflected off density to observer(between 0 and 1)
                        totalLight += density * stepSize * lightIntensity * transparency * phaseVal;

                        //How much light can pass through point (high density, low transparency)
                        transparency *= beer(density * stepSize * lightAbsorptionThroughCloud);

                        //Light is reflected too much in later steps
                        if (transparency < 0.01){
                            break;              
						}
					}

                    //Goes to next step
                    dstTravelled += stepSize;
                }

                // Sun
                float focusedEyeCos = pow(saturate(cosAngle), hgFactor);
                float sun = saturate(hg(focusedEyeCos, .9995)) * transparency;

                //Changes multiplies Sun color (_LightColor0) by strength and total light at point
                float4 cloudCol = totalLight * (_LightColor0 * lightStrength);
                
                //
                col = saturate(col) * (1-sun) + (_LightColor0 * lightStrength) * sun;

                //
                return col * transparency + cloudCol;
                

            }
            ENDCG
        }
    }
}
