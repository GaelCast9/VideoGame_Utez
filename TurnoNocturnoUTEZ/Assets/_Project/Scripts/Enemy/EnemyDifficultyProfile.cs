using UnityEngine;

/// <summary>
/// Perfil de dificultad del Espectro (Fácil / Media / Alta).
/// Números tuneables sin tocar código.
/// </summary>
[CreateAssetMenu(fileName = "EnemyDifficulty_", menuName = "TurnoNocturno/Enemy Difficulty Profile")]
public class EnemyDifficultyProfile : ScriptableObject
{
    public enum Tier
    {
        Easy = 0,
        Medium = 1,
        Hard = 2
    }

    [Header("Identidad")]
    public Tier tier = Tier.Easy;
    public string displayName = "Fácil";
    [TextArea] public string alertMessage = "La entidad se mueve con calma…";

    [Header("Visión")]
    public float viewDistance = 10f;
    public float viewAngle = 65f;

    [Header("Oído")]
    public float hearMultiplier = 0.85f;

    [Header("Movimiento")]
    public float wanderSpeed = 1.35f;
    public float investigateSpeed = 1.9f;
    public float chaseSpeed = 2.4f;
    public float searchSpeed = 1.75f;
    public float investigateWait = 2.8f;
    public float catchDistance = 1.15f;

    [Header("Search")]
    public float searchRadius = 12f;
    public int maxSearchSpots = 2;
    public float searchDwellTime = 1.6f;

    [Header("Activación")]
    [Tooltip("Segundos al inicio de cada nivel sin patrullar (en las tres dificultades).")]
    public float activationDelay = 12f;
}
