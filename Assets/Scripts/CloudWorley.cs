using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CloudWorley : MonoBehaviour
{
    [Range(25, 100)]
    public int size = 25;

    [Range(1, 5)]
    public int detailSizeScale = 1;
    int detailSize;

    public bool invert = true;

    [Range(1, 25)]
    public int numCellsPerAxis = 5;
    public int detailCellScale = 1;
    float cellSize;

    float maxDstFraction;
    float detailMaxDstFraction;
    [Range(0, 5)]
    public float maxDstScale = 0.9f;

    Vector3[] shapePoints = new Vector3[5 * 5 * 5];
    Vector3[] detailPoints = new Vector3[5*10 * 5*10 * 5*10];

    public Texture3D shapeTexture;
    public Texture3D detailTexture;

    Vector3[] offsets = new Vector3[]
        {
            //Back face
            new Vector3(-1, -1, -1),
            new Vector3(-1, 0, -1),
            new Vector3(-1, 1, -1),
            new Vector3(0, -1, -1),
            new Vector3(0, 0, -1),
            new Vector3(0, 1, -1),
            new Vector3(1, -1, -1),
            new Vector3(1, 0, -1),
            new Vector3(1, 1, -1),

            //Middle face
            new Vector3(-1, -1, 0),
            new Vector3(-1, 0, 0),
            new Vector3(-1, 1, 0),
            new Vector3(0, -1, 0),
            new Vector3(0, 0, 0),
            new Vector3(0, 1, 0),
            new Vector3(1, -1, 0),
            new Vector3(1, 0, 0),
            new Vector3(1, 1, 0),

            //Front face
            new Vector3(-1, -1, 1),
            new Vector3(-1, 0, 1),
            new Vector3(-1, 1, 1),
            new Vector3(0, -1, 1),
            new Vector3(0, 0, 1),
            new Vector3(0, 1, 1),
            new Vector3(1, -1, 1),
            new Vector3(1, 0, 1),
            new Vector3(1, 1, 1),

        };


    private void OnValidate()
    {
        maxDstFraction = numCellsPerAxis * maxDstScale;
        detailMaxDstFraction = numCellsPerAxis * detailCellScale * maxDstScale;

        detailSize = (int)(numCellsPerAxis * detailCellScale * detailSizeScale);

        CreatePoints(numCellsPerAxis, size, false);
        CreatePoints(numCellsPerAxis * detailCellScale, detailSize, true);
        Generate3DTextures(shapePoints, detailPoints);
    }

    void Start()
    {
        maxDstFraction = numCellsPerAxis * 0.9f;
        detailMaxDstFraction = numCellsPerAxis * detailCellScale * 0.9f;

        detailSize = (int)(numCellsPerAxis * detailCellScale * detailSizeScale);

        //Create shape and detail points
        CreatePoints(numCellsPerAxis, size, false);
        CreatePoints(numCellsPerAxis * detailCellScale, detailSize, true);
        Generate3DTextures(shapePoints, detailPoints);
    }

    void Generate3DTextures(Vector3[] shapePoints, Vector3[] detailPoints)
    {
        //Update variables
        //cellSize = size / numCellsPerAxis;

        shapeTexture = GenerateShapeTexture();
        detailTexture = GenerateDetailTexture();

        Texture3D GenerateShapeTexture()
        {
            //Initialize texture and color array with size
            shapeTexture = new Texture3D(size, size, size, TextureFormat.RGBA32, false);
            Color[] colors = new Color[size * size * size];

            //Iterate through each 3D pixel
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    for (int z = 0; z < size; z++)
                    {
                        //Effectively creates 3D array
                        int index = x + size * (y + z * size);

                        //1 is to keep maxDst (color dropoff from point) unchanged
                        colors[index] = CalculateColor(x, y, z, shapePoints, numCellsPerAxis, size, maxDstFraction);
                    }
                }
            }

            //Set the texture
            shapeTexture.SetPixels(colors);
            shapeTexture.Apply();
            return shapeTexture;
        }

        Texture3D GenerateDetailTexture()
        {
            //Initialize texture and color array with size
            detailTexture = new Texture3D(detailSize, detailSize, detailSize, TextureFormat.RGBA32, false);
            Color[] colors = new Color[detailSize * detailSize * detailSize];

            //Iterate through each 3D pixel
            for (int x = 0; x < detailSize; x++)
            {
                for (int y = 0; y < detailSize; y++)
                {
                    for (int z = 0; z < detailSize; z++)
                    {
                        //Effectively creates 3D array
                        int index = x + detailSize * (y + z * detailSize);

                        //maxDstScale to scale color dropoff from point for detail
                        colors[index] = CalculateColor(x, y, z, detailPoints, numCellsPerAxis * detailCellScale, detailSize, detailMaxDstFraction);
                    }
                }
            }

            //Set the texture
            detailTexture.SetPixels(colors);
            detailTexture.Apply();
            return detailTexture;
        }
    }

    void CreatePoints(int numCellsPerAxis, int size, bool detail)
    {
        //In case detail is involved
        cellSize = size / numCellsPerAxis;

        if (detail)
        {
            //if using detail bool numCellsPerAxis will already be scaled
            detailPoints = new Vector3[numCellsPerAxis * numCellsPerAxis * numCellsPerAxis];
        }
        if (!detail)
        {
            shapePoints = new Vector3[numCellsPerAxis * numCellsPerAxis * numCellsPerAxis];
        }

        for (int x = 0; x < numCellsPerAxis; x++)
        {
            for (int y = 0; y < numCellsPerAxis; y++)
            {
                for (int z = 0; z < numCellsPerAxis; z++)
                {
                    //Random local offset
                    var randomOffset = new Vector3(Random.Range(0, cellSize), Random.Range(0, cellSize), Random.Range(0, cellSize));

                    //Set local position
                    var position = new Vector3(randomOffset.x, randomOffset.y, randomOffset.z);

                    //Get index (goes through row by row)
                    int index = x + numCellsPerAxis * (y + z * numCellsPerAxis);

                    if (detail)
                    {
                        detailPoints[index] = position;
                    }
                    if (!detail)
                    {
                        shapePoints[index] = position;
                    }

                }

            }
        }

    }

    Color CalculateColor(int pixelX, int pixelY, int pixelZ, Vector3[] points, int numCellsPerAxis, int size, float maxDstFraction)
    {
        //In case detail is involved
        cellSize = (float)size / (float)numCellsPerAxis;

        //Sets distance to max possible
        float distance = size;
        //Sets maxDst as fraction of width (times scale for detail texture)
        float maxDst = (float)size / (float)maxDstFraction;

        //Get find which cell the pixel is in
        int pixelCellX = (int)Mathf.Floor((float)pixelX / (float)cellSize);
        int pixelCellY = (int)Mathf.Floor((float)pixelY / (float)cellSize);
        int pixelCellZ = (int)Mathf.Floor((float)pixelZ / (float)cellSize);
        Vector3 pixelCell = new Vector3(pixelCellX, pixelCellY, pixelCellZ);

        //Sets pixel position
        Vector3 pixelPos = new Vector3(pixelX, pixelY, pixelZ);

        //Sets pixelPos to local position
        pixelPos.x = pixelPos.x - (pixelCellX * cellSize);
        pixelPos.y = pixelPos.y - (pixelCellY * cellSize);
        pixelPos.z = pixelPos.z - (pixelCellZ * cellSize);

        //Iterate through each adjacent cell
        for (int i = 0; i < 27; i++)
        {
            //Get adjusted cell
            Vector3 adjCell = pixelCell + offsets[i];


            //Get cell if out of bounds
            if (minComponent(adjCell) < 0 || maxComponent(adjCell) >= numCellsPerAxis)
            {
                adjCell.x = (adjCell.x + numCellsPerAxis) % numCellsPerAxis;
                adjCell.y = (adjCell.y + numCellsPerAxis) % numCellsPerAxis;
                adjCell.z = (adjCell.z + numCellsPerAxis) % numCellsPerAxis;
            }

            //Find point index at current cell
            int cellIndex = (int)adjCell.x + (numCellsPerAxis * ((int)adjCell.y + (int)adjCell.z * numCellsPerAxis));

            //Set position to point at current cell
            Vector3 pointPos = points[cellIndex];

            //Adjust local position to cell offset
            pointPos.x += offsets[i].x * cellSize;
            pointPos.y += offsets[i].y * cellSize;
            pointPos.z += offsets[i].z * cellSize;

            //Find distance between point at cell offset and pixel
            distance = Mathf.Min(distance, Vector3.Distance(pixelPos, pointPos));
        }

        //Normalize distance for color gradient
        if (distance > maxDst)
        {
            distance = maxDst;
        }
        distance = distance / maxDst;

        //Invert color
        if (invert)
        {
            distance = Mathf.Abs(distance - 1);
        }


        return new Color(distance, distance, distance);
    }

    float minComponent(Vector3 vector)
    {
        return Mathf.Min(vector.x, vector.y, vector.z);
    }
    float maxComponent(Vector3 vector)
    {
        return Mathf.Max(vector.x, vector.y, vector.z);
    }
}
