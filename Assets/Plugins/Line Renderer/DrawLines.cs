using System.Collections.Generic;
using Plugins.Line_Renderer;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DrawLines
{
    private static readonly int Thickness = Shader.PropertyToID("_Thickness");

    private static readonly int MiterThreshold = Shader.PropertyToID("_MiterThreshold");

    private static readonly int Color1 = Shader.PropertyToID("_Color");
    //public static event EventHandler OnLinesCleared;

    /// <summary>
    /// Creates a new line in 3D space
    /// </summary>
    /// <param name="start">The starting position of the line</param>
    /// <param name="direction">The direction (and magnitude) of the line</param>
    /// <returns>The line object</returns>
    public static GameObject CreateLine(Vector3 start, Vector3 direction)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        GameObject[] gameObjects = activeScene.GetRootGameObjects();

        bool hasLineContainer = false;
        int lineContainerIndex = 0;

        for (int i = 0; i < gameObjects.Length; i++)
        {
            if (gameObjects[i].name == "LineContainer")
            {
                lineContainerIndex = i;
                hasLineContainer = true;
            }
        }

        GameObject lineContainer = hasLineContainer? gameObjects[lineContainerIndex] : new GameObject();
        lineContainer.name = "LineContainer";

        GameObject line = new GameObject
        {
            transform =
            {
                parent = lineContainer.transform,
                position = start
            },
            name = "Line"
        };

        var meshRenderer = line.AddComponent<MeshRenderer>();
        //MeshFilter meshFilter = 
            line.AddComponent<MeshFilter>();
        var lineMesh = line.AddComponent<LineMesh>();

        var material = new Material(Shader.Find("GoodLines/Line"));
        material.SetFloat(Thickness, 2f);
        material.SetFloat(MiterThreshold, 0f);
        material.SetColor(Color1, Color.white);

        meshRenderer.material = material;

        List<List<Vector3>> linesPoints = new List<List<Vector3>>();
        List<Vector3> linePoints = new List<Vector3>(2)
        {
            Vector3.zero,
            direction
        };

        linesPoints.Add(linePoints);

        lineMesh.SetLinesFromPoints(linesPoints);

        return line;
    }

    /// <summary>
    /// Creates a new line in 3D space
    /// </summary>
    /// <param name="start">The starting position of the line</param>
    /// <param name="direction">The direction (and magnitude) of the line</param>
    /// <param name="color">The lines color</param>
    /// <param name="thickness">The lines thickness</param>
    /// <returns>The line object</returns>
    public static GameObject CreateLine(Vector3 start, Vector3 direction, Color color, float thickness = 2f)
    {
        Scene activeScene = SceneManager.GetActiveScene();
        GameObject[] gameObjects = activeScene.GetRootGameObjects();

        bool hasLineContainer = false;
        int lineContainerIndex = 0;

        for (int i = 0; i < gameObjects.Length; i++)
        {
            if (gameObjects[i].name == "LineContainer")
            {
                lineContainerIndex = i;
                hasLineContainer = true;
            }
        }

        var lineContainer = hasLineContainer ? gameObjects[lineContainerIndex] : new GameObject();
        lineContainer.name = "LineContainer";

        var line = new GameObject
        {
            transform =
            {
                parent = lineContainer.transform,
                position = start
            },
            name = "Line"
        };

        var meshRenderer = line.AddComponent<MeshRenderer>();
        //MeshFilter meshFilter = 
        line.AddComponent<MeshFilter>();
        var lineMesh = line.AddComponent<LineMesh>();

        var material = new Material(Shader.Find("GoodLines/Line"));
        material.SetFloat(Thickness, thickness);
        material.SetFloat(MiterThreshold, 0f);
        material.SetColor(Color1, color);

        meshRenderer.material = material;

        List<List<Vector3>> linesPoints = new List<List<Vector3>>();
        List<Vector3> linePoints = new List<Vector3>(2)
        {
            Vector3.zero,
            direction
        };

        linesPoints.Add(linePoints);

        lineMesh.SetLinesFromPoints(linesPoints);

        return line;
    }

    /// <summary>
    /// Changes the parameters of an existing line.
    /// Cheaper than clearing and regenerating all lines.
    /// </summary>
    /// <param name="line">The line object to change</param>
    /// <param name="start">The new starting position of the line</param>
    /// <param name="direction">The new direction (and magnitude) of the line</param>
    public static void ChangeLine(GameObject line, Vector3 start, Vector3 direction)
    {
        line.transform.position = start;
    
        LineMesh lineMesh = line.GetComponent<LineMesh>();
    
        List<List<Vector3>> linesPoints = new List<List<Vector3>>();
        List<Vector3> linePoints = new List<Vector3>(2)
        {
            Vector3.zero,
            direction
        };
    
        linesPoints.Add(linePoints);
        
        // lineMesh.mat.SetFloat(Thickness, 2f);
    
        lineMesh.SetLinesFromPoints(linesPoints);
    }
    
    public static void ChangeLine(LineMesh lineMesh, Vector3 start, Vector3 direction)
    {
        lineMesh.transform.position = start;

        List<List<Vector3>> linesPoints = new List<List<Vector3>>();
        List<Vector3> linePoints = new List<Vector3>(2)
        {
            Vector3.zero,
            direction
        };

        linesPoints.Add(linePoints);
        
        // lineMesh.mat.SetFloat(Thickness, 2f);

        lineMesh.SetLinesFromPoints(linesPoints);
    }

    /// <summary>
    /// Changes the parameters of a existing line.
    /// Has its position defined relative to its parent transform.
    /// Cheaper then clearing and regenerating all lines.
    /// </summary>
    /// <param name="line">The line object to change</param>
    /// <param name="start">The new starting position of the line relative to the parent transform</param>
    /// <param name="direction">The new direction (and magnitude) of the line</param>
    public static void ChangeLineLocal(GameObject line, Vector3 start, Vector3 direction)
    {
        line.transform.localPosition = start;

        LineMesh lineMesh = line.GetComponent<LineMesh>();

        List<List<Vector3>> linesPoints = new List<List<Vector3>>();
        List<Vector3> linePoints = new List<Vector3>(2)
        {
            Vector3.zero,
            direction
        };

        linesPoints.Add(linePoints);

        lineMesh.SetLinesFromPoints(linesPoints);
    }

    /// <summary>
    /// Removes all generated lines
    /// </summary>
    public static void ClearAllLines()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        GameObject[] gameObjects = activeScene.GetRootGameObjects();

        for (int i = 0; i < gameObjects.Length; i++)
        {
            if (gameObjects[i].name == "LineContainer")
            {
                //Object.Destroy(gameObjects[i]);
                foreach (Transform child in gameObjects[i].transform)
                {
                    Object.Destroy(child.gameObject);
                }
            }
        }
    }
}
