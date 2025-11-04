using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Camera))]
[ExecuteInEditMode, ImageEffectAllowedInSceneView]
public class CloudShader : MonoBehaviour
{
    public Shader shader;
    public Transform container;

    //Advanced lighting
    [Range(0, 1)]
    public float forwardScattering = .83f;
    [Range(0, 1)]
    public float backScattering = .3f;
    [Range(0, 1)]
    public float baseBrightness = .8f;
    [Range(0, 1)]
    public float phaseFactor = .15f;
    [Range(0, 3)]
    public float hgFactor;
    [Range(0, 5)]
    public float beerWeight;

    //Lighting
    [Range(0, 15)]
    public int numLightSteps = 8;
    [Range(0, 1)]
    public float lightAbsorptionThroughCloud;
    [Range(0, 3)]
    public float lightStrength;
    [Range(0, 1)]
    public float darknessThreshold;

    Vector3 offset;
    [Range(0, 100)]
    public float cloudFrequency = 3.5f;

    [Range(0, 1)]
    public float cloudSize = 0.6f;
    [Range(0, 5)]
    public float densityMultiplier = 0.25f;
    [Range(1, 200)]
    public int numDensitySteps = 50;
    [Range(0, 20)]
    public int densityByHeight = 0;

    [Range(0, 1)]
    public float detailWeight = 0.2f;
    [Range(1, 20)]
    public float detailScale = 3f;

    [Range(0, 1)]
    public float clusterWeight;
    [Range(0, 1)]
    public float clusterScale;

    [Range(-10, 10)]
    public float detailDrift = 5f;
    [Range(-10f, 10f)]
    public int windSpeed = -1;

    [Space()]
    Material material;

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (material == null)
        {
            material = new Material(shader);
        }

        //Scroll cloud
        offset += new Vector3(windSpeed * 0.00001f, 0, 0);

        //Set container bounds
        material.SetVector("boundsMin", container.position - container.localScale / 2);
        material.SetVector("boundsMax", container.position + container.localScale / 2);

        //Set cloud parameters
        material.SetVector("cloudOffset", offset);
        material.SetFloat("cloudScale", cloudFrequency);
        material.SetFloat("densityThreshold", cloudSize);
        material.SetFloat("densityMultiplier", densityMultiplier);
        material.SetInt("numSteps", numDensitySteps);
        material.SetInt("densityByHeight", densityByHeight);

        material.SetFloat("detailWeight", detailWeight);
        material.SetFloat("detailScale", detailScale);
        material.SetFloat("detailDrift", detailDrift);

        material.SetFloat("clusterWeight", clusterWeight);
        material.SetFloat("clusterScale", clusterScale);

        material.SetInt("numLightSteps", numLightSteps);
        material.SetFloat("lightAbsorptionThroughCloud", lightAbsorptionThroughCloud);
        material.SetFloat("lightStrength", lightStrength);
        material.SetFloat("darknessThreshold", darknessThreshold);

        material.SetVector("phaseParams", new Vector4(forwardScattering, backScattering, baseBrightness, phaseFactor));
        material.SetFloat("hgFactor", hgFactor);
        material.SetFloat("beerWeight", beerWeight);


        // Set noise 3D textures:
        var noise3D = FindObjectOfType<CloudWorley>();
        material.SetTexture("shapeNoise", noise3D.shapeTexture);
        material.SetTexture("detailNoise", noise3D.detailTexture);

        var noise2D = FindObjectOfType<WorleyNoise>();
        material.SetTexture("clusterNoise", noise2D.texture);
        material.SetTexture("perlinNoise", noise2D.perlinTexture);

        Graphics.Blit(source, destination, material);
    }



}
