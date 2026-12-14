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

    // Exercice 2 : centrer le maillage sur son centre de gravite
    public bool centrer = true;

    // Exercice 3 : ramener toutes les coordonnees entre -1 et 1
    public bool normaliser = true;

    // Exercice 4 : calculer une normale par triangle (sinon pas de normales -> eclairage faux)
    public bool calculerNormales = true;

    // Exercice 5 : nombre de faces a enlever avant l'export (0 = aucune)
    [Min(0)] public int nbFacesASupprimer = 0;

    // Structure de donnees du format OFF
    public List<Vector3> sommets = new List<Vector3>();
    public List<int> triangles = new List<int>();

    void Start()
    {
        Charger(Application.dataPath + "/Off_Meshes/" + fichier + ".off");
        if (centrer) Centrer();
        if (normaliser) Normaliser();
        if (nbFacesASupprimer > 0) SupprimerFaces(nbFacesASupprimer);
        GetComponent<MeshFilter>().mesh = ConstruireMesh();
    }

    private void OnValidate()
    {
        Charger(Application.dataPath + "/Off_Meshes/" + fichier + ".off");
        if (centrer) Centrer();
        if (normaliser) Normaliser();
        if (nbFacesASupprimer > 0) SupprimerFaces(nbFacesASupprimer);
        GetComponent<MeshFilter>().mesh = ConstruireMesh();
    }

    // Exercice 5 : enleve les n premieres faces ainsi que les sommets de ces faces.
    // Les autres faces qui utilisaient un de ces sommets disparaissent aussi (elles n'ont plus
    // de sommet), puis on renumerote les sommets restants.
    void SupprimerFaces(int n)
    {
        n = Mathf.Min(n, triangles.Count / 3);

        // 1. Sommets lies aux n faces enlevees
        bool[] sommetSupprime = new bool[sommets.Count];
        for (int i = 0; i < n * 3; i++)
            sommetSupprime[triangles[i]] = true;

        // 2. On garde les faces suivantes qui n'utilisent aucun sommet supprime
        List<int> trianglesGardes = new List<int>();
        for (int i = n * 3; i < triangles.Count; i += 3)
        {
            int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
            if (!sommetSupprime[a] && !sommetSupprime[b] && !sommetSupprime[c])
            {
                trianglesGardes.Add(a); trianglesGardes.Add(b); trianglesGardes.Add(c);
            }
        }

        // 3. Renumerotation : ancien indice -> nouvel indice (-1 si sommet supprime)
        int[] nouvelIndice = new int[sommets.Count];
        List<Vector3> sommetsGardes = new List<Vector3>();
        for (int i = 0; i < sommets.Count; i++)
        {
            if (sommetSupprime[i]) nouvelIndice[i] = -1;
            else
            {
                nouvelIndice[i] = sommetsGardes.Count;
                sommetsGardes.Add(sommets[i]);
            }
        }
        for (int i = 0; i < trianglesGardes.Count; i++)
            trianglesGardes[i] = nouvelIndice[trianglesGardes[i]];

        Debug.Log("Suppression : " + sommets.Count + " -> " + sommetsGardes.Count + " sommets, "
                  + triangles.Count / 3 + " -> " + trianglesGardes.Count / 3 + " faces");
        sommets = sommetsGardes;
        triangles = trianglesGardes;
    }

    // Exercice 5 : ecrit le maillage courant au format OFF.
    // A lancer depuis le menu du composant (les 3 points en haut a droite) > "Exporter OFF".
    [ContextMenu("Exporter OFF")]
    void Exporter()
    {
        string chemin = Application.dataPath + "/Off_Meshes/" + fichier + "_export.off";

        using (StreamWriter w = new StreamWriter(chemin))
        {
            w.WriteLine("OFF");
            w.WriteLine(sommets.Count + " " + triangles.Count / 3 + " 0");

            foreach (Vector3 s in sommets)
                w.WriteLine(s.x.ToString(CultureInfo.InvariantCulture) + " "
                          + s.y.ToString(CultureInfo.InvariantCulture) + " "
                          + s.z.ToString(CultureInfo.InvariantCulture));

            for (int i = 0; i < triangles.Count; i += 3)
                w.WriteLine("3 " + triangles[i] + " " + triangles[i + 1] + " " + triangles[i + 2]);
        }

        Debug.Log("Maillage exporte : " + chemin);
    }

    // Exercice 4 : une normale par triangle.
    // Normale du triangle (a, b, c) = produit vectoriel (b - a) x (c - a), normalise.
    Vector3 NormaleTriangle(Vector3 a, Vector3 b, Vector3 c)
    {
        return Vector3.Cross(b - a, c - a).normalized;
    }

    Mesh ConstruireMesh()
    {
        Mesh mesh = new Mesh();
        // buddha : 27000 triangles x 3 sommets > 65535, il faut des indices 32 bits
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;

        if (!calculerNormales)
        {
            // Sans normales : l'eclairage ne fonctionne pas, pour voir la difference
            mesh.SetVertices(sommets);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        // Pour avoir une normale par triangle, chaque triangle doit avoir ses propres 3 sommets
        // (un sommet partage entre plusieurs triangles ne peut porter qu'une seule normale).
        List<Vector3> v = new List<Vector3>();
        List<Vector3> n = new List<Vector3>();
        List<int> t = new List<int>();

        for (int i = 0; i < triangles.Count; i += 3)
        {
            Vector3 a = sommets[triangles[i]];
            Vector3 b = sommets[triangles[i + 1]];
            Vector3 c = sommets[triangles[i + 2]];
            Vector3 normale = NormaleTriangle(a, b, c);

            v.Add(a); v.Add(b); v.Add(c);
            n.Add(normale); n.Add(normale); n.Add(normale);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        mesh.SetVertices(v);
        mesh.SetNormals(n);
        mesh.SetTriangles(t, 0);
        return mesh;
    }

    // Exercice 2 : centre de gravite = somme des sommets / nombre de sommets,
    // puis on le soustrait a chaque sommet pour que le maillage soit centre en (0,0,0)
    void Centrer()
    {
        Vector3 centre = Vector3.zero;
        foreach (Vector3 s in sommets)
            centre += s;
        centre /= sommets.Count;

        for (int i = 0; i < sommets.Count; i++)
            sommets[i] -= centre;

        Debug.Log("Centre de gravite : " + centre.ToString("F5"));
    }

    // Exercice 3 : on cherche la plus grande coordonnee en valeur absolue (sur x, y et z)
    // et on divise tous les sommets par cette valeur -> coordonnees dans [-1, 1]
    void Normaliser()
    {
        float max = 0f;
        foreach (Vector3 s in sommets)
        {
            max = Mathf.Max(max, Mathf.Abs(s.x));
            max = Mathf.Max(max, Mathf.Abs(s.y));
            max = Mathf.Max(max, Mathf.Abs(s.z));
        }

        if (max == 0f) return; // maillage reduit a un point : rien a faire

        for (int i = 0; i < sommets.Count; i++)
            sommets[i] /= max;

        Debug.Log("Plus grande coordonnee (valeur absolue) : " + max);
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
