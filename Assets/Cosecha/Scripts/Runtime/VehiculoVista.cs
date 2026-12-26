// La bici o el cuatriciclo en la escena (Vehiculos.cs). Estacionado queda donde lo dejaste (la bici apoyada en la pata,
// con el manillar torcido); andando sigue los pies del jugador, mira al rumbo, se acuesta al doblar, copia la pendiente
// del terreno, gira las ruedas lo que avanza y tuerce el manillar. VehiculosVista.cs los junta.
// Va en su propio archivo: Unity necesita un MonoBehaviour por archivo para guardarlo en la escena.
using UnityEngine;

namespace Cosecha
{
    public sealed class VehiculoVista : MonoBehaviour
    {
        public Vehiculo tipo;
        [Tooltip("Lo que se acuesta al doblar: el modelo entero, con el pivote en el piso.")]
        public Transform cuerpo;
        [Tooltip("Gira con el manillar (la horquilla y la rueda de adelante de la bici cuelgan de acá).")]
        public Transform manillar;
        [Tooltip("Todas las ruedas: giran lo que avanza el vehículo.")]
        public Transform[] ruedas;
        [Tooltip("De esas, las que además doblan y no cuelgan del manillar (las de adelante del cuatri).")]
        public Transform[] ruedasQueDoblan;
        [Tooltip("Dónde va sentado el jugador y dónde agarra (para el cuerpo en tercera persona).")]
        public Transform asiento, punoI, punoD, pedalI, pedalD;
        [Tooltip("El hueco del cajón (Carga en el FBX): ahí viaja la aspiradora mientras la mano va en el puño. Opcional.")]
        public Transform carga;
        [Tooltip("El plato de la bici: gira más lento que las ruedas y lleva los pedales.")]
        public Transform plato;
        [Tooltip("La pata de la bici: se ve solo estacionada.")]
        public GameObject pata;
        public Collider choque;

        public const float PataBici = 9f;        // grados que queda acostada la bici estacionada
        public const float ManillarBici = 24f;   // y lo que le queda torcido el manillar
        public const float LibreParaChocar = 0.5f;   // el choque vuelve cuando el jugador se alejó esto del bulto
        public const float PlatoPorRueda = 0.38f;    // vueltas del plato por vuelta de rueda
        public const float TopeBici = 35f, TopeCuatri = 25f;   // grados que dobla la dirección sin que nada se toque (vehiculos.py)
        public const float EjePropio = 35f;          // si la dirección viene inclinada menos que esto, gira sobre su propio eje

        public bool Montado { get; private set; }
        public float Rumbo { get; private set; }             // radianes, como el yaw del jugador
        public Vector3 Pos => transform.position;
        public float Pedal => giroRueda * PlatoPorRueda * Mathf.Deg2Rad;   // el ángulo del plato (radianes)

        Quaternion[] ruedaRest; Vector3[] ruedaEje, ruedaArriba; bool[] dobla;
        Quaternion manillarRest, platoRest; Vector3 manillarEje, platoEje;
        float lean, cabeceo, giroRueda, manillarA, salto = -1;
        Manejo manejo;
        bool listo;

        void Awake() => Medir();

        // Los ejes se miden con el modelo derecho: así sirve cualquier FBX, mire para donde mire cada pieza.
        void Medir()
        {
            if (listo) return;
            listo = true; manejo = Vehiculos.Perfil(tipo);
            int n = ruedas != null ? ruedas.Length : 0;
            ruedaRest = new Quaternion[n]; ruedaEje = new Vector3[n]; ruedaArriba = new Vector3[n]; dobla = new bool[n];
            for (int i = 0; i < n; i++)
            {
                var r = ruedas[i]; if (!r) continue;
                ruedaRest[i] = r.localRotation;
                ruedaEje[i] = r.InverseTransformDirection(transform.right);
                ruedaArriba[i] = r.InverseTransformDirection(transform.up);
                if (ruedasQueDoblan != null) foreach (var d in ruedasQueDoblan) if (d == r) dobla[i] = true;
            }
            if (manillar)
            {
                // la dirección de una bici viene inclinada: gira sobre su propio eje (el suyo que más mira para arriba), no sobre la vertical
                manillarRest = manillar.localRotation; manillarEje = manillar.InverseTransformDirection(transform.up);
                Vector3 mejor = manillarEje; float ang = EjePropio;
                foreach (var e in new[] { Vector3.up, Vector3.down, Vector3.forward, Vector3.back, Vector3.right, Vector3.left })
                {
                    float a = Vector3.Angle(e, manillarEje);
                    if (a < ang) { ang = a; mejor = e; }
                }
                manillarEje = mejor;
            }
            if (plato) { platoRest = plato.localRotation; platoEje = plato.InverseTransformDirection(transform.right); }
            Rumbo = transform.eulerAngles.y * Mathf.Deg2Rad;
        }

