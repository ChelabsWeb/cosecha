// Los modelos de los locales del pueblo (cosecha-assets/blender/locales.py) contra las medidas de Pueblo.cs: que el mostrador
// quede a la altura justa, que nada se meta donde se para el jugador y que cada uno se reconozca de lejos.
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Cosecha.Tests
{
    public class LocalesTests
    {
        static GameObject Modelo(Local l)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Cosecha/Art/Models/Local{l}.fbx");
            Assert.IsNotNull(pf, $"falta Local{l}.fbx");
            return pf;
        }
        // Los puntos de la malla, con el frente hacia +z como en Pueblo.cs. Con 'duro', sin las hojas: esas se corren solas.
        static Vector3[] Puntos(Local l, bool duro = false)
        {
            var pf = Modelo(l); var frente = PlantField.FindDeep(pf.transform, "Frente");
            Assert.IsNotNull(frente, l + " sin la marca del frente");
            float s = pf.transform.InverseTransformPoint(frente.position).z < 0 ? -1 : 1;
            var mf = pf.GetComponentInChildren<MeshFilter>(); var m = pf.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            var malla = mf.sharedMesh; var v3 = malla.vertices; var mats = mf.GetComponent<MeshRenderer>().sharedMaterials;
            var cuales = Enumerable.Range(0, malla.subMeshCount).Where(k => !duro || !mats[k].name.StartsWith("M_LocalHoja")).SelectMany(k => malla.GetTriangles(k)).Distinct();
            return cuales.Select(k => v3[k]).Select(v => { var p = m.MultiplyPoint3x4(v); return new Vector3(p.x * s, p.y, p.z * s); }).ToArray();
        }

        [Test]
        public void El_mostrador_esta_donde_dice_el_mapa([ValueSource(typeof(Pueblo), nameof(Pueblo.Nuevos))] Local l)
        {
            float zm = (Pueblo.MostradorDesde + Pueblo.MostradorHasta) / 2;
            var tapa = Puntos(l).Where(p => Mathf.Abs(p.y - Pueblo.MostradorAlto) < 0.015f && p.z > Pueblo.MostradorDesde - 0.1f && p.z < Pueblo.MostradorHasta + 0.1f).ToArray();
            Assert.Greater(tapa.Length, 8, "hay una tapa a la altura del mostrador");
            Assert.AreEqual(zm, (tapa.Min(p => p.z) + tapa.Max(p => p.z)) / 2, 0.08f);
            Assert.Greater(tapa.Max(p => p.x) - tapa.Min(p => p.x), 4f);
        }

        [Test]
        public void Nada_se_mete_donde_te_paras([ValueSource(typeof(Pueblo), nameof(Pueblo.Nuevos))] Local l)
        {
            foreach (var p in Puntos(l, true))
                if (p.y > 0.3f && p.y < 1.9f) Assert.Less(p.z, Pueblo.LugarZ - 0.35f, $"{l}: {p} le pega al que atienden");
        }

        [Test]
        public void No_se_sale_de_su_lote([ValueSource(typeof(Pueblo), nameof(Pueblo.Nuevos))] Local l)
        {
            var v = Puntos(l, true);
            Assert.Less(v.Max(p => Mathf.Abs(p.x)), Pueblo.Ancho / 2 + 0.55f, "deja lugar para pasar entre dos locales");
            Assert.Greater(v.Min(p => p.z), -Pueblo.Fondo - 0.5f);
        }

        // El objeto gigante del techo asoma por encima del cartel: es lo que se ve desde el camino.
        [Test]
        public void Se_reconoce_de_lejos([ValueSource(typeof(Pueblo), nameof(Pueblo.Nuevos))] Local l)
        {
            var v = Puntos(l);
            Assert.Greater(v.Max(p => p.y), 5.8f); Assert.Less(v.Max(p => p.y), 8.5f);
        }

        // Una malla, pocos materiales y el color en los vértices: cada material es una pasada de dibujo, y otra por sombra.
        [Test]
        public void Es_barato_de_dibujar([ValueSource(typeof(Pueblo), nameof(Pueblo.Nuevos))] Local l)
        {
            var pf = Modelo(l); var mallas = pf.GetComponentsInChildren<MeshFilter>();
            Assert.AreEqual(1, mallas.Length); var m = mallas[0].sharedMesh;
            Assert.LessOrEqual(m.subMeshCount, 5);
            Assert.Less(m.triangles.Length / 3, 45000);
            Assert.AreEqual(m.vertexCount, m.colors32.Length, "el color va en los vértices");
        }

        // La planta y el arbusto se hamacan según la UV; la maceta, el edificio y las letras no.
        [Test]
        public void Solo_se_hamaca_lo_verde([ValueSource(typeof(Pueblo), nameof(Pueblo.Nuevos))] Local l)
        {
            var pf = Modelo(l); var r = pf.GetComponentInChildren<MeshRenderer>(); var m = pf.GetComponentInChildren<MeshFilter>().sharedMesh; var uv = m.uv;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                float mas = m.GetTriangles(s).Max(i => uv[i].y);
                if (r.sharedMaterials[s].name.StartsWith("M_LocalHoja")) Assert.Greater(mas, 0.3f); else Assert.AreEqual(0f, mas, 1e-4f, r.sharedMaterials[s].name);
            }
        }

        // El cartel de las metas: la tabla donde Unity escribe y nada colgando abajo, que se pasa caminando.
        [Test]
        public void El_cartel_de_las_metas_deja_pasar_y_sostiene_al_cogollo()
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Cosecha/Art/Models/CartelMetas.fbx"); Assert.IsNotNull(pf);
            var mf = pf.GetComponentInChildren<MeshFilter>(); var m = pf.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            var v = mf.sharedMesh.vertices.Select(p => m.MultiplyPoint3x4(p)).ToArray();
            Assert.AreEqual(Pueblo.MetasTabla + Pueblo.MetasAlto / 2 + 0.24f, v.Max(p => p.y), 0.03f, "el cogollo apoya en el pedestal");
            float abajo = Pueblo.MetasTabla - Pueblo.MetasAlto / 2 - 0.2f;
            foreach (var p in v)
            {
                if (p.y > 1.2f && p.y < 2.3f) Assert.Less(new Vector2(p.x, p.z).magnitude, 0.3f, "a la altura de la cabeza solo está el poste");
                if (p.y > abajo + 0.35f && p.y < abajo + Pueblo.MetasAlto && Mathf.Abs(p.x) < 1.6f) Assert.Less(Mathf.Abs(p.z), 0.13f, "la cara queda atrás de los textos");
            }
        }
    }
}
