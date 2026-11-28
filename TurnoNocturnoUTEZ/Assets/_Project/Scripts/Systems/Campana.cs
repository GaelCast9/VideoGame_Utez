using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// La campaña con la explanada como lobby (2026-11-28, pedido del usuario: "un lobby como el de
/// Mario 64: por puertas se conectan las escenas y al acabar una vuelves para ir a la siguiente").
///
/// El lobby es el estacionamiento (Level_03): en el andador y la malla del este están las puertas
/// de los cuatro edificios. Cada edificio es un nivel; al terminarlo vuelves a la explanada, frente
/// a su puerta. El portón del campus abre cuando los cuatro reportan su evacuación.
///
///   Docencia 3   abierto desde el inicio           (Lalo: el Vigilante)
///   Auditorio    abierto desde el inicio           (Josué: las 3 piezas)
///   CEDIM        cuando Docencia 3 está evacuado   (Lalo: el Operador)
///   Poolrooms    con 2 edificios evacuados         (PanAdir: la Araña y las válvulas)
///
/// Esta clase es lo único que sabe de edificios: las puertas (<see cref="BuildingPortalDoor"/>),
/// las salidas de cada nivel, la guía, la pausa, el mapa, el tablero y el gabinete le preguntan aquí.
/// El estado vive en <see cref="RunProgress"/> (no se destruye al cambiar de escena) y lo guarda
/// <see cref="SaveSystem"/>.
/// </summary>
public static class Campana
{
    public const string EscenaExplanada = "Level_03";

    public sealed class Edificio
    {
        public string id;
        public string nombre;
        public string escena;
        /// <summary>"a Docencia 3", "al Auditorio"... (para "Entra a...").</summary>
        public string conArticulo;
        /// <summary>"Docencia 3 evacuado", "Poolrooms evacuadas".</summary>
        public string evacuado;
        /// <summary>Lo que dice la puerta cerrada.</summary>
        public string requisito;
        public System.Func<bool> abierto;
    }

    /// <summary>En el orden en que la guía los sugiere.</summary>
    public static readonly Edificio[] Edificios =
    {
        new Edificio { id = "docencia3", nombre = "Docencia 3", escena = "Level_Docencia3", conArticulo = "a Docencia 3", evacuado = "Docencia 3 evacuado",
            requisito = "", abierto = () => true },
        new Edificio { id = "auditorio", nombre = "Auditorio", escena = "Level_Auditorio", conArticulo = "al Auditorio", evacuado = "Auditorio evacuado",
            requisito = "", abierto = () => true },
        new Edificio { id = "cedim", nombre = "CEDIM", escena = "Level_Cedim_Prototipo", conArticulo = "al CEDIM", evacuado = "CEDIM evacuado",
            requisito = "Evacúa Docencia 3 para abrir el CEDIM", abierto = () => Terminado("docencia3") },
        new Edificio { id = "poolrooms", nombre = "Poolrooms", escena = "Level_Poolrooms", conArticulo = "a las Poolrooms", evacuado = "Poolrooms evacuadas",
            requisito = "Evacúa 2 edificios para bajar a las cisternas", abierto = () => Cuantos >= 2 },
    };

    public static int Total => Edificios.Length;

    static RunProgress P => RunProgress.Ensure();

    public static bool Terminado(string id) => P.Terminados.Contains(id);
    public static int Cuantos
    {
        get
        {
            int n = 0;
            foreach (Edificio e in Edificios) if (P.Terminados.Contains(e.id)) n++;
            return n;
        }
    }
    public static bool Todos => Cuantos >= Total;

    public static Edificio PorId(string id) => System.Array.Find(Edificios, e => e.id == id);
    public static Edificio DeEscena(string escena) => System.Array.Find(Edificios, e => e.escena == escena);
    /// <summary>El edificio en el que estás (null en la explanada y en Docencia 4).</summary>
    public static Edificio Actual => DeEscena(SceneManager.GetActiveScene().name);
    public static bool EnExplanada => SceneManager.GetActiveScene().name == EscenaExplanada;

