using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Cosecha.Tests
{
    // La cuadrilla del 12/12: Curri primero, cada uno con su remate, corral fijo, mejora de ritmo y $/s en el HUD.
    public sealed class EquipoTests
    {
        static GameState Con(int empleados, float plata = 0)
        {
            var s = new GameState { money = plata };
            s.Give("tijeras"); s.Give("aspi");
            s.SetLv("emp", empleados);
            return s;
        }

        // ───────── plantel ─────────
        [Test]
        public void Curri_es_el_primero_que_se_contrata()
        {
            Assert.IsTrue(Peones.Plantel[0].Curri);
            Assert.AreEqual("Chef Churri", Peones.Plantel[0].Nombre);
            for (int i = 1; i < Peones.Plantel.Length; i++) Assert.IsFalse(Peones.Plantel[i].Curri, Peones.Plantel[i].Nombre);
            Assert.IsTrue(Peones.EsCurri(0));
            Assert.IsFalse(Peones.EsCurri(1));
        }

        [Test]
        public void Leo_Pepsi_esta_en_el_plantel()
        {
            Assert.IsTrue(System.Array.Exists(Peones.Plantel, a => a.Nombre == "Leo Pepsi"));
            Assert.IsFalse(System.Array.Exists(Peones.Plantel, a => a.Nombre == "Lionel Pesci"));
        }

        // 24/12, pedido del usuario: «los otros players también tienen que ser como ellos en serio».
        // Cada empleado tiene su modelo, no un peón teñido.
        [Test]
        public void Cada_empleado_tiene_su_modelo_propio()
        {
            var vistos = new HashSet<string>();
            foreach (var a in Peones.Plantel)
            {
                Assert.IsFalse(string.IsNullOrEmpty(a.Modelo), a.Nombre);
                Assert.IsTrue(vistos.Add(a.Modelo), "modelo repetido: " + a.Modelo);
            }
            Assert.AreEqual("Curri", Peones.Plantel[0].Modelo);
        }

        [Test]
        public void El_modelo_de_cada_empleado_trae_las_piezas_que_anima_la_cuadrilla()
        {
            foreach (var a in Peones.Plantel)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Cosecha/Art/Models/" + a.Modelo + ".fbx");
                Assert.IsNotNull(pf, "falta " + a.Modelo + ".fbx");
                foreach (var pieza in Cuadrilla.Piezas) Assert.IsNotNull(PlantField.FindDeep(pf.transform, pieza), a.Modelo + " sin " + pieza);
                if (!a.Curri) Assert.IsNotNull(PlantField.FindDeep(pf.transform, "Canasto"), a.Modelo + " sin Canasto");
            }
        }

        // En el HUD cada uno va con su cara: la foto está en UI y el USS tiene la clase que la pone.
        [Test]
        public void Cada_empleado_tiene_su_retrato_en_el_HUD()
        {
            string uss = System.IO.File.ReadAllText("Assets/Cosecha/UI/Hud.uss");
            foreach (var a in Peones.Plantel)
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Cosecha/UI/Emp_" + a.Modelo + ".png"), "falta el retrato de " + a.Nombre);
                StringAssert.Contains("." + HudLogic.ClaseRetrato(a.Modelo) + " ", uss);
            }
            Assert.AreEqual("emp-pic--Pepsi", HudLogic.ClaseRetrato("Pepsi"));
            Assert.AreEqual("emp-pic--Peon", HudLogic.ClaseRetrato(null));
        }

        // ───────── los codos de Curri y el «noche, noche» ─────────
        static Peon Armado(int i, out GameObject raiz)
        {
            var a = Peones.De(i);
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Cosecha/Art/Models/" + a.Modelo + ".fbx");
            raiz = new GameObject("cuadrilla de prueba");
            var cq = raiz.AddComponent<Cuadrilla>();
            var root = new GameObject(a.Nombre);
            root.transform.SetParent(raiz.transform, false);
            var p = root.AddComponent<Peon>();
            p.Armar(cq, Object.Instantiate(pf, root.transform).transform, i, a, Vector3.zero, 0f);
            return p;
        }
        // El centro de la palma: el antebrazo tiene el origen en el codo y la mano en la otra punta.
        static Vector3 Mano(Transform ante) => ante.TransformPoint(ante.GetComponent<MeshFilter>().sharedMesh.bounds.center * 1.75f);
        static Vector3 Centro(Transform t) => t.TransformPoint(t.GetComponent<MeshFilter>().sharedMesh.bounds.center);

        [Test]
        public void Curri_trae_codos_y_parpados_y_arranca_con_los_ojos_abiertos()
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Cosecha/Art/Models/Curri.fbx");
            foreach (var pieza in Cuadrilla.Codos) Assert.IsNotNull(PlantField.FindDeep(pf.transform, pieza), "Curri sin " + pieza);
            var p = Armado(0, out var raiz);
            try
            {
                var ante = PlantField.FindDeep(p.transform, "AnteR");
                Assert.AreEqual("BrazoR", ante.parent.name, "el antebrazo cuelga del brazo");
                Assert.IsFalse(PlantField.FindDeep(p.transform, "Parpados").gameObject.activeSelf);
                Assert.IsFalse(p.Durmiendo);
            }
            finally { Object.DestroyImmediate(raiz); }
        }

        [Test]
        public void En_el_noche_noche_las_manos_de_Curri_quedan_juntas_contra_la_cara_del_lado_donde_apoya_la_cabeza()
        {
            var p = Armado(0, out var raiz);
            try
            {
                Transform F(string n) => PlantField.FindDeep(p.transform, n);
                Vector3 reposoL = Mano(F("AnteL")), hombro = F("BrazoL").position;
                Assert.Less(reposoL.y, hombro.y - 0.4f, "en reposo la mano cuelga");

                p.Aplicar(Peones.PoseNoche);
                Vector3 mL = Mano(F("AnteL")), mR = Mano(F("AnteR")), cab = Centro(F("Cabeza")), cuello = F("Cabeza").position;
                Assert.Less(Vector3.Distance(mL, mR), 0.12f, $"las manos juntas: {mL} y {mR}");
                Assert.Less(Vector3.Distance(mL, cab), 0.3f, $"la izquierda contra la cara: {mL}, cabeza {cab}");
                Assert.Less(Vector3.Distance(mR, cab), 0.3f, $"la derecha contra la cara: {mR}, cabeza {cab}");
                float lado = Mathf.Sign(cab.x - cuello.x);
                Assert.Greater((mL.x - cab.x) * lado, 0.08f, "la izquierda del lado donde cae la cabeza");
                Assert.Greater((mR.x - cab.x) * lado, 0.08f, "la derecha del lado donde cae la cabeza");
                Assert.Greater(Mathf.Min(mL.y, mR.y), hombro.y + 0.1f, "arriba de los hombros");
                Assert.Greater(Mathf.Min(mL.z, mR.z), cuello.z - 0.02f, "no atrás de la nuca");
            }
            finally { Object.DestroyImmediate(raiz); }
        }

        [Test]
        public void Al_que_no_tiene_codos_la_pose_no_lo_rompe()
        {
            var p = Armado(1, out var raiz);
            try
            {
                Assert.IsNull(PlantField.FindDeep(p.transform, "AnteL"));
                Assert.DoesNotThrow(() => p.Aplicar(Peones.PoseNoche));
                // el giro sobre el eje y el codo son cosa del antebrazo: sin él, el brazo queda igual que sin pedirlos
                Transform bL = PlantField.FindDeep(p.transform, "BrazoL"), bR = PlantField.FindDeep(p.transform, "BrazoR");
                Quaternion conL = bL.rotation, conR = bR.rotation;
                var sinCodo = Peones.PoseNoche; sinCodo.tL = sinCodo.tR = sinCodo.cL = sinCodo.cR = 0;
                p.Aplicar(sinCodo);
                Assert.Less(Quaternion.Angle(conL, bL.rotation), 0.01f, "el brazo izquierdo no gira sobre su eje");
                Assert.Less(Quaternion.Angle(conR, bR.rotation), 0.01f, "el brazo derecho no gira sobre su eje");
            }
            finally { Object.DestroyImmediate(raiz); }
        }

        [Test]
        public void El_que_saca_trae_la_raqueta_en_el_modelo()
        {
            var novak = System.Array.Find(Peones.Plantel, a => a.Golpe == Golpe.Saque);
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Cosecha/Art/Models/" + novak.Modelo + ".fbx");
            Assert.IsNotNull(pf, "falta " + novak.Modelo + ".fbx");
            Assert.IsNotNull(PlantField.FindDeep(pf.transform, "Raqueta"));
        }

        [Test]
        public void La_cuadrilla_usa_el_modelo_del_empleado_y_si_falta_el_peon()
        {
            var peon = new GameObject("peon"); var pepsi = new GameObject("pepsi");
            try
            {
                var modelos = new GameObject[] { null, pepsi };
                Assert.AreSame(pepsi, Cuadrilla.PrefabDe(modelos, peon, 1));
                Assert.AreSame(peon, Cuadrilla.PrefabDe(modelos, peon, 0));
                Assert.AreSame(peon, Cuadrilla.PrefabDe(modelos, peon, 5));
                Assert.AreSame(peon, Cuadrilla.PrefabDe(null, peon, 1));
            }
            finally { Object.DestroyImmediate(peon); Object.DestroyImmediate(pepsi); }
        }

        [Test]
        public void Cada_uno_tiene_su_remate()
        {
            var vistos = new HashSet<string>();
            foreach (var a in Peones.Plantel)
            {
                Assert.IsFalse(string.IsNullOrEmpty(a.Remate), a.Nombre);
                Assert.IsTrue(vistos.Add(a.Remate), "remate repetido: " + a.Remate);
            }
        }

        [Test]
        public void Curri_ya_no_se_compra_aparte_en_el_mostrador()
        {
            Assert.IsNull(Economy.Tool("curri"));
            CollectionAssert.DoesNotContain(Economy.ChacOrder, "curri");
            CollectionAssert.DoesNotContain(Tienda.Claves(Con(2, 1e6f), Pestana.Herramientas), "curri");
        }

        [Test]
        public void El_mostrador_avisa_quien_viene_despues()
        {
            StringAssert.Contains("Chef Churri", Economy.Effect(Con(0), "emp"));
            StringAssert.Contains("Leo Pepsi", Economy.Effect(Con(1), "emp"));
        }

        // ───────── partidas de antes ─────────
        [Test]
        public void Una_partida_con_Curri_comprado_aparte_suma_un_empleado()
        {
            var vieja = Con(2); vieja.Give("curri");
            var s = GameState.FromJson(JsonUtility.ToJson(vieja));
            Assert.AreEqual(3, s.Lv("emp"));
            Assert.IsFalse(s.Has("curri"));
        }

        [Test]
        public void Con_el_plantel_lleno_Curri_no_pasa_del_tope()
        {
            int lleno = Peones.Plantel.Length;
            var vieja = Con(lleno); vieja.Give("curri");
            var s = GameState.FromJson(JsonUtility.ToJson(vieja));
            Assert.AreEqual(lleno, s.Lv("emp"));
        }

        [Test]
        public void Una_partida_sin_cuadrilla_guardada_arranca_libre_y_sin_mejoras()
        {
            var s = GameState.FromJson("{\"money\":10}");
            for (int i = 0; i < Peones.Plantel.Length; i++)
            {
                Assert.IsTrue(Peones.Libre(s, i));
                Assert.AreEqual(0, Peones.Ritmo(s, i));
                Assert.AreEqual(0, Peones.Hecho(s, i));
            }
        }

        [Test]
        public void Lo_de_cada_empleado_se_guarda()
        {
            var s = Con(3, 1e6f); s.plantas[1] = 4;
            Assert.IsTrue(Peones.Asignar(s, 2, 1));
            Assert.IsTrue(Peones.MejorarRitmo(s, 1));
            Peones.Cobrar(s, 0, 12.5f);
            var t = GameState.FromJson(JsonUtility.ToJson(s));
            Assert.IsTrue(Peones.Marcado(t, 2, 1));
            Assert.IsFalse(Peones.Marcado(t, 2, 0));
            Assert.AreEqual(1, Peones.Ritmo(t, 1));
            Assert.AreEqual(12.5f, Peones.Hecho(t, 0), 1e-4f);
        }

        // ───────── la zona: los corrales que le marcás (23/12, pedido del usuario: «asignarle una zona al empleado») ─────────
        [Test]
        public void La_zona_puede_tener_varios_corrales()
        {
            var s = Con(2); s.plantas[1] = 4; s.plantas[2] = 4;
            Assert.IsTrue(Peones.Libre(s, 0));
            Assert.IsTrue(Peones.Alternar(s, 0, 0));
            Assert.IsTrue(Peones.Alternar(s, 0, 2));
            Assert.IsTrue(Peones.Marcado(s, 0, 0));
            Assert.IsFalse(Peones.Marcado(s, 0, 1));
            Assert.IsTrue(Peones.Marcado(s, 0, 2));
            Assert.IsFalse(Peones.Libre(s, 0));
            Assert.IsTrue(Peones.Libre(s, 1), "la zona es de cada uno");
        }

        [Test]
        public void Desmarcar_el_ultimo_corral_lo_deja_libre()
        {
            var s = Con(1); s.plantas[1] = 4;
            Peones.Alternar(s, 0, 0); Peones.Alternar(s, 0, 1);
            Assert.IsTrue(Peones.Alternar(s, 0, 0));
            Assert.IsFalse(Peones.Marcado(s, 0, 0));
            Assert.IsFalse(Peones.Libre(s, 0));
            Assert.IsTrue(Peones.Alternar(s, 0, 1));
            Assert.IsTrue(Peones.Libre(s, 0));
        }

        [Test]
        public void No_se_marca_un_corral_cerrado_ni_a_alguien_sin_contratar()
        {
            var s = Con(1);
            Assert.IsFalse(Peones.Alternar(s, 0, 3), "cerrado");
            Assert.IsFalse(Peones.Alternar(s, 0, 99));
            Assert.IsFalse(Peones.Alternar(s, 0, -1));
            Assert.IsFalse(Peones.Alternar(s, 1, 0), "sin contratar");
            Assert.IsTrue(Peones.Libre(s, 0));
        }

        [Test]
        public void Con_zona_solo_elige_plantas_de_sus_corrales()
        {
            var c = new[] { C(1, 0, 0, valor: 50), C(9, 0, 2), C(4, 0, 3), C(2, 0, 1, valor: 30) };
            Assert.AreEqual(0, Peones.Elegir(c, 0, 0), "libre: la que más paga");
            Assert.AreEqual(2, Peones.Elegir(c, 0, 0, zona: (1 << 2) | (1 << 3)), "de las de su zona, la que más rinde por metro");
            Assert.AreEqual(1, Peones.Elegir(c, 20, 0, zona: (1 << 2) | (1 << 3)));
            Assert.AreEqual(-1, Peones.Elegir(c, 0, 0, zona: 1 << 5), "nada maduro en su zona: espera");
        }

        [Test]
        public void Sin_nada_maduro_espera_en_el_corral_de_su_zona_que_le_queda_mas_cerca()
        {
            int zona = (1 << 0) | (1 << 5);
            Assert.AreEqual(0, Peones.CorralDeEspera(zona, Corrales.Tranquera(0) + new Vector2(1, 1)));
            Assert.AreEqual(5, Peones.CorralDeEspera(zona, Corrales.Tranquera(5) + new Vector2(1, 1)));
            Assert.AreEqual(5, Peones.CorralDeEspera(1 << 5, Corrales.Tranquera(0)), "con uno solo, ese");
            Assert.AreEqual(-1, Peones.CorralDeEspera(0, Vector2.zero), "libre no espera en ningún corral");
        }

        [Test]
        public void La_ficha_dice_la_zona_con_los_nombres_de_los_corrales()
        {
            var s = Con(1); s.plantas[1] = 4; s.plantas[2] = 4;
            StringAssert.Contains("cualquier corral", Peones.ZonaTexto(s, 0));
            Peones.Alternar(s, 0, 1);
            Assert.AreEqual($"Fijo en {Razas.Nombres[1]}. Si no hay nada maduro, espera ahí.", Peones.ZonaTexto(s, 0));
            Peones.Alternar(s, 0, 0);
            Assert.AreEqual($"Su zona: {Razas.Nombres[0]} y {Razas.Nombres[1]}. Si no hay nada maduro, espera en el más cercano.", Peones.ZonaTexto(s, 0));
            Peones.Alternar(s, 0, 2);
            StringAssert.Contains($"{Razas.Nombres[0]}, {Razas.Nombres[1]} y {Razas.Nombres[2]}", Peones.ZonaTexto(s, 0));
        }

        [Test]
        public void Una_partida_con_corral_fijo_pasa_a_una_zona_de_ese_corral()
        {
            // así se guardaba hasta el 23/12: un solo corral por empleado, -1 = libre
            var s = GameState.FromJson("{\"lvKeys\":[\"emp\"],\"lvVals\":[3],\"plantas\":[4,4,4,0,0,0],\"corralDe\":[2,-1,0,-1,-1,-1,-1]}");
            Assert.IsTrue(Peones.Marcado(s, 0, 2));
            Assert.IsFalse(Peones.Marcado(s, 0, 0));
            Assert.IsTrue(Peones.Libre(s, 1));
            Assert.IsTrue(Peones.Marcado(s, 2, 0));
            // y al volver a guardar y leer no se vuelve a pisar lo que cambiaste
            Peones.Alternar(s, 0, 2); Peones.Alternar(s, 0, 1);
            var t = GameState.FromJson(JsonUtility.ToJson(s));
            Assert.IsFalse(Peones.Marcado(t, 0, 2));
            Assert.IsTrue(Peones.Marcado(t, 0, 1));
        }

        // ───────── asignar: un solo corral, o libre ─────────
        [Test]
        public void Se_asigna_a_un_corral_abierto_o_a_libre()
        {
            var s = Con(2); s.plantas[1] = 1;
            Peones.Alternar(s, 0, 0);
            Assert.IsTrue(Peones.Asignar(s, 0, 1));
            Assert.IsTrue(Peones.Marcado(s, 0, 1));
            Assert.IsFalse(Peones.Marcado(s, 0, 0), "asignar lo deja solo en ese");
            Assert.IsTrue(Peones.Asignar(s, 0, -1));
            Assert.IsTrue(Peones.Libre(s, 0));
        }

        [Test]
        public void No_se_asigna_a_un_corral_cerrado_ni_a_uno_que_no_existe()
        {
            var s = Con(2);
            Assert.IsFalse(Peones.Asignar(s, 0, 3));          // cerrado
            Assert.IsFalse(Peones.Asignar(s, 0, 99));
            Assert.IsFalse(Peones.Asignar(s, 0, -2));
            Assert.IsTrue(Peones.Libre(s, 0));
        }

        [Test]
        public void No_se_asigna_a_alguien_que_no_esta_contratado()
        {
            var s = Con(1);
            Assert.IsFalse(Peones.Asignar(s, 1, 0));
            Assert.IsFalse(Peones.Asignar(s, -1, 0));
        }

        static Peones.Cand C(float x, float z, int corral, float valor = 1) =>
            new Peones.Cand { x = x, z = z, valor = valor, lista = true, libre = true, corral = corral };

        [Test]
        public void Con_corral_fijo_solo_elige_plantas_de_ese_corral()
        {
            var c = new[] { C(1, 0, 0, valor: 50), C(9, 0, 2) };
            Assert.AreEqual(0, Peones.Elegir(c, 0, 0));
            Assert.AreEqual(1, Peones.Elegir(c, 0, 0, zona: 1 << 2));
        }

        [Test]
        public void Con_corral_fijo_y_nada_maduro_ahi_se_queda_esperando()
        {
            var c = new[] { C(1, 0, 0) };
            Assert.AreEqual(-1, Peones.Elegir(c, 0, 0, zona: 1 << 1));
        }

        [Test]
        public void Espera_adentro_de_su_corral()
        {
            for (int k = 0; k < Razas.Count; k++) Assert.AreEqual(k, Corrales.En(Peones.Espera(k)), $"corral {k}");
        }

        // ───────── mejora de ritmo ─────────
        [Test]
        public void El_ritmo_cuesta_mas_en_cada_nivel_y_mas_en_los_ultimos_contratados()
        {
            var s = Con(3, 1e7f);
            float a = Peones.CostoRitmo(s, 0);
            Assert.Greater(a, 0);
            Peones.MejorarRitmo(s, 0);
            Assert.Greater(Peones.CostoRitmo(s, 0), a);
            Assert.Greater(Peones.CostoRitmo(s, 2), Peones.CostoRitmo(new GameState(), 0));
        }

        [Test]
        public void Mejorar_el_ritmo_cobra_y_acelera_la_cosecha()
        {
            var s = Con(1, 1000);
            float costo = Peones.CostoRitmo(s, 0), antes = Peones.Cosecha(s, 0);
            Assert.IsTrue(Peones.MejorarRitmo(s, 0));
            Assert.AreEqual(1000 - costo, s.money, 1e-3f);
            Assert.Less(Peones.Cosecha(s, 0), antes);
            Assert.Greater(Peones.PasoDe(s, 0), Peones.PasoDe(Con(1), 0));
        }

        [Test]
        public void Sin_plata_no_se_mejora()
        {
            var s = Con(1, 1);
            Assert.IsFalse(Peones.MejorarRitmo(s, 0));
            Assert.AreEqual(0, Peones.Ritmo(s, 0));
            Assert.AreEqual(1, s.money, 1e-5f);
        }

        [Test]
        public void El_ritmo_tiene_tope()
        {
            var s = Con(1, 1e9f);
            for (int i = 0; i < Peones.RitmoMax; i++) Assert.IsTrue(Peones.MejorarRitmo(s, 0), $"nivel {i}");
            Assert.IsFalse(Peones.MejorarRitmo(s, 0));
            Assert.AreEqual(Peones.RitmoMax, Peones.Ritmo(s, 0));
            Assert.IsTrue(float.IsPositiveInfinity(Peones.CostoRitmo(s, 0)));
        }

        [Test]
        public void No_se_mejora_a_alguien_que_no_esta_contratado()
        {
            var s = Con(1, 1e9f);
            Assert.IsFalse(Peones.MejorarRitmo(s, 1));
        }

        [Test]
        public void Todos_cosechan_igual_de_entrada_y_el_dron_acelera_a_todos()
        {
            var s = Con(6);
            Assert.AreEqual(Peones.Cosecha(s, 0), Peones.Cosecha(s, 3), 1e-5f);
            float antes = Peones.Cosecha(s, 2);
            s.Give("dron");
            Assert.Less(Peones.Cosecha(s, 2), antes);
        }

        [Test]
        public void Usain_Bong_camina_mas_rapido_que_el_resto()
        {
            var s = Con(6);
            int bong = System.Array.FindIndex(Peones.Plantel, a => a.Nombre == "Usain Bong");
            Assert.GreaterOrEqual(bong, 0);
            Assert.Greater(Peones.PasoDe(s, bong), Peones.PasoDe(s, 1));
        }

        // ───────── plata por segundo ─────────
        [Test]
        public void Cobrar_suma_a_lo_hecho_por_cada_uno()
        {
            var s = Con(2);
            Peones.Cobrar(s, 1, 10); Peones.Cobrar(s, 1, 5); Peones.Cobrar(s, 0, 2);
            Assert.AreEqual(15, Peones.Hecho(s, 1), 1e-5f);
            Assert.AreEqual(2, Peones.Hecho(s, 0), 1e-5f);
            Peones.Cobrar(s, 9, 100);                         // fuera de rango: no rompe
        }

        [Test]
        public void La_tasa_arranca_en_cero()
        {
            Assert.AreEqual(0, new Tasa(5).PorSegundo(5), 1e-6f);
        }

        [Test]
        public void La_tasa_promedia_los_ultimos_60_segundos()
        {
            var t = new Tasa(0);
            for (int s = 10; s <= 120; s += 10) t.Sumar(s, 30);
            // en (60, 120] entraron 6 cobros de 30
            Assert.AreEqual(180f / 60f, t.PorSegundo(120), 1e-4f);
        }

        [Test]
        public void La_tasa_no_se_dispara_con_el_primer_cobro()
        {
            var t = new Tasa(100);
            t.Sumar(102, 40);
            Assert.AreEqual(40f / Tasa.Minimo, t.PorSegundo(102), 1e-4f);
        }

        [Test]
        public void La_tasa_baja_si_deja_de_cobrar()
        {
            var t = new Tasa(0);
            t.Sumar(30, 60);
            float antes = t.PorSegundo(60);
            Assert.Greater(antes, 0);
            Assert.AreEqual(0, t.PorSegundo(200), 1e-6f);
        }

        [TestCase(0f, "$0/s"), TestCase(2.44f, "$2,4/s"), TestCase(37.8f, "$38/s"), TestCase(1234.6f, "$1.235/s")]
        public void La_tasa_se_lee_corta(float v, string esperado) => Assert.AreEqual(esperado, HudLogic.PorSegundo(v));
    }
}
