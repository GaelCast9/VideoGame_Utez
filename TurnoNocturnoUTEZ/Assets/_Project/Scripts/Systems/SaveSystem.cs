using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Checkpoint en PCs (GDD §26): 1 ranura, PlayerPrefs.
/// Guarda escena, posición, inventario, batería y estamina.
/// </summary>
public static class SaveSystem
{
    const string KeyCampanaCedim = "tn_cp_campana_cedim";
    const string KeyEtapaCedim = "tn_cp_etapa_cedim";
    const int EvacuacionDocencia3 = 1;
    const int OrdenCedim = 2;
    const int CorrientePorton = 4;
    const string KeyHas = "tn_cp_has";
    const string KeyScene = "tn_cp_scene";
    const string KeyPos = "tn_cp_pos";
    const string KeyItems = "tn_cp_items";
    const string KeyBattery = "tn_cp_battery";
    const string KeyStamina = "tn_cp_stamina";
    const string KeyPending = "tn_cp_pending";
    const string KeyPersecucion = "tn_cp_vigilante_persecucion";
    const string KeyVigilantePlaca = "tn_cp_vigilante_placa";
    // (2026-11-28) campaña con la explanada: edificios evacuados y objetos recogidos en Level_03
    const string KeyEdificios = "tn_cp_edificios";
    const string KeyRecogidosExplanada = "tn_cp_recogidos_l3";

    [Serializable]
    struct EstadoPersecucion
    {
        public bool edificioCompleto;
        public bool registroActivo;
        public Vector3 posicionVigilante;
        public Vector3 miradaJugador;
    }

    [Serializable]
    public class CheckpointData
    {
        public string sceneName;
        public Vector3 position;
        public string[] itemIds;
        public float battery = -1f;
        public float stamina = -1f;
    }

    public static bool HasCheckpoint() => PlayerPrefs.GetInt(KeyHas, 0) == 1;

    public static void ClearCheckpoint()
    {
        PlayerPrefs.DeleteKey(KeyCampanaCedim);
        PlayerPrefs.DeleteKey(KeyEtapaCedim);
        PlayerPrefs.DeleteKey(KeyHas);
        PlayerPrefs.DeleteKey(KeyScene);
        PlayerPrefs.DeleteKey(KeyPos);
        PlayerPrefs.DeleteKey(KeyItems);
        PlayerPrefs.DeleteKey(KeyBattery);
        PlayerPrefs.DeleteKey(KeyStamina);
        PlayerPrefs.DeleteKey(KeyPending);
        PlayerPrefs.DeleteKey(KeyVigilantePlaca);
        PlayerPrefs.DeleteKey(KeyPersecucion);
        PlayerPrefs.DeleteKey(KeyEdificios);
        PlayerPrefs.DeleteKey(KeyRecogidosExplanada);
        PlayerPrefs.Save();
    }

