using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WorleyNoise : MonoBehaviour
{
    [Range(100, 500)]
    public int size = 100;
    public bool invert = true;

    [Range(1, 100)]
    public int numCellsPerAxis = 5;
    public float maxDstFraction = 4.5f;
    float cellSize;

    Vector2[] offsets;

    public float perlinScale = 20f;
    public Vector2 perlinOffset = new Vector2(100f, 100f);

    public Texture2D texture;
    public Texture2D perlinTexture;

    private void OnValidate()
    {
        UpdatePoints();
    }

    void Start()
    {
        UpdatePoints();

        perlinOffset.x = Random.Range(0f, 99999f);
        perlinOffset.y = Random.Range(0f, 99999f);
    }

    void UpdatePoints()
    {
        //Update variables
        cellSize = size / numCellsPerAxis;
        offsets = new Vector2[]
        {
            new Vector2(0, 0),

            new Vector2(-1, -1),
            new Vector2(-1, 0),
            new Vector2(-1, 1),
            
            new Vector2(0, -1),
            new Vector2(0, 1),

            new Vector2(1, -1),
            new Vector2(1, 0),
            new Vector2(1, 1),

        };

        texture = GenerateTexture();
        perlinTexture = GeneratePerlin();

        Texture2D GenerateTexture()
        {

            texture = new Texture2D(size, size);

            var points = CreatePoints();

            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    Color color = CalculateColor(x, y, points);
                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply();
            return texture;
        }

        //Make 3D Perlin Noise
        Texture2D GeneratePerlin()
        {

            perlinTexture = new Texture2D(size, size);

            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    Color color = CalculatePerlinColor(x, y);
                    perlinTexture.SetPixel(x, y, color);
                }
            }

            perlinTexture.Apply();
            return perlinTexture;
        }
    }

    //Perlin Noise

    Vector2[] CreatePoints()
    {
        var points = new Vector2[numCellsPerAxis * numCellsPerAxis];

        for (int x = 0; x < numCellsPerAxis; x++)
        {
            for (int y = 0; y < numCellsPerAxis; y++)
            {
                //Random local offset
                var randomOffset = new Vector2(Random.Range(0, cellSize), Random.Range(0, cellSize));

                //Set local position
                var position = new Vector2(randomOffset.x, randomOffset.y);

                //Get index (goes through row by row)
                int index = x + numCellsPerAxis * y;

                points[index] = position;

            }
        }

        return points;
    }

    Color CalculateColor(int pixelX, int pixelY, Vector2[] points)
    {
        //Sets distance to max possible
        float distance = size;
        //Sets maxDst as fraction of width
        float maxDst = (float)size / maxDstFraction;

        //Get find which cell the pixel is in
        int pixelCellX = (int)Mathf.Floor((float)pixelX / (float)cellSize);
        int pixelCellY = (int)Mathf.Floor((float)pixelY / (float)cellSize);
        Vector2 pixelCell = new Vector2(pixelCellX, pixelCellY);

        //Sets pixel position
        Vector2 pixelPos = new Vector2(pixelX, pixelY);

        //Sets pixelPos to local position
        pixelPos.x = pixelPos.x - (pixelCellX * cellSize);
        pixelPos.y = pixelPos.y - (pixelCellY * cellSize);

        //Iterate through each adjacent cell
        for (int i = 0; i < 9; i++)
        {
            //Get adjusted cell
            Vector2 adjCell = pixelCell + offsets[i];

            //Get cell if out of bounds
            if (minComponent(adjCell) < 0 || maxComponent(adjCell) >= numCellsPerAxis)
            {
                adjCell.x = (adjCell.x + numCellsPerAxis) % numCellsPerAxis;
                adjCell.y = (adjCell.y + numCellsPerAxis) % numCellsPerAxis;
            }

            //Find point index at current cell
            int cellIndex = (int)adjCell.x + numCellsPerAxis * (int)adjCell.y;

            //Set position to point at current cell
            Vector2 pointPos = points[cellIndex];

            //Adjust local position to cell offset
            pointPos.x += offsets[i].x * cellSize;
            pointPos.y += offsets[i].y * cellSize;

            //Find distance between point at cell offset and pixel
            distance = Mathf.Min(distance, Vector2.Distance(pixelPos, pointPos));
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

    float minComponent(Vector2 vector)
    {
        return Mathf.Min(vector.x, vector.y);
    }
    float maxComponent(Vector2 vector)
    {
        return Mathf.Max(vector.x, vector.y);
    }


    Color CalculatePerlinColor(int x, int y)
    {
        float xCoord = (float)x / size * perlinScale + perlinOffset.x;
        float yCoord = (float)y / size * perlinScale + perlinOffset.y;

        float sample = Mathf.PerlinNoise(xCoord, yCoord);
        return new Color(sample, sample, sample);
    }
}
