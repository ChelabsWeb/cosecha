// La radio del mostrador a la vista (Radio.fbx, radio.py): el parlante late con la música, la antena se hamaca,
// la aguja del dial y la perilla van a la emisora del tema que suena, el piloto se prende y salen notas flotando.
// Apagada queda quieta y oscura. También es la que anuncia el tema cuando cambia solo.
using UnityEngine;

namespace Cosecha
{
    public sealed class RadioVista : MonoBehaviour
    {
        public Musica musica;
        public Transform modelo;                 // todo lo que baila
        public Transform parlante, antena, perillaDial, perillaVolumen, aguja, notas;
        public Renderer luz;
        public GameObject[] notaModelos;         // las notas que salen flotando (Nota.fbx, Nota2.fbx)

        // Ejes locales de cada pieza, como quedaron al importar el FBX (los pone SceneBuilder.Radio.cs).
        public Vector3 agujaEje = Vector3.right;     // hacia dónde corre la aguja, en el espacio de su padre
        public float agujaRecorrido = 0.1f;          // metros de punta a punta del dial
        public Vector3 perillaEje = Vector3.forward; // el eje de las perillas
        public Vector3 antenaEje = Vector3.forward;  // sobre cuál se hamaca la antena
        public Color pilotoPrendido = new Color(1f, 0.42f, 0.16f), pilotoApagado = new Color(0.16f, 0.07f, 0.05f);

        const int Notas = 6;
        const float NotaVida = 2.1f, NotaCada = 0.62f, NotaSube = 0.55f;

        Vector3 escalaModelo, escalaParlante, posAguja;
        Quaternion rotAntena, rotDial, rotVolumen;
        float dial = 0.5f, vol, late, notaT;
        Transform[] nota; float[] notaEdad; Vector3[] notaDesde, notaEscala; int notaSig;
        MaterialPropertyBlock mpb;

        void Start()
        {
            if (modelo) escalaModelo = modelo.localScale;
            if (parlante) escalaParlante = parlante.localScale;
            if (aguja) posAguja = aguja.localPosition;
            if (antena) rotAntena = antena.localRotation;
            if (perillaDial) rotDial = perillaDial.localRotation;
            if (perillaVolumen) rotVolumen = perillaVolumen.localRotation;
            mpb = new MaterialPropertyBlock();
            if (musica) { dial = Radio.Dial(musica.Actual, musica.Total); musica.AlPasar += Anunciar; }
            ArmarNotas();
        }

        void OnDestroy() { if (musica) musica.AlPasar -= Anunciar; }

        // El tema cambió solo: lo dice la radio, salvo que esté todo callado.
        void Anunciar(string rotulo)
        {
            if (musica.muted || rotulo == null) return;
            var g = Game.I;
            if (g && g.hud) g.hud.Toast(rotulo, 3.5f);
        }

        void ArmarNotas()
        {
            if (notaModelos == null || notaModelos.Length == 0 || !notas) return;
            nota = new Transform[Notas]; notaEdad = new float[Notas]; notaDesde = new Vector3[Notas]; notaEscala = new Vector3[Notas];
            for (int i = 0; i < Notas; i++)
            {
                var pf = notaModelos[i % notaModelos.Length]; if (!pf) continue;
                // la nota cuelga de un sostén: así conserva el giro con el que vino del FBX y lo que se anima es el sostén
                var n = new GameObject("Nota" + i).transform; n.SetParent(transform, false);
                Instantiate(pf, n);
                notaEscala[i] = Vector3.one; n.gameObject.SetActive(false);
                foreach (var r in n.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
                nota[i] = n; notaEdad[i] = -1f;
            }
        }

        void Update()
        {
            if (!musica) return;
            float dt = Time.deltaTime; if (dt <= 0f) return;   // en pausa queda como estaba
            bool suena = musica.Prendida && !musica.muted;
            float t = Time.time;
            late = suena ? musica.Pulso : Mathf.MoveTowards(late, 0f, dt * 4f);
            vol = Mathf.MoveTowards(vol, musica.Prendida ? 1f : 0f, dt * 3f);
            dial = Mathf.Lerp(dial, Radio.Dial(musica.Actual, musica.Total), 1f - Mathf.Exp(-dt * 7f));

            if (modelo) modelo.localScale = Vector3.Scale(escalaModelo, new Vector3(1f - 0.012f * late, 1f + 0.03f * late, 1f - 0.012f * late));
            if (parlante) parlante.localScale = escalaParlante * (1f + 0.14f * late);
            if (antena) antena.localRotation = rotAntena * Quaternion.AngleAxis(vol * (Mathf.Sin(t * 2.3f) * 2.5f + late * 5f), antenaEje);
            if (aguja) aguja.localPosition = posAguja + agujaEje.normalized * ((dial - 0.5f) * agujaRecorrido);
            if (perillaDial) perillaDial.localRotation = rotDial * Quaternion.AngleAxis(dial * 300f, perillaEje);
            if (perillaVolumen) perillaVolumen.localRotation = rotVolumen * Quaternion.AngleAxis(vol * 140f, perillaEje);
            if (luz)
            {
                var c = Color.Lerp(pilotoApagado, pilotoPrendido, vol);
                mpb.SetColor("_BaseColor", c); mpb.SetColor("_EmissionColor", c * (vol * (1.2f + 0.8f * late)));
                luz.SetPropertyBlock(mpb);
            }
            NotasTick(dt, suena);
        }

        // Una nota cada tanto mientras suena: sube hamacándose, crece y se achica.
        void NotasTick(float dt, bool suena)
        {
            if (nota == null) return;
            if (suena && musica.Pulso > 0.05f)
            {
                notaT -= dt;
                if (notaT <= 0f)
                {
                    notaT = NotaCada * (1.25f - 0.5f * musica.Pulso);
                    int i = notaSig; notaSig = (notaSig + 1) % Notas;
                    if (nota[i]) { notaEdad[i] = 0f; notaDesde[i] = transform.InverseTransformPoint(notas.position); nota[i].gameObject.SetActive(true); }
                }
            }
            for (int i = 0; i < Notas; i++)
            {
                if (!nota[i] || notaEdad[i] < 0f) continue;
                notaEdad[i] += dt;
                float k = notaEdad[i] / NotaVida;
                if (k >= 1f) { notaEdad[i] = -1f; nota[i].gameObject.SetActive(false); continue; }
                float lado = (i % 2 == 0 ? 1f : -1f) * (0.06f + 0.03f * (i % 3));
                float vaiven = Mathf.Sin(k * Mathf.PI * 2.2f + i);
                nota[i].localPosition = notaDesde[i] + new Vector3(lado * k * 2.2f + vaiven * 0.035f, NotaSube * k * (2f - k) * 0.75f, 0.05f * k);
                nota[i].localRotation = Quaternion.Euler(0f, 0f, vaiven * 16f);
                nota[i].localScale = notaEscala[i] * (Mathf.Sin(Mathf.Clamp01(k * 1.15f) * Mathf.PI) * 0.9f + 0.1f * (1f - k));
            }
        }
    }
}