    public static void SaveCheckpoint(Transform player, Inventory inventory, FlashlightController flashlight, PlayerMotor motor)
    {
        // (2026-12-03) el modo presentación no toca la partida guardada de nadie
        if (player == null || Presentacion.Activa)
            return;

        var progreso = RunProgress.Ensure();
        // lo recogido en la explanada queda firme al guardar (el inventario guardado ya lo trae)
        Campana.ConfirmarRecogidos();
        PlayerPrefs.SetString(KeyEdificios, string.Join(",", progreso.Terminados));
        PlayerPrefs.SetString(KeyRecogidosExplanada, string.Join("|", progreso.RecogidosExplanada));
        int estadoCampana = (progreso.Docencia3Evacuada ? EvacuacionDocencia3 : 0)
            | (progreso.OrdenCedim ? OrdenCedim : 0)
            | (progreso.CorrientePorton ? CorrientePorton : 0);
        PlayerPrefs.SetInt(KeyCampanaCedim, estadoCampana);
        var cedim = UnityEngine.Object.FindAnyObjectByType<CedimPrototipo>();
        PlayerPrefs.SetInt(KeyEtapaCedim, cedim ? cedim.EtapaGuardada : 0);

        PlayerPrefs.SetInt(KeyHas, 1);
        PlayerPrefs.SetString(KeyScene, SceneManager.GetActiveScene().name);
        VigilanteMirada vigilante = UnityEngine.Object.FindAnyObjectByType<VigilanteMirada>();
        PlayerPrefs.SetInt(KeyVigilantePlaca, vigilante != null && vigilante.PlacaActivada ? 1 : 0);
        if (vigilante != null)
        {
            Camera camaraJugador = player.GetComponentInChildren<Camera>();
            var estado = new EstadoPersecucion
            {
                edificioCompleto = true,
                registroActivo = vigilante.RegistroActivo,
                posicionVigilante = vigilante.transform.position,
                miradaJugador = camaraJugador != null ? camaraJugador.transform.forward : player.forward
            };
            PlayerPrefs.SetString(KeyPersecucion, JsonUtility.ToJson(estado));
        }
        else
            PlayerPrefs.DeleteKey(KeyPersecucion);
        Vector3 p = player.position;
        PlayerPrefs.SetString(KeyPos,
            p.x.ToString("R", CultureInfo.InvariantCulture) + "|" +
            p.y.ToString("R", CultureInfo.InvariantCulture) + "|" +
            p.z.ToString("R", CultureInfo.InvariantCulture));

        // "id:cantidad,id:cantidad" (las partidas viejas traen solo "id,id")
        StringBuilder sb = new StringBuilder();
        if (inventory != null)
        {
            foreach (Inventory.Entry entry in inventory.Entries)
            {
                if (entry.item == null || string.IsNullOrEmpty(entry.item.Id))
                    continue;
                if (sb.Length > 0) sb.Append(',');
                sb.Append(entry.item.Id).Append(':').Append(entry.count.ToString(CultureInfo.InvariantCulture));
            }
        }

        PlayerPrefs.SetString(KeyItems, sb.ToString());
        PlayerPrefs.SetFloat(KeyBattery, flashlight != null ? flashlight.CurrentBattery : -1f);
        PlayerPrefs.SetFloat(KeyStamina, motor != null ? motor.CurrentStamina : -1f);
        PlayerPrefs.Save();

        if (inventory != null)
            RunProgress.Ensure().RememberFromInventory(inventory);

        Debug.Log($"[SaveSystem] Checkpoint en '{SceneManager.GetActiveScene().name}' @ {p}");
    }

    /// <summary>Guarda el nivel actual (pausar ESC / menú). Devuelve false si no hay jugador.</summary>
    public static bool TrySaveCurrentProgress()
    {
        PlayerMotor motor = UnityEngine.Object.FindAnyObjectByType<PlayerMotor>();
        if (motor == null)
            return false;

        GameObject player = motor.gameObject;
        Inventory inventory = player.GetComponent<Inventory>();
        FlashlightController flash = player.GetComponentInChildren<FlashlightController>(true);
        SaveCheckpoint(player.transform, inventory, flash, motor);
        return true;
    }

    public static string GetCheckpointSceneName()
    {
        if (!HasCheckpoint())
            return string.Empty;
        return PlayerPrefs.GetString(KeyScene, string.Empty);
    }

    public static void LoadCheckpoint()
    {
        if (!HasCheckpoint())
            return;

        PlayerPrefs.SetInt(KeyPending, 1);
        PlayerPrefs.Save();
        string scene = PlayerPrefs.GetString(KeyScene, GameManager.FirstLevelSceneName);
        SceneManager.LoadScene(scene);
    }

