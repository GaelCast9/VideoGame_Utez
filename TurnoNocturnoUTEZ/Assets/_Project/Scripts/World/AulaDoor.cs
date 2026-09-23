using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Punto de interaccion de una puerta de aula del pasillo de Docencia 4.
///
/// OJO: la hoja de la puerta esta horneada DENTRO de la malla del muro (pieza
/// WallBayDoor, un solo material por pieza), asi que no puede girar como hace
/// <see cref="Door"/>, y su collider tampoco tiene hueco. Por eso cruzar es
/// "cargar la escena del aula + pasar al jugador al otro lado del muro", no
/// abrir una hoja. El desplazamiento es corto (~1.7 m): el aula esta modelada
/// pegada al pasillo en las mismas coordenadas de mundo, no en otro sitio.
///
/// Si algun dia se exporta la hoja como pieza aparte (SM_DoorLeaf), esto se
/// puede sustituir por un Door normal.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class AulaDoor : MonoBehaviour, IInteractable
{
    [Header("Identidad")]
    [SerializeField] string aulaNombre = "Aula";

    [Header("Acceso")]
    [Tooltip("Nombre de la escena del aula. Vacio = todavia no existe.")]
    [SerializeField] string escenaAula = "";
    [SerializeField] bool cerrada = true;

    [Tooltip("Si es true, esta puerta devuelve al pasillo y DESCARGA la escena del aula.")]
    [SerializeField] bool esSalida;

    [Tooltip("A donde queda el jugador al cruzar, en coordenadas de mundo.")]
    [SerializeField] Vector3 destino;

    [Header("Ruido")]
    [SerializeField] float rangoForcejeo = 3f;
    [SerializeField] float rangoCruce = 5f;

    bool _ocupado;

    public string AulaNombre => aulaNombre;
    bool Accesible => !cerrada && !string.IsNullOrEmpty(escenaAula);

    /// <summary>Lo usa la herramienta de editor Dev_SetupAulasUTEZ.</summary>
    public void Configurar(string nombre, string escena, Vector3 destinoMundo, bool salida)
    {
        aulaNombre = nombre;
        escenaAula = escena;
        destino = destinoMundo;
        esSalida = salida;
        cerrada = string.IsNullOrEmpty(escena);
    }

    public string GetPrompt()
    {
        if (!Accesible) return $"E — {aulaNombre} (cerrada)";
        return esSalida ? "E — Salir al pasillo" : $"E — Entrar a {aulaNombre}";
    }

    public bool CanInteract(GameObject interactor) => !_ocupado;

    public void Interact(GameObject interactor)
    {
        if (!Accesible)
        {
            // Mismo tag que Door.cs: la IA ya sabe reaccionar a este ruido.
            NoiseBus.Emit(transform.position, rangoForcejeo, "door_locked_rattle", gameObject);
            Debug.Log($"[AulaDoor] '{aulaNombre}' esta cerrada.", this);
            return;
        }

        _ocupado = true;
        StartCoroutine(Cruzar(interactor));
    }

    IEnumerator Cruzar(GameObject jugador)
    {
        NoiseBus.Emit(transform.position, rangoCruce, "door_open", gameObject);

        if (esSalida)
        {
            Mover(jugador);
            Scene s = SceneManager.GetSceneByName(escenaAula);
            if (s.isLoaded)
                yield return SceneManager.UnloadSceneAsync(s);
        }
        else
        {
            Scene s = SceneManager.GetSceneByName(escenaAula);
            if (!s.isLoaded)
                yield return SceneManager.LoadSceneAsync(escenaAula, LoadSceneMode.Additive);
            Mover(jugador);
        }

        _ocupado = false;
    }

    /// <summary>
    /// El CharacterController hay que apagarlo para moverlo: si no, se resiste y
    /// el jugador se queda pegado dentro del muro.
    /// </summary>
    void Mover(GameObject jugador)
    {
        if (jugador == null) return;

        var cc = jugador.GetComponent<CharacterController>();
        bool tenia = cc != null && cc.enabled;
        if (tenia) cc.enabled = false;

        // El destino viene a cota de piso. Conservar la Y del jugador servia mientras todo
        // pasaba en la misma planta, pero con la escalera del vestibulo dejaba al jugador
        // abajo aunque la escena de arriba ya estuviera cargada. Se le deja un palmo por
        // encima del piso destino y el CharacterController lo asienta solo.
        Vector3 p = destino;
        p.y = destino.y + 0.20f;
        jugador.transform.position = p;

        if (tenia) cc.enabled = true;
    }

    void Reset()
    {
        var box = GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.center = Vector3.zero;
        box.size = new Vector3(0.5f, 2.12f, 1.15f);
    }
}
