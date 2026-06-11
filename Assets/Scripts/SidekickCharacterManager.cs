using System;
using UnityEngine;

public class SidekickCharacterManager : MonoBehaviour
{
    public static SidekickCharacterManager Instance { get; private set; }

    public GameObject CurrentCharacter { get; private set; }
    public event Action CurrentCharacterChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void SetCurrentCharacter(GameObject character)
    {
        CurrentCharacter = character;
        if (character != null)
        {
            DontDestroyOnLoad(character);
        }

        CurrentCharacterChanged?.Invoke();
    }
}