    /// <summary>Llamar desde LevelBootstrap / GameplayBootstrap al Start.</summary>
    public static Dictionary<string, int> ParseItems(string raw)
    {
        var counts = new Dictionary<string, int>();
        foreach (string part in raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string[] kv = part.Split(':');
            int n = 1;
            if (kv.Length > 1 && !int.TryParse(kv[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
                n = 1;
            counts[kv[0]] = n;
        }

        return counts;
    }

    /// <summary>
    /// Deja el inventario con las cantidades guardadas: lo del catálogo que no estaba
    /// guardado se quita (salvo la linterna, que el jugador siempre trae).
    /// </summary>
    public static void ApplyCounts(Inventory inventory, ItemDefinition[] catalog, Dictionary<string, int> counts)
    {
        if (inventory == null || catalog == null || counts == null)
            return;

        for (int i = 0; i < catalog.Length; i++)
        {
            ItemDefinition def = catalog[i];
            if (def == null || string.IsNullOrEmpty(def.Id))
                continue;
            if (counts.TryGetValue(def.Id, out int n))
                inventory.SetCount(def, n);
            else if (def.ItemType != ItemType.Flashlight)
                inventory.SetCount(def, 0);
        }
    }

    public static bool TryApplyPendingLoad(ItemDefinition[] catalog)
    {
        if (PlayerPrefs.GetInt(KeyPending, 0) != 1)
            return false;

        PlayerPrefs.SetInt(KeyPending, 0);
        PlayerPrefs.Save();

        string scene = PlayerPrefs.GetString(KeyScene, string.Empty);
        if (!string.IsNullOrEmpty(scene) && SceneManager.GetActiveScene().name != scene)
            return false;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            PlayerMotor motorGo = UnityEngine.Object.FindAnyObjectByType<PlayerMotor>();
            if (motorGo != null) player = motorGo.gameObject;
        }

        if (player == null)
            return false;

        VigilanteMirada vigilante = UnityEngine.Object.FindAnyObjectByType<VigilanteMirada>();
        int estadoCampana = PlayerPrefs.GetInt(KeyCampanaCedim, 0);
        var progreso = RunProgress.Ensure();
        // los edificios: la lista nueva y, de las partidas de antes, los indicadores de Lalo
        progreso.Terminados.Clear();
        foreach (string id in PlayerPrefs.GetString(KeyEdificios, string.Empty).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            progreso.Terminados.Add(id);
        if ((estadoCampana & EvacuacionDocencia3) != 0) progreso.Docencia3Evacuada = true;
        if ((estadoCampana & OrdenCedim) != 0) progreso.OrdenCedim = true;
        progreso.CorrientePorton = (estadoCampana & CorrientePorton) != 0;
        progreso.LlegadaDesde = string.Empty;
        progreso.RecogidosExplanada.Clear();
        progreso.RecogidosPendientes.Clear();
        foreach (string clave in PlayerPrefs.GetString(KeyRecogidosExplanada, string.Empty).Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries))
            progreso.RecogidosExplanada.Add(clave);
        Campana.QuitarRecogidosDeLaEscena();

        var cedim = UnityEngine.Object.FindAnyObjectByType<CedimPrototipo>();
        if (cedim) cedim.RestaurarEtapa(PlayerPrefs.GetInt(KeyEtapaCedim, 0));

        bool restaurarPosicion = vigilante == null;
        if (vigilante != null)
        {
            if (PlayerPrefs.GetInt(KeyVigilantePlaca, 0) == 1)
                vigilante.ActivarPlaca();
            if (PlayerPrefs.HasKey(KeyPersecucion))
            {
                var estado = JsonUtility.FromJson<EstadoPersecucion>(PlayerPrefs.GetString(KeyPersecucion));
                restaurarPosicion = estado.edificioCompleto;
                if (restaurarPosicion)
                {
                    if (estado.registroActivo) vigilante.Registrar();
                    vigilante.RestaurarPosicion(estado.posicionVigilante);
                    player.GetComponent<PlayerLook>().RestaurarMirada(estado.miradaJugador);
                }
            }
        }

        string posRaw = PlayerPrefs.GetString(KeyPos, string.Empty);
        if (restaurarPosicion && !string.IsNullOrEmpty(posRaw))
        {
            string[] parts = posRaw.Split('|');
            if (parts.Length == 3 &&
                float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x) &&
                float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) &&
                float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float z))
            {
                CharacterController cc = player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                player.transform.position = new Vector3(x, y, z);
                if (cc != null) cc.enabled = true;
                // lo que haya donde guardó (la planta alta, una sala) entra en esta misma carga
                if (CargadorSalas.Instancia != null)
                    CargadorSalas.Instancia.RevisarYa();
            }
        }

        Inventory inventory = player.GetComponent<Inventory>();
        string itemsRaw = PlayerPrefs.GetString(KeyItems, string.Empty);
        if (inventory != null && catalog != null && !string.IsNullOrEmpty(itemsRaw))
            ApplyCounts(inventory, catalog, ParseItems(itemsRaw));

        progreso.RememberFromInventory(inventory);

        float battery = PlayerPrefs.GetFloat(KeyBattery, -1f);
        FlashlightController flash = player.GetComponentInChildren<FlashlightController>(true);
        if (flash != null && battery >= 0f)
            flash.SetBattery(battery);

        float stamina = PlayerPrefs.GetFloat(KeyStamina, -1f);
        PlayerMotor motor = player.GetComponent<PlayerMotor>();
        if (motor != null && stamina >= 0f)
            motor.SetStamina(stamina);

        Debug.Log("[SaveSystem] Checkpoint aplicado.");
        return true;
    }
}
