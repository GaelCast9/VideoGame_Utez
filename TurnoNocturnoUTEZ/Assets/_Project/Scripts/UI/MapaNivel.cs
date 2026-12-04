using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// El mapa del nivel (2026-11-22, pedido del usuario: "un tipo mapa para saber más cositas").
/// M (o la cruceta arriba en el control) lo abre y lo cierra. Tiene la forma de un plano de
/// evacuación, como el que cuelga junto a la entrada de cada edificio:
///   · el plano sale del NavMesh (<see cref="PlanoNivel"/>): pasillos, salas y escalera;
///   · las dos plantas lado a lado (o una arriba de otra, lo que se vea más grande);
///   · USTED ESTÁ AQUÍ, con una flecha hacia donde miras;
///   · el OBJETIVO (círculo rojo que late, con la distancia) y la SALIDA (en verde);
///   · los nombres de las salas (las de <see cref="CargadorSalas"/>) y los escondites.
/// El juego NO se pausa mientras se mira: la entidad sigue moviéndose.
/// La agrega <see cref="LevelBootstrap"/> junto con <see cref="GuiaNivel"/>.
/// </summary>
public class MapaNivel : MonoBehaviour
{
    public static bool Abierto { get; private set; }

    [System.Serializable]
    public struct Etiqueta
    {
        public Vector3 pos;
        public string texto;
    }

    [SerializeField] Etiqueta[] salasDelNivel = System.Array.Empty<Etiqueta>();
    public void ConfigurarSalas(Etiqueta[] salas) => salasDelNivel = salas;

    readonly List<Etiqueta> _salas = new();
    readonly List<Vector3> _escondites = new();
    Transform _jugador;
    float _abiertoDesde;

    static Texture2D s_flecha, s_aro, s_disco;