    public static bool Abierto(Edificio e) => e != null && e.abierto();

    /// <summary>El siguiente que conviene: el primero abierto y sin terminar (o null).</summary>
    public static Edificio Siguiente()
    {
        foreach (Edificio e in Edificios)
            if (!Terminado(e.id) && Abierto(e)) return e;
        return null;
    }

    public static string Faltantes()
    {
        var l = new List<string>();
        foreach (Edificio e in Edificios) if (!Terminado(e.id)) l.Add(e.nombre);
        return string.Join(", ", l);
    }

    /// <summary>Marca el edificio como evacuado (y lo que dependía de él en el código de Lalo).</summary>
    public static void Terminar(string id)
    {
        if (string.IsNullOrEmpty(id) || PorId(id) == null) return;
        bool nuevo = P.Terminados.Add(id);
        P.UltimoTerminado = id;
        if (nuevo) Debug.Log($"[Campana] {PorId(id).nombre} evacuado ({Cuantos}/{Total}).");
    }

    /// <summary>
    /// Sale del edificio en el que estás hacia la explanada: lo marca, recuerda el inventario,
    /// deja dicho frente a qué puerta aparecer y carga Level_03 con su tarjeta de regreso.
    /// </summary>
    public static void VolverALaExplanada(Inventory inventario)
    {
        Edificio e = Actual;
        if (e != null) Terminar(e.id);
        P.LlegadaDesde = e != null ? e.escena : SceneManager.GetActiveScene().name;
        if (inventario != null) P.RememberFromInventory(inventario);
        Prologo.Pedir(EscenaExplanada);
        SceneManager.LoadScene(EscenaExplanada);
    }

    /// <summary>¿Ya se puede salir de este edificio? (las condiciones propias de cada nivel)</summary>
    public static bool SalidaLista(out string motivo)
    {
        motivo = string.Empty;
        Edificio e = Actual;
        if (e == null) return true;
        switch (e.id)
        {
            case "poolrooms":
            {
                int total = Mathf.Max(3, PoolValve.TotalValves);
                if (PoolValve.ValvesActivated >= total) return true;
                motivo = $"La esclusa sigue cerrada: gira las válvulas ({PoolValve.ValvesActivated}/{total}).";
                return false;
            }
            case "auditorio":
                if (MisionAuditorio.Completa) return true;
                motivo = $"Te faltan piezas ({MisionAuditorio.Recogidos}/{Mathf.Max(3, MisionAuditorio.Total)}).";
                return false;
            default:
                return true;
        }
    }

    // ------------------------------------------------------------------ objetos de la explanada

    // Al volver a la explanada la escena se recarga y los objetos reaparecerían. Lo recogido se
    // anota "pendiente" y se confirma al cruzar una puerta o al guardar: si mueres antes, el
    // inventario regresa a como entraste y los objetos tienen que volver a estar.

    public static bool RecogidoEnExplanada(string clave) => P.RecogidosExplanada.Contains(clave);
    public static void AnotarRecogido(string clave) => P.RecogidosPendientes.Add(clave);

    public static void ConfirmarRecogidos()
    {
        foreach (string c in P.RecogidosPendientes) P.RecogidosExplanada.Add(c);
        P.RecogidosPendientes.Clear();
    }

    /// <summary>Al entrar a la explanada: lo que se recogió y no se confirmó, se olvida.</summary>
    public static void DescartarPendientes() => P.RecogidosPendientes.Clear();

    /// <summary>Quita de la escena los objetos que ya se recogieron (al continuar una partida).</summary>
    public static void QuitarRecogidosDeLaEscena()
    {
        if (!EnExplanada) return;
        foreach (ItemPickup p in Object.FindObjectsByType<ItemPickup>(FindObjectsInactive.Include))
            if (RecogidoEnExplanada(p.ClaveCampana)) Object.Destroy(p.gameObject);
    }
}
