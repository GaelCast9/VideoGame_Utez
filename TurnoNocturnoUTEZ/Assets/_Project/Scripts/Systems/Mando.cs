using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Soporte de control (gamepad) — 2026-11-22, recta final paso 8. Cada sistema sigue leyendo el
/// teclado y el mouse como antes y además pregunta aquí con un "o": el juego responde a los dos a
/// la vez y nada del teclado cambia.
///
///   stick izquierdo  moverse            stick derecho   mirar
///   L3 o LT          correr             B (mantener)    agacharse
///   A                interactuar        Y               linterna
///   RT               lanzar             LB / RB         objeto anterior / siguiente
///   Select (View)    inventario         Start (Menu)    pausa
///   Cruceta arriba   mapa (2026-11-22)
/// En la pausa, A o B continúan; en las pantallas finales A reintenta o sigue y B va al menú.
/// Los menús con botones (principal, opciones) siguen siendo con mouse: el IMGUI no navega con
/// control. En el menú principal, A empieza (continúa si hay partida guardada).
/// </summary>
public static class Mando
{
    const float ZonaMuerta = 0.18f;

    static Gamepad G => Gamepad.current;

    public static bool Conectado => Gamepad.current != null;

    public static Vector2 Mover => G != null ? Filtrar(G.leftStick.ReadValue()) : Vector2.zero;
    public static Vector2 Mirar => G != null ? Filtrar(G.rightStick.ReadValue()) : Vector2.zero;

    public static bool Correr => G != null && (G.leftStickButton.isPressed || G.leftTrigger.ReadValue() > 0.5f);
    public static bool Agachar => G != null && G.buttonEast.isPressed;

    public static bool Interactuar => G != null && G.buttonSouth.wasPressedThisFrame && Libre;
    public static bool Linterna => G != null && G.buttonNorth.wasPressedThisFrame;
    public static bool Lanzar => G != null && G.rightTrigger.wasPressedThisFrame;
    public static bool Siguiente => G != null && G.rightShoulder.wasPressedThisFrame;
    public static bool Anterior => G != null && G.leftShoulder.wasPressedThisFrame;
    public static bool Inventario => G != null && G.selectButton.wasPressedThisFrame;
    public static bool Pausa => G != null && G.startButton.wasPressedThisFrame;
    public static bool Mapa => G != null && G.dpad.up.wasPressedThisFrame;

    /// <summary>A en menús y pantallas finales.</summary>
    public static bool Aceptar => G != null && G.buttonSouth.wasPressedThisFrame && Libre;
    /// <summary>B en menús y pantallas finales.</summary>
    public static bool Volver => G != null && G.buttonEast.wasPressedThisFrame && Libre;

    // Un botón que ya usó alguien (A para salir de la pausa) no debe servir también para otra cosa en
    // ese cuadro ni en el siguiente: probado, A cerraba la pausa y en el mismo cuadro el Interactor
    // ya veía el juego andando y metía al jugador al casillero que tenía enfrente.
    static int _bloqueadoHasta = -1;
    static bool Libre => Time.frameCount > _bloqueadoHasta;
    public static void Consumir() => _bloqueadoHasta = Time.frameCount + 1;

    // zona muerta radial y reescalada: sin deriva en reposo y sin salto al salir de ella
    static Vector2 Filtrar(Vector2 v)
    {
        float m = v.magnitude;
        if (m < ZonaMuerta) return Vector2.zero;
        return v / m * Mathf.Clamp01((m - ZonaMuerta) / (1f - ZonaMuerta));
    }
}
