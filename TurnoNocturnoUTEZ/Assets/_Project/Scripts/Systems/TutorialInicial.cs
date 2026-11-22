using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tutorial de los primeros minutos (2026-11-22, recta final paso 8). Sin pantalla de
/// instrucciones: cada consejo sale UNA vez, en la franja de avisos del HUD, la primera vez que
/// hace falta:
///   · al empezar: moverse, correr y la linterna,
///   · al recoger algo: el inventario y la barra rápida,
///   · al tener algo lanzable en la mano: lanzarlo para distraer,
///   · cuando la entidad te oye o te persigue por primera vez: esconderse,
///   · al quedarte sin aire: caminar o agacharse.
/// Solo en el nivel 1 (el nivel 2 se arma copiando el 1: por eso se mira el nombre de la escena).
/// Los consejos van en fila, con un respiro entre uno y otro, y esperan si hay pausa o menús.
/// </summary>
public class TutorialInicial : MonoBehaviour
{
    [SerializeField] string escena = "Level_01";
    [SerializeField] float esperaInicial = 4f;          // después del letrero del nivel
    [SerializeField] float duracion = 5.5f;
    [SerializeField] float respiro = 1.5f;

    readonly Queue<string> _fila = new();
    readonly HashSet<string> _dichos = new();
    float _libreDesde;
    float _inicio;
    PlayerMotor _motor;
    QuickBar _barra;
    Inventory _inventario;
    EnemyBrain _monstruo;
    GameplayHud _hud;
    int _objetosAntes = -1;

    void Start()
    {
        if (SceneManager.GetActiveScene().name != escena)
        {
            enabled = false;
            return;
        }
        _inicio = Time.time;
        _libreDesde = Time.unscaledTime + esperaInicial;
        _motor = FindAnyObjectByType<PlayerMotor>();
        _barra = FindAnyObjectByType<QuickBar>();
        _inventario = FindAnyObjectByType<Inventory>();
        _monstruo = FindAnyObjectByType<EnemyBrain>();
        _hud = FindAnyObjectByType<GameplayHud>();
        if (_monstruo != null) _monstruo.CambioEstado += AlCambiarMonstruo;

        Decir("mover", "WASD para moverte · Shift para correr (te cansas) · Ctrl para agacharte sin hacer ruido.");
        Decir("linterna", "F prende y apaga la linterna. Gasta batería: apágala donde haya luz.");
    }

    void OnDestroy()
    {
        if (_monstruo != null) _monstruo.CambioEstado -= AlCambiarMonstruo;
    }

    void AlCambiarMonstruo(EnemyBrain.State estado)
    {
        if (estado == EnemyBrain.State.Investigate)
            Decir("oyo", "Algo te oyó. Quédate quieto, agáchate o aléjate sin correr.");
        else if (estado == EnemyBrain.State.Chase)
            Decir("persigue", "¡Te vio! Corre y escóndete: acércate a un casillero y presiona E.");
    }

    void Decir(string clave, string texto)
    {
        if (!_dichos.Add(clave)) return;
        _fila.Enqueue(texto);
    }

    void Update()
    {
        // lo que se observa
        if (_inventario != null)
        {
            int n = 0;
            foreach (Inventory.Entry e in _inventario.Entries) n += e.count;
            if (_objetosAntes >= 0 && n > _objetosAntes)
                Decir("inventario", "Tab abre el inventario. 1–4 o la rueda del mouse cambian lo que llevas en la mano.");
            _objetosAntes = n;
        }
        ItemDefinition enMano = _barra != null ? _barra.Held : null;
        if (enMano != null && enMano.IsThrowable)
            Decir("lanzar", "Clic derecho lanza lo que llevas: el ruido lo atrae lejos de ti.");
        if (_motor != null && _motor.CurrentStamina < _motor.MaxStamina * 0.2f && Time.time - _inicio > 2f)
            Decir("aire", "Te quedas sin aire. Camina o agáchate para recuperarte.");

        // lo que se dice: de uno en uno, sin pisar otros avisos ni la pausa
        if (_fila.Count == 0 || _hud == null || Time.unscaledTime < _libreDesde) return;
        GameManager gm = GameManager.Instance;
        if (Time.timeScale <= 0.01f || (gm != null && (gm.IsPaused || gm.BlockGameplayInput)) || InventarioUI.IsOpen || MapaNivel.Abierto || Prologo.Abierto) return;
        _hud.ShowFeedback(_fila.Dequeue(), duracion);
        _libreDesde = Time.unscaledTime + duracion + respiro;
    }
}
