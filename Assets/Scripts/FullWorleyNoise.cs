using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FullWorleyNoise : MonoBehaviour
{
    [Range(25, 100)]
    public int size = 100;
    public bool invert = true;

    [Range(1, 25)]
    public int numCellsPerAxis = 5;
    public float maxDstFraction = 4.5f;
    float cellSize;

    [Range(0, 1)]
    public float z;
    float checkZ;

    Vector3[] points = new Vector3[5*5*5];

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
        //If parameter changes and z remains constant
        if (checkZ == z)
        {
            CreatePoints(numCellsPerAxis);
        }

        //Update texture
        UpdatePoints(points);
    }

    void Start()
    {
        //Create points and calculate texture
        CreatePoints(numCellsPerAxis);
        UpdatePoints(points);
    }

    void UpdatePoints(Vector3[] points)
    {
        //Update cellSize by numCellsperAxis
        cellSize = size / numCellsPerAxis;

        Renderer renderer = GetComponent<Renderer>();
        renderer.sharedMaterial.mainTexture = GenerateTexture();

        Texture2D GenerateTexture()
        {

            Texture2D texture = new Texture2D(size, size);

            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    //Use z (between 0 and 1) to generate slice of 3D noise
                    Color color = CalculateColor(x, y, z, points);
                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply();
            return texture;
        }
    }

    void CreatePoints(int numCellsPerAxis)
    {
        checkZ = z;

        points = new Vector3[numCellsPerAxis * numCellsPerAxis * numCellsPerAxis];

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

                    points[index] = position;
                }

            }
        }

    }

    Color CalculateColor(int pixelX, int pixelY, float z, Vector3[] points)
    {
        //Sets distance to max possible
        float distance = size;
        //Sets maxDst as fraction of width
        float maxDst = (float)size / maxDstFraction;

        //Change z into coord
        int pixelZ = (int)Mathf.Floor((float)size*z);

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
            int cellIndex = (int)adjCell.x + numCellsPerAxis * ((int)adjCell.y + (int)adjCell.z * numCellsPerAxis);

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