        // Lo deja quieto en un lugar, apoyado en el piso.
        public void Estacionar(Vector3 pos, float rumbo, bool saltito)
        {
            Medir();
            Montado = false; Rumbo = rumbo; if (pata) pata.SetActive(true);
            pos.y = Piso(pos);
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, rumbo * Mathf.Rad2Deg, 0));
            if (saltito) salto = 0;
        }

        public void Montar(bool si) { Medir(); Montado = si; if (si && choque) choque.enabled = false; if (pata) pata.SetActive(!si); }

        static float Piso(Vector3 p) => GroundShape.Height(p.x, p.z);

        // Cada cuadro, después de que se movió el jugador.
        public void Seguir(PlayerController pl, float dt)
        {
            Medir();
            float k = 1 - Mathf.Exp(-12f * dt);
            float quieroLean, quieroManillar;
            if (Montado && pl)
            {
                var m = pl.marcha; var p = pl.transform.position;
                Rumbo = m.rumbo;
                float piso = Piso(p);
                // en el piso las ruedas apoyan en el terreno; en el aire (un desnivel) va con los pies
                p.y = pl.Grounded ? Mathf.Lerp(transform.position.y, piso, 1 - Mathf.Exp(-30f * dt)) : Mathf.Max(piso, p.y);
                var f = Vehiculos.Rumbo(Rumbo); float medio = manejo.Largo * 0.4f;
                float adelante = GroundShape.Height(p.x + f.x * medio, p.z + f.y * medio), atras = GroundShape.Height(p.x - f.x * medio, p.z - f.y * medio);
                cabeceo = Mathf.Lerp(cabeceo, -Mathf.Atan2(adelante - atras, 2 * medio) * Mathf.Rad2Deg, k);
                transform.SetPositionAndRotation(p, Quaternion.Euler(cabeceo, Rumbo * Mathf.Rad2Deg, 0));
                giroRueda = Vehiculos.GiroRueda(m.rodado, manejo.Rueda);
                quieroLean = m.inclina; quieroManillar = m.manillar;
            }
            else
            {
                quieroLean = tipo == Vehiculo.Bici ? -PataBici : 0;
                quieroManillar = tipo == Vehiculo.Bici ? -ManillarBici : 0;
                cabeceo = Mathf.Lerp(cabeceo, 0, k);
                var e = transform.eulerAngles; transform.rotation = Quaternion.Euler(cabeceo, e.y, 0);
                if (choque && !choque.enabled && pl)
                {
                    // vuelve a chocar recién cuando el jugador salió del bulto: bajarte nunca te deja trabado
                    var q = transform.InverseTransformPoint(pl.transform.position);
                    float dx = Mathf.Max(Mathf.Abs(q.x) - manejo.Ancho * 0.5f, 0), dz = Mathf.Max(Mathf.Abs(q.z) - manejo.Largo * 0.5f, 0);
                    if (dx * dx + dz * dz > LibreParaChocar * LibreParaChocar || Mathf.Abs(q.y) > 3f) choque.enabled = true;
                }
            }
            float tope = tipo == Vehiculo.Bici ? TopeBici : TopeCuatri;
            lean = Mathf.Lerp(lean, quieroLean, k); manillarA = Mathf.Lerp(manillarA, Mathf.Clamp(quieroManillar, -tope, tope), k);
            float brinco = 0;
            if (salto >= 0) { salto += dt; brinco = Mathf.Abs(Mathf.Sin(salto * 9f)) * 0.22f * Mathf.Exp(-salto * 5f); if (salto > 1f) salto = -1; }
            if (cuerpo) { cuerpo.localRotation = Quaternion.Euler(0, 0, -lean); cuerpo.localPosition = Vector3.up * brinco; }
            if (manillar) manillar.localRotation = manillarRest * Quaternion.AngleAxis(manillarA, manillarEje);
            if (plato) plato.localRotation = platoRest * Quaternion.AngleAxis(giroRueda * PlatoPorRueda, platoEje);
            for (int i = 0; i < ruedaRest.Length; i++)
            {
                var r = ruedas[i]; if (!r) continue;
                var q = ruedaRest[i];
                if (dobla[i]) q *= Quaternion.AngleAxis(manillarA * 0.7f, ruedaArriba[i]);
                r.localRotation = q * Quaternion.AngleAxis(giroRueda, ruedaEje[i]);
            }
        }
    }
}