    static readonly Color Fondo = new(0.70f, 0.66f, 0.57f, 1f);
    static readonly Color TintaC = new(0.15f, 0.13f, 0.12f, 1f);
    static readonly Color Verde = new(0.05f, 0.48f, 0.24f, 1f);
    static readonly Color Escondite = new(0.16f, 0.36f, 0.36f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() => Abierto = false;

    void OnDestroy() => Abierto = false;

    void Update()
    {
        Keyboard kb = Keyboard.current;
        bool tecla = (kb != null && kb.mKey.wasPressedThisFrame) || Mando.Mapa;
        if (tecla)
            Alternar();
    }

    /// <summary>Abre o cierra el plano, como la tecla M (también lo usa el modo presentación).</summary>
    public void Alternar()
    {
        if (!Abierto && !SePuede())
            return;

        Abierto = !Abierto;
        SonidosJuego.Clic();
        if (Abierto)
            Preparar();
    }

    /// <summary>Cuándo se puede abrir (y cuándo se dibuja si ya estaba abierto).</summary>
    static bool SePuede()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.IsPaused || gm.BlockGameplayInput)) return false;
        if (Time.timeScale <= 0.01f) return false;
        return !Prologo.Abierto && !InventarioUI.IsOpen && !AtrapadaJugador.Activa;
    }

    void Preparar()
    {
        _abiertoDesde = Time.unscaledTime;
        if (_jugador == null)
        {
            PlayerMotor m = FindAnyObjectByType<PlayerMotor>();
            if (m != null) _jugador = m.transform;
        }

        _salas.Clear();
        _salas.AddRange(salasDelNivel);
        CargadorSalas cargador = CargadorSalas.Instancia != null ? CargadorSalas.Instancia : FindAnyObjectByType<CargadorSalas>();
        if (cargador != null)
        {
            foreach (CargadorSalas.Sala s in cargador.Salas)
            {
                if (string.IsNullOrEmpty(s.escena)) continue;
                // la altura de la sala es la de su piso (el fondo de la caja)
                var p = new Vector3(s.centro.x, s.centro.y - s.tam.y * 0.5f + 0.3f, s.centro.z);
                string nombre = NombreSala(s.escena);
                bool repetida = false;
                foreach (Etiqueta e in _salas)
                    if (e.texto == nombre && (e.pos - p).sqrMagnitude < 4f) repetida = true;
                if (!repetida)
                    _salas.Add(new Etiqueta { pos = p, texto = nombre });
            }
        }

        if (SceneManager.GetActiveScene().name == "Level_03")
        {
            // zonas del exterior (comprobadas con rayos: Lote, Andador, Terreno, Vialidad)
            _salas.Add(new Etiqueta { pos = new Vector3(0f, -0.7f, 50f), texto = "Estacionamiento" });
            _salas.Add(new Etiqueta { pos = new Vector3(14f, 0f, 35f), texto = "Andador" });
            _salas.Add(new Etiqueta { pos = new Vector3(-2f, 0f, 24f), texto = "Jardín" });
            _salas.Add(new Etiqueta { pos = new Vector3(-30f, -0.7f, 57f), texto = "Vialidad" });
        }
        // (2026-11-28) las puertas de los edificios, con su estado, del lado de la explanada
        foreach (BuildingPortalDoor puerta in FindObjectsByType<BuildingPortalDoor>())
        {
            Campana.Edificio e = puerta.Edificio;
            if (e == null || !puerta.isActiveAndEnabled) continue;
            string estado = puerta.EstadoActual == BuildingPortalDoor.Estado.Evacuado ? "evacuado"
                : puerta.EstadoActual == BuildingPortalDoor.Estado.Abierta ? "abierto" : "cerrado";
            Vector3 afuera = -puerta.transform.forward;
            afuera.y = 0f;
            _salas.Add(new Etiqueta { pos = puerta.transform.position + afuera.normalized * 1.8f, texto = e.nombre + " · " + estado });
        }
        TableroEvacuacion tablero = FindAnyObjectByType<TableroEvacuacion>();
        if (tablero != null)
            _salas.Add(new Etiqueta { pos = tablero.transform.position, texto = "Tablero" });

        ElectricalPanel gabinete = FindAnyObjectByType<ElectricalPanel>();
        if (gabinete != null && gabinete.isActiveAndEnabled)
            _salas.Add(new Etiqueta { pos = gabinete.transform.position + new Vector3(0f, -1f, -2.2f), texto = "Gabinete eléctrico" });

        _escondites.Clear();
        foreach (HideSpot h in FindObjectsByType<HideSpot>())
            if (h.isActiveAndEnabled) _escondites.Add(h.transform.position);
    }

    static string NombreSala(string escena)
    {
        switch (escena)
        {
            case "Lab_Computo": return "Lab. de cómputo";
            case "Lab_Computo_P2": return "Laboratorio";
            case "Vestibulo": return "Vestíbulo";
            case "Pasillo_P2": return "Pasillo";
            case "Bano_Mujeres":
            case "Bano_Mujeres_P2": return "Baños";
            case "Ala_Soporte": return "Ala de Soporte";
            default: return escena.Replace('_', ' ');
        }
    }

    // ------------------------------------------------------------------ dibujo

    void OnGUI()
    {
        if (!Abierto || !SePuede())
            return;

        GUI.depth = -40;      // encima del HUD y de los avisos
        TemaUI.Usar();
        PlanoNivel plano = PlanoNivel.Actual;
        Texturas();

        float aparecer = Mathf.Clamp01((Time.unscaledTime - _abiertoDesde) / 0.18f);
        TemaUI.Velo(new Color(0.01f, 0.01f, 0.015f, 0.72f * aparecer));
        float ancho = TemaUI.Escalar(out float alto);
        Color antes = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, aparecer);

        // la hoja
        var hoja = new Rect(50f, 36f, ancho - 100f, alto - 72f);
        Pintar(hoja, Fondo);
        Marco(hoja, TintaC, 3f);

        string escena = SceneManager.GetActiveScene().name;
        bool afuera = escena == "Level_03";
        var titulo = new GUIStyle(TemaUI.Titulo) { fontSize = 34 };
        titulo.normal.textColor = TintaC;
        GUI.Label(new Rect(hoja.x + 28f, hoja.y + 14f, hoja.width - 56f, 44f), afuera ? "PLANO DEL ESTACIONAMIENTO" : "PLANO DE EVACUACIÓN", titulo);
        var sub = new GUIStyle(GUI.skin.label) { fontSize = 17, font = TemaUI.FuenteFuerte, alignment = TextAnchor.MiddleRight };
        sub.normal.textColor = TintaC;
        GUI.Label(new Rect(hoja.x + 28f, hoja.y + 18f, hoja.width - 56f, 30f), TemaUI.NombreNivel(escena).ToUpperInvariant(), sub);

        GuiaNivel guia = GuiaNivel.Instancia;
        var objetivo = new GUIStyle(GUI.skin.label) { fontSize = 19, font = TemaUI.FuenteFuerte };
        objetivo.normal.textColor = TemaUI.Vino;
        if (guia != null && !string.IsNullOrEmpty(guia.Objetivo))
        {
            float dist = guia.DistanciaAlDestino();
            string d = dist >= 0f ? $"   ·   a {dist:0} m" : string.Empty;
            GUI.Label(new Rect(hoja.x + 28f, hoja.y + 58f, hoja.width - 56f, 28f), "OBJETIVO: " + guia.Objetivo + d, objetivo);
        }

        var area = new Rect(hoja.x + 28f, hoja.y + 96f, hoja.width - 56f, hoja.height - 96f - 62f);
        if (plano.Vacio)
        {
            GUI.Label(area, "Este nivel no tiene plano.", sub);
        }
        else
        {
            DibujarPlantas(plano, area, guia);
        }

        Leyenda(new Rect(hoja.x + 28f, hoja.yMax - 52f, hoja.width - 56f, 36f));

        GUI.color = antes;
        TemaUI.SinEscala();
    }

    void DibujarPlantas(PlanoNivel plano, Rect area, GuiaNivel guia)
    {
        float mw = plano.MaxX - plano.MinX, mh = plano.MaxZ - plano.MinZ;
        const float Rotulo = 30f, Hueco = 26f;
        var rects = new Rect[plano.Pisos];

        if (plano.Pisos == 1)
        {
            float s = Mathf.Min(area.width / mw, (area.height - Rotulo) / mh);
            rects[0] = Centrado(area.center.x, area.y + Rotulo + (area.height - Rotulo) * 0.5f, mw * s, mh * s);
        }
        else
        {
            float lado = Mathf.Min((area.width - Hueco) * 0.5f / mw, (area.height - Rotulo) / mh);
            float encima = Mathf.Min(area.width / mw, (area.height - Hueco - Rotulo * 2f) * 0.5f / mh);
            if (lado >= encima)
            {
                float w = mw * lado, h = mh * lado, y = area.y + Rotulo + (area.height - Rotulo) * 0.5f;
                rects[0] = Centrado(area.center.x - (w + Hueco) * 0.5f, y, w, h);
                rects[1] = Centrado(area.center.x + (w + Hueco) * 0.5f, y, w, h);
            }
            else
            {
                float w = mw * encima, h = mh * encima, cy = area.center.y + Rotulo * 0.5f;
                rects[1] = Centrado(area.center.x, cy - (h + Hueco + Rotulo) * 0.5f, w, h);
                rects[0] = Centrado(area.center.x, cy + (h + Hueco + Rotulo) * 0.5f, w, h);
            }
        }

        int pisoJugador = _jugador != null ? plano.PisoDe(_jugador.position) : 0;
        var rotulo = new GUIStyle(GUI.skin.label) { fontSize = 16, font = TemaUI.FuenteFuerte };

        for (int f = 0; f < plano.Pisos; f++)
        {
            Rect r = rects[f];
            bool aqui = f == pisoJugador;
            string nombre = plano.Pisos == 1 ? "" : f == 0 ? "PLANTA BAJA" : "PLANTA ALTA";
            rotulo.normal.textColor = aqui ? TemaUI.Vino : TintaC;
            GUI.Label(new Rect(r.x, r.y - Rotulo, r.width, Rotulo - 4f), nombre + (aqui && plano.Pisos > 1 ? "   ·   USTED ESTÁ AQUÍ" : ""), rotulo);
            GUI.DrawTexture(r, plano.Texturas[f], ScaleMode.StretchToFill, true);
            if (aqui && plano.Pisos > 1) Marco(new Rect(r.x - 6f, r.y - 6f, r.width + 12f, r.height + 12f), TemaUI.Vino, 2f);

            DibujarEtiquetas(plano, r, f);
            DibujarMarcas(plano, r, f, pisoJugador, guia);
        }
        Norte(rects[plano.Pisos - 1]);
    }

    static Rect Centrado(float cx, float cy, float w, float h) => new(cx - w * 0.5f, cy - h * 0.5f, w, h);

    static Vector2 APlano(PlanoNivel p, Rect r, Vector3 mundo)
    {
        float u = (mundo.x - p.MinX) / (p.MaxX - p.MinX);
        float v = (mundo.z - p.MinZ) / (p.MaxZ - p.MinZ);
        return new Vector2(r.x + u * r.width, r.y + (1f - v) * r.height);
    }

    void DibujarEtiquetas(PlanoNivel plano, Rect r, int piso)
    {
        var estilo = new GUIStyle(GUI.skin.label) { fontSize = 14, font = TemaUI.FuenteFuerte, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        estilo.normal.textColor = new Color(0.22f, 0.19f, 0.16f, 1f);
        foreach (Etiqueta e in _salas)
        {
            if (plano.PisoDe(e.pos) != piso) continue;
            Vector2 p = APlano(plano, r, e.pos);
            Rotulo(p.x, p.y, e.texto.ToUpperInvariant(), estilo);
        }

        foreach (Vector3 h in _escondites)
        {
            if (plano.PisoDe(h) != piso) continue;
            Vector2 p = APlano(plano, r, h);
            Pintar(new Rect(p.x - 3f, p.y - 5f, 6f, 10f), Escondite);
        }

        estilo.normal.textColor = TintaC;
        estilo.fontSize = 12;
        foreach (Vector3 e in plano.Escaleras)
        {
            Vector2 p = APlano(plano, r, e);
            Rotulo(p.x, p.y + 16f, "ESCALERA", estilo);
        }
    }

    void DibujarMarcas(PlanoNivel plano, Rect r, int piso, int pisoJugador, GuiaNivel guia)
    {
        float t = Time.unscaledTime;
        var etiqueta = new GUIStyle(GUI.skin.label) { fontSize = 14, font = TemaUI.FuenteFuerte, alignment = TextAnchor.MiddleLeft, wordWrap = false };

        // salida
        if (guia != null && guia.TieneSalida && plano.PisoDe(guia.Salida) == piso)
        {
            Vector2 p = APlano(plano, r, guia.Salida);
            var caja = new Rect(p.x - 31f, p.y - 11f, 62f, 22f);
            Pintar(caja, Verde);
            var blanco = new GUIStyle(etiqueta) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
            blanco.normal.textColor = Color.white;
            GUI.Label(caja, SceneManager.GetActiveScene().name == "Level_03" ? "PORTÓN" : "SALIDA", blanco);
        }

        // objetivo: en su planta, un aro que late; en la otra, una nota en la escalera
        if (guia != null && guia.TieneDestino)
        {
            int pisoObjetivo = plano.PisoDe(guia.Destino);
            etiqueta.normal.textColor = TemaUI.Vino;
            if (pisoObjetivo == piso)
            {
                Vector2 p = APlano(plano, r, guia.Destino);
                float s = 26f + 8f * Mathf.Sin(t * 4f);
                Color antes = GUI.color;
                GUI.color = new Color(TemaUI.VinoClaro.r, TemaUI.VinoClaro.g, TemaUI.VinoClaro.b, antes.a);
                GUI.DrawTexture(Centrado(p.x, p.y, s, s), s_aro);
                GUI.DrawTexture(Centrado(p.x, p.y, 9f, 9f), s_disco);
                GUI.color = antes;
                var obj = new GUIStyle(etiqueta) { alignment = TextAnchor.MiddleCenter };
                Rotulo(p.x, p.y - 26f, "OBJETIVO", obj);
            }
            else if (piso == pisoJugador && _jugador != null)
            {
                Vector3? e = plano.EscaleraCercana(_jugador.position);
                if (e.HasValue)
                {
                    Vector2 p = APlano(plano, r, e.Value);
                    var aviso = new GUIStyle(etiqueta) { alignment = TextAnchor.MiddleCenter };
                    Rotulo(p.x, p.y - 22f, pisoObjetivo > piso ? "SUBE: EL OBJETIVO ESTÁ ARRIBA" : "BAJA: EL OBJETIVO ESTÁ ABAJO", aviso);
                }
            }
        }

        // usted está aquí
        if (piso == pisoJugador && _jugador != null)
        {
            Vector2 p = APlano(plano, r, _jugador.position);
            Vector3 frente = _jugador.forward;
            float angulo = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;

            Matrix4x4 m = GUI.matrix;
            GUI.matrix = m * Matrix4x4.TRS(new Vector3(p.x, p.y, 0f), Quaternion.Euler(0f, 0f, angulo), Vector3.one);
            Color antes = GUI.color;
            GUI.color = new Color(TemaUI.Vino.r, TemaUI.Vino.g, TemaUI.Vino.b, antes.a);
            GUI.DrawTexture(new Rect(-11f, -13f, 22f, 26f), s_flecha);
            GUI.color = antes;
            GUI.matrix = m;

            etiqueta.normal.textColor = TemaUI.Vino;
            if (plano.Pisos == 1)
                GUI.Label(new Rect(p.x + 16f, p.y + 4f, 200f, 20f), "USTED ESTÁ AQUÍ", etiqueta);
        }
    }

    void Norte(Rect r)
    {
        var n = new GUIStyle(GUI.skin.label) { fontSize = 16, font = TemaUI.FuenteFuerte, alignment = TextAnchor.MiddleCenter };
        n.normal.textColor = TintaC;
        GUI.Label(new Rect(r.xMax - 30f, r.y - 28f, 24f, 24f), "N", n);
        Color antes = GUI.color;
        GUI.color = new Color(TintaC.r, TintaC.g, TintaC.b, antes.a);
        GUI.DrawTexture(new Rect(r.xMax - 8f, r.y - 26f, 14f, 18f), s_flecha);
        GUI.color = antes;
    }

    void Leyenda(Rect r)
    {
        var estilo = new GUIStyle(GUI.skin.label) { fontSize = 15, font = TemaUI.FuenteFuerte, alignment = TextAnchor.MiddleLeft };
        estilo.normal.textColor = TintaC;
        float x = r.x, cy = r.center.y;

        Color antes = GUI.color;
        GUI.color = new Color(TemaUI.Vino.r, TemaUI.Vino.g, TemaUI.Vino.b, antes.a);
        GUI.DrawTexture(Centrado(x + 9f, cy, 16f, 19f), s_flecha);
        GUI.color = antes;
        GUI.Label(new Rect(x + 24f, cy - 12f, 170f, 24f), "Usted está aquí", estilo);
        x += 180f;

        GUI.color = new Color(TemaUI.VinoClaro.r, TemaUI.VinoClaro.g, TemaUI.VinoClaro.b, antes.a);
        GUI.DrawTexture(Centrado(x + 9f, cy, 20f, 20f), s_aro);
        GUI.color = antes;
        GUI.Label(new Rect(x + 24f, cy - 12f, 120f, 24f), "Objetivo", estilo);
        x += 120f;

        Pintar(new Rect(x, cy - 8f, 26f, 16f), Verde);
        GUI.Label(new Rect(x + 34f, cy - 12f, 100f, 24f), "Salida", estilo);
        x += 110f;

        Pintar(new Rect(x + 6f, cy - 6f, 7f, 12f), Escondite);
        GUI.Label(new Rect(x + 22f, cy - 12f, 120f, 24f), "Escondite", estilo);
        x += 130f;

        Pintar(new Rect(x, cy - 8f, 22f, 16f), new Color(0.74f, 0.68f, 0.58f, 1f));
        GUI.Label(new Rect(x + 30f, cy - 12f, 120f, 24f), "Escalera", estilo);

        var der = new GUIStyle(estilo) { alignment = TextAnchor.MiddleRight };
        GUI.Label(new Rect(r.x, cy - 12f, r.width, 24f), $"{GuiaNivel.TeclaMapa}: cerrar   ·   el juego sigue corriendo", der);
    }

    /// <summary>Texto centrado en (x, y) sobre un recuadro de papel: se lee encima de los muebles.</summary>
    static void Rotulo(float x, float y, string texto, GUIStyle estilo)
    {
        Vector2 t = estilo.CalcSize(new GUIContent(texto));
        var r = new Rect(x - t.x * 0.5f - 4f, y - t.y * 0.5f - 1f, t.x + 8f, t.y + 2f);
        Pintar(r, new Color(0.93f, 0.89f, 0.80f, 0.88f));
        GUI.Label(r, texto, estilo);
    }

    static void Pintar(Rect r, Color c)
    {
        Color antes = GUI.color;
        GUI.color = new Color(c.r, c.g, c.b, c.a * antes.a);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = antes;
    }

    static void Marco(Rect r, Color c, float g)
    {
        Pintar(new Rect(r.x, r.y, r.width, g), c);
        Pintar(new Rect(r.x, r.yMax - g, r.width, g), c);
        Pintar(new Rect(r.x, r.y, g, r.height), c);
        Pintar(new Rect(r.xMax - g, r.y, g, r.height), c);
    }

    // ------------------------------------------------------------------ texturas (se hacen una vez)

    static void Texturas()
    {
        if (s_flecha != null) return;

        // flecha hacia arriba (la fila 0 de la textura es la de abajo)
        s_flecha = Nueva(32, 38);
        for (int y = 0; y < 38; y++)
            for (int x = 0; x < 32; x++)
            {
                float u = (x + 0.5f) / 32f - 0.5f;        // -0.5 .. 0.5
                float v = (y + 0.5f) / 38f;                // 0 abajo .. 1 punta
                float mitad = (1f - v) * 0.5f;             // se angosta hacia la punta
                bool dentro = Mathf.Abs(u) <= mitad && v >= 0.02f && !(v < 0.32f && Mathf.Abs(u) < (0.32f - v) * 0.9f);
                s_flecha.SetPixel(x, y, dentro ? Color.white : Color.clear);
            }
        s_flecha.Apply();

        s_aro = Nueva(64, 64);
        s_disco = Nueva(32, 32);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                float a = Mathf.Clamp01((0.12f - Mathf.Abs(d - 0.84f)) * 18f);
                s_aro.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float d = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f;
                s_disco.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 6f)));
            }
        s_aro.Apply();
        s_disco.Apply();
    }

    static Texture2D Nueva(int w, int h)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave,
        };
    }
}
