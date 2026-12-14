using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
[ExecuteInEditMode]
public class OffLoader : MonoBehaviour
{
    // Liste des fichiers disponibles dans Assets/Off_Meshes
    public enum FichierOff { buddha, bunny, cube, plan }
    public FichierOff fichier = FichierOff.bunny;

    // Structure de donnees du format OFF
    public List<Vector3> sommets = new List<Vector3>();
    public List<int> triangles = new List<int>();

    void Start()
    {
        Charger(Application.dataPath + "/Off_Meshes/" + fichier + ".off");

        Mesh mesh = new Mesh();
        mesh.SetVertices(sommets);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        GetComponent<MeshFilter>().mesh = mesh;
    }

    private void OnValidate()
    {
        Charger(Application.dataPath + "/Off_Meshes/" + fichier + ".off");
        Mesh mesh = new Mesh();
        mesh.SetVertices(sommets);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        GetComponent<MeshFilter>().mesh = mesh;
    }

    void Charger(string chemin)
    {
        // On vide les listes, sinon le nouveau modele s'ajoute a l'ancien
        sommets.Clear();
        triangles.Clear();

        string[] mots = File.ReadAllText(chemin).Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
        int k = 1; // mots[0] = "OFF"

        int nbSommets = int.Parse(mots[k++]);
        int nbFacettes = int.Parse(mots[k++]);
        k++; // nombre d'aretes, ignore

        for (int i = 0; i < nbSommets; i++)
        {
            float x = float.Parse(mots[k++], CultureInfo.InvariantCulture);
            float y = float.Parse(mots[k++], CultureInfo.InvariantCulture);
            float z = float.Parse(mots[k++], CultureInfo.InvariantCulture);
            sommets.Add(new Vector3(x, y, z));
        }

        for (int f = 0; f < nbFacettes; f++)
        {
            k++; // nombre de sommets de la facette (toujours 3)
            triangles.Add(int.Parse(mots[k++]));
            triangles.Add(int.Parse(mots[k++]));
            triangles.Add(int.Parse(mots[k++]));
        }

        Debug.Log(fichier + " : " + nbSommets + " sommets, " + nbFacettes + " facettes");
    }
}